// Marstek Tray (unofficial) — reading a Marstek station over its Local API (UDP, JSON-RPC).
// READ ONLY: only the Get methods below can be sent; anything else throws before a packet leaves.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace MarstekTray
{
    class Device
    {
        public string Name = "";
        public string Mac = "";
        public string Ip = "";
        public int Port = Station.DefaultPort;
        public int Ver;   // firmware, as the station names it in Marstek.GetDevice ("ver"); 0 = not known

        public string Model()
        {
            return Pretty(Name);
        }

        public string Address()
        {
            return Port == Station.DefaultPort ? Ip : Ip + ":" + Port;
        }

        public override string ToString()
        {
            return Model() + " · " + Address();
        }

        // "VenusA" -> "Venus A", "VenusEMini" -> "Venus E Mini"
        public static string Pretty(string n)
        {
            if (string.IsNullOrEmpty(n)) return "Marstek";
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < n.Length; i++)
            {
                char c = n[i];
                if (i > 0 && char.IsUpper(c) && (char.IsLower(n[i - 1]) || char.IsUpper(n[i - 1]))) sb.Append(' ');
                sb.Append(c);
            }
            return sb.ToString();
        }
    }

    class Reading
    {
        public bool Ok;
        public int Soc;
        public double? Grid, Backup, Solar, Battery, CapWh;
        // ES.GetStatus counters, kWh (null = the station does not send it or sends 0)
        public double? GridInKwh, GridOutKwh, PvKwh, LoadKwh;
        public string Mode;
        public bool ModeAsked;                    // ES.GetMode was asked in this pass (answered or not)
        public Dictionary<string, object> ModeRaw;   // its result as it came (the laptop's state.json)
        public DateTime At = DateTime.Now;
        public Dictionary<string, object> Raw;   // the ES.GetStatus result as it came (the laptop's state.json)
    }

    // Bat.GetStatus (asked rarely, firmware 150+ only)
    class BatInfo
    {
        public double? Temp, RemainWh, RatedWh;
        public bool? CanCharge, CanDischarge;
        public DateTime At = DateTime.Now;
    }

    // PV.GetStatus (Venus A / D): one solar input
    class PvInput
    {
        public int N;
        public double Power, Volt, Amp;
        public bool Work;
    }

    static class Station
    {
        public const int DefaultPort = 30000;
        static readonly string[] ReadOnlyMethods = { "Marstek.GetDevice", "ES.GetStatus", "Bat.GetStatus", "ES.GetMode", "PV.GetStatus" };
        // Marstek's own library (aiomarstek, MIT; measured on Venus A v150 and Venus E 3.0): a request 0.5 s after an answer is lost, 1.5 s is always fine.
        // A gate per station (by IP, 03.12: several stations): at least 1.5 s of silence after every exchange with it (answer or timeout).
        // Stations do not wait for each other: a dead one (timeouts) does not slow a live one down.
        public const int GapMs = 1500;
        class Gate { public DateTime Last = DateTime.MinValue; }
        static readonly Dictionary<string, Gate> gates = new Dictionary<string, Gate>();
        // the local port 30000 is one per PC: requests sent from it go one at a time, whatever station they are for
        static readonly object listenGate = new object();
        static Gate GateFor(string ip)
        {
            lock (gates)
            {
                Gate g;
                if (!gates.TryGetValue(ip ?? "", out g)) { g = new Gate(); gates[ip ?? ""] = g; }
                return g;
            }
        }
        // Bat.GetStatus is suspected of resetting settings on firmware below 150 (taurgis issue #14): not sent there (and not when the firmware is unknown)
        public const int BatMinVer = 150;
        // Venus C / E 2.0: Local API and the CT meter share one Wi-Fi channel - frequent polling breaks Auto mode (taurgis);
        // their firmware is safe from 156, not 150. Unknown names fall to the neutral box "venus-c-e" in Stancii, so the name itself is checked.
        public static bool SharesCt(string name)
        {
            string n = (name ?? "").ToLowerInvariant().Replace(" ", "").Replace("-", "").Replace("_", "");
            return (n.Contains("venusc") || n.Contains("venuse")) && Stancii.KeyFor(name) == "venus-c-e";
        }
        public static int MinGoodVer(string name) { return SharesCt(name) ? 156 : BatMinVer; }
        // the firmware to pass to Read / Battery: 0 (= Bat.GetStatus not sent) when it is below the safe one for this model
        public static int BatVer(string name, int ver) { return ver >= MinGoodVer(name) ? ver : 0; }
        // stations that answered only a request sent FROM port 30000 (some firmwares answer to the listening port, not to the sender's)
        static readonly HashSet<string> fromListenPort = new HashSet<string>();
        const int SIO_UDP_CONNRESET = unchecked((int)0x9800000C);
        static int nextId;

        static Socket NewSocket(bool broadcast)
        {
            Socket s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            // ignore "port unreachable" from hosts that are not stations (otherwise the next receive throws)
            try { s.IOControl(SIO_UDP_CONNRESET, new byte[] { 0, 0, 0, 0 }, null); } catch { }
            if (broadcast) s.EnableBroadcast = true;
            return s;
        }

        // the same request from local port 30000; null if the port is busy here (Home Assistant or another program on this PC) - then this is simply skipped
        static Socket ListenPortSocket()
        {
            Socket s = NewSocket(false);
            try { s.Bind(new IPEndPoint(IPAddress.Any, DefaultPort)); return s; }
            catch (SocketException e) { Log.Write("port " + DefaultPort + " busy on this PC (" + e.SocketErrorCode + "): no second try from it"); s.Close(); return null; }
        }

        static byte[] Request(string method)
        {
            if (Array.IndexOf(ReadOnlyMethods, method) < 0)
                throw new InvalidOperationException("read-only app, method not allowed: " + method);
            int id = Interlocked.Increment(ref nextId) % 100000 + 1;
            string p = method == "Marstek.GetDevice" ? "{\"ble_mac\":\"0\"}" : "{\"id\":0}";
            return Encoding.UTF8.GetBytes("{\"id\":" + id + ",\"method\":\"" + method + "\",\"params\":" + p + "}");
        }

        static Dictionary<string, object> Parse(byte[] b, int n)
        {
            try
            {
                return new JavaScriptSerializer().DeserializeObject(Encoding.UTF8.GetString(b, 0, n)) as Dictionary<string, object>;
            }
            catch { return null; }
        }

        static object Get(Dictionary<string, object> d, string k)
        {
            object v;
            return d != null && d.TryGetValue(k, out v) ? v : null;
        }

        static double? Num(Dictionary<string, object> d, string k)
        {
            object v = Get(d, k);
            if (v == null || v is string || v is bool) return null;
            try { return Convert.ToDouble(v, CultureInfo.InvariantCulture); } catch { return null; }
        }

        static int ReceiveTimeout(DateTime end)
        {
            int left = (int)(end - DateTime.UtcNow).TotalMilliseconds;
            return left < 1 ? 0 : left;
        }

        // One request -> the "result" object of the answer, or null (no answer / error answer).
        // Requests go one at a time with GapMs of silence between them; a station known to answer only to port 30000 is asked from it.
        public static Dictionary<string, object> Ask(string ip, int port, string method, int timeoutMs)
        {
            bool listen;
            lock (fromListenPort) listen = fromListenPort.Contains(ip);
            return Ask(ip, port, method, timeoutMs, listen);
        }

        static Dictionary<string, object> Ask(string ip, int port, string method, int timeoutMs, bool fromListen)
        {
            Gate g = GateFor(ip);
            lock (g)
            {
                int wait = GapMs - (int)(DateTime.UtcNow - g.Last).TotalMilliseconds;
                if (wait > 0) Thread.Sleep(wait > GapMs ? GapMs : wait);
                try
                {
                    if (!fromListen) return AskNow(ip, port, method, timeoutMs, false);
                    lock (listenGate) return AskNow(ip, port, method, timeoutMs, true);
                }
                finally { g.Last = DateTime.UtcNow; }
            }
        }

        // no answer from the usual (random) port: one try from port 30000; if that answers, keep asking this station from it
        static Dictionary<string, object> AskFromListenPort(string ip, int port, string method, int timeoutMs)
        {
            lock (fromListenPort) if (fromListenPort.Contains(ip)) return null;
            Dictionary<string, object> r = Ask(ip, port, method, timeoutMs, true);
            if (r != null)
            {
                lock (fromListenPort) fromListenPort.Add(ip);
                Log.Write(ip + " answers only from port " + DefaultPort + ": asking it from there now");
            }
            return r;
        }

        static Dictionary<string, object> AskNow(string ip, int port, string method, int timeoutMs, bool fromListen)
        {
            byte[] q = Request(method);
            IPAddress addr;
            if (!IPAddress.TryParse(ip, out addr)) return null;
            try
            {
                Socket sock = fromListen ? ListenPortSocket() : NewSocket(false);
                if (sock == null) return null;
                using (Socket s = sock)
                {
                    s.SendTo(q, new IPEndPoint(addr, port));
                    DateTime end = DateTime.UtcNow.AddMilliseconds(timeoutMs);
                    byte[] buf = new byte[16384];
                    while (true)
                    {
                        int left = ReceiveTimeout(end);
                        if (left == 0) return null;
                        s.ReceiveTimeout = left;
                        EndPoint ep = new IPEndPoint(IPAddress.Any, 0);
                        int n;
                        try { n = s.ReceiveFrom(buf, ref ep); }
                        catch (SocketException e)
                        {
                            if (e.SocketErrorCode == SocketError.TimedOut) return null;
                            continue;
                        }
                        Dictionary<string, object> d = Parse(buf, n);
                        if (d == null) continue;
                        return Get(d, "result") as Dictionary<string, object>;
                    }
                }
            }
            catch (Exception e)
            {
                Log.Write("ask " + method + " " + ip + ":" + port + ": " + e.GetType().Name + " " + e.Message);
                return null;
            }
        }

        // work mode (Auto / UPS / Manual / Passive), as the Local API reports it — asked rarely (window open, every 5th poll); stations drop packets: 3 tries
        public static string Mode(string ip, int port)
        {
            Dictionary<string, object> res = ModeResult(ip, port);
            return res == null ? null : Convert.ToString(Get(res, "mode"));
        }

        // the whole ES.GetMode result (null = no answer with "mode"); the laptop puts it into state.json as the old program did
        public static Dictionary<string, object> ModeResult(string ip, int port)
        {
            for (int i = 0; i < 3; i++)
            {
                Dictionary<string, object> res = Ask(ip, port, "ES.GetMode", 2000);
                if (Get(res, "mode") != null) return res;
            }
            return null;
        }

        // ES.GetStatus (3 tries, then once from port 30000), then Bat.GetStatus (2 tries) - only on firmware 150+. Stations drop packets now and then.
        public static Reading Read(string ip, int port, int ver)
        {
            Dictionary<string, object> es = null;
            for (int i = 0; i < 3 && !Num(es, "bat_soc").HasValue; i++) es = Ask(ip, port, "ES.GetStatus", 2000);
            if (!Num(es, "bat_soc").HasValue) es = AskFromListenPort(ip, port, "ES.GetStatus", 2000);
            Reading got = FromEs(es);
            if (got != null) return got;
            if (ver < BatMinVer) return new Reading();
            for (int i = 0; i < 2; i++)
            {
                double? bs = Num(Ask(ip, port, "Bat.GetStatus", 2000), "soc");
                if (bs.HasValue)
                {
                    Reading r = new Reading();
                    r.Ok = true;
                    r.Soc = Clamp(bs.Value);
                    return r;
                }
            }
            return new Reading();
        }

        // an ES.GetStatus result -> a reading (null without bat_soc); also the brother's state.json
        public static Reading FromEs(Dictionary<string, object> es)
        {
            double? soc = Num(es, "bat_soc");
            if (!soc.HasValue) return null;
            Reading r = new Reading();
            r.Ok = true;
            r.Raw = es;
            r.Soc = Clamp(soc.Value);
            r.Grid = Num(es, "ongrid_power");
            r.Backup = Num(es, "offgrid_power");
            r.Solar = Num(es, "pv_power");
            r.Battery = Num(es, "bat_power");
            r.CapWh = Num(es, "bat_cap");
            // counters: grid / load in Wh, solar in 0.01 kWh (Rev 3.1.2); 0 = not counted on this firmware (Venus A v148: solar always 0) -> not shown
            r.GridInKwh = Kwh(Num(es, "total_grid_input_energy"), 0.001);
            r.GridOutKwh = Kwh(Num(es, "total_grid_output_energy"), 0.001);
            r.PvKwh = Kwh(Num(es, "total_pv_energy"), 0.01);
            r.LoadKwh = Kwh(Num(es, "total_load_energy"), 0.001);
            return r;
        }

        static double? Kwh(double? v, double k)
        {
            if (!v.HasValue || v.Value <= 0) return null;
            return v.Value * k;
        }

        // battery details (temperature, Wh left, rated Wh) - firmware 150+ only; one try
        public static BatInfo Battery(string ip, int port, int ver)
        {
            if (ver < BatMinVer) return null;
            Dictionary<string, object> b = Ask(ip, port, "Bat.GetStatus", 2000);
            if (b == null) return null;
            BatInfo i = new BatInfo();
            i.Temp = Num(b, "bat_temp");
            i.RemainWh = Num(b, "bat_capacity");
            i.RatedWh = Num(b, "rated_capacity");
            object c = Get(b, "charg_flag"), d = Get(b, "dischrg_flag");
            if (c is bool) i.CanCharge = (bool)c;
            if (d is bool) i.CanDischarge = (bool)d;
            if (i.Temp.HasValue && (i.Temp.Value < -40 || i.Temp.Value > 100)) i.Temp = null;
            return i;
        }

        // solar inputs PV1-PV4 (Venus A / D only). Some firmwares send PV1 power 10 times too high (seen on 148.3 and 150.9):
        // when volts x amps say it is 10x lower, it is divided by 10.
        public static List<PvInput> Solar(string ip, int port)
        {
            Dictionary<string, object> r = Ask(ip, port, "PV.GetStatus", 2000);
            if (r == null) return null;
            List<PvInput> list = new List<PvInput>();
            for (int n = 1; n <= 4; n++)
            {
                double? p = Num(r, "pv" + n + "_power");
                if (!p.HasValue) continue;
                PvInput x = new PvInput();
                x.N = n;
                x.Volt = Num(r, "pv" + n + "_voltage") ?? 0;
                x.Amp = Num(r, "pv" + n + "_current") ?? 0;
                x.Power = Math.Max(0, p.Value);
                x.Power = FixX10(x.Power, x.Volt, x.Amp);
                double? st = Num(r, "pv" + n + "_state");
                x.Work = st.HasValue && st.Value == 1;
                list.Add(x);
            }
            return list;
        }

        public static double FixX10(double power, double volt, double amp)
        {
            double vi = volt * amp;
            if (vi > 5 && power / vi > 7 && power / vi < 13) return power / 10;
            return power;
        }

        public static bool HasPvInputs(string name)
        {
            string n = (name ?? "").Replace(" ", "").ToLowerInvariant();
            return n.StartsWith("venusa") || n.StartsWith("venusd");
        }

        // the firmware number by Marstek.GetDevice to this address (for stations saved before it was remembered)
        public static int Firmware(string ip, int port)
        {
            Dictionary<string, object> r = Ask(ip, port, "Marstek.GetDevice", 2000);
            double? v = Num(r, "ver");
            return v.HasValue && v.Value > 0 && v.Value < 100000 ? (int)v.Value : 0;
        }

        static int Clamp(double v)
        {
            int s = (int)Math.Round(v);
            return s < 0 ? 0 : s > 100 ? 100 : s;
        }

        // Is there a Marstek station at this address? (manual IP)
        public static Device Probe(string ip, int port)
        {
            for (int i = 0; i < 2; i++)
            {
                Dictionary<string, object> r = Ask(ip, port, "Marstek.GetDevice", 2000);
                if (r != null)
                {
                    Device d = FromResult(r, null, ip, port);
                    if (d != null) return d;
                }
                Dictionary<string, object> es = Ask(ip, port, "ES.GetStatus", 2000);
                if (!Num(es, "bat_soc").HasValue && i == 1) es = AskFromListenPort(ip, port, "ES.GetStatus", 2000);
                if (Num(es, "bat_soc").HasValue)
                {
                    Device d = new Device();
                    d.Ip = ip;
                    d.Port = port;
                    return d;
                }
            }
            return null;
        }

        static Device FromResult(Dictionary<string, object> r, string src, string ip, int port)
        {
            Device d = new Device();
            d.Ip = ip;
            d.Port = port;
            d.Name = Convert.ToString(Get(r, "device")) ?? "";
            d.Mac = Convert.ToString(Get(r, "ble_mac")) ?? "";
            double? ver = Num(r, "ver");
            if (ver.HasValue && ver.Value > 0 && ver.Value < 100000) d.Ver = (int)ver.Value;
            if (src != null && src.Length > 0)
            {
                int dash = src.LastIndexOf('-');
                if (d.Name.Length == 0) d.Name = dash > 0 ? src.Substring(0, dash) : src;
                if (d.Mac.Length == 0 && dash > 0) d.Mac = src.Substring(dash + 1);
            }
            if (d.Name.Length == 0 && d.Mac.Length == 0 && r == null) return null;
            return d;
        }

        public static List<IPAddress> BroadcastTargets(List<IPAddress> sweep)
        {
            List<IPAddress> list = new List<IPAddress>();
            list.Add(IPAddress.Broadcast);
            NetworkInterface[] all;
            try { all = NetworkInterface.GetAllNetworkInterfaces(); }
            catch (Exception e) { Log.Write("interfaces: " + e.Message); return list; }
            foreach (NetworkInterface ni in all)
            {
                try
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback || ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                    foreach (UnicastIPAddressInformation ua in ni.GetIPProperties().UnicastAddresses)
                    {
                        if (ua.Address.AddressFamily != AddressFamily.InterNetwork || ua.IPv4Mask == null) continue;
                        byte[] a = ua.Address.GetAddressBytes();
                        if (a[0] == 169 && a[1] == 254) continue;
                        byte[] m = ua.IPv4Mask.GetAddressBytes();
                        byte[] b = new byte[4];
                        for (int i = 0; i < 4; i++) b[i] = (byte)(a[i] | ~m[i]);
                        IPAddress bc = new IPAddress(b);
                        if (!list.Contains(bc)) list.Add(bc);
                        if (sweep != null)
                            for (int i = 1; i < 255; i++)
                                if (i != a[3]) sweep.Add(new IPAddress(new byte[] { a[0], a[1], a[2], (byte)i }));
                    }
                }
                catch { }
            }
            return list;
        }

        // Finds stations in the local network: broadcast Marstek.GetDevice (as in Marstek's Local API document);
        // if nobody answers and sweep is true, the same request to every address of this PC's /24 networks.
        public static List<Device> Discover(bool sweep, int totalMs)
        {
            List<Device> found = new List<Device>();
            List<IPAddress> sweepList = sweep ? new List<IPAddress>() : null;
            List<IPAddress> bcast = BroadcastTargets(sweepList);
            try
            {
                using (Socket s = NewSocket(true))
                {
                    byte[] buf = new byte[16384];
                    DateTime start = DateTime.UtcNow, end = start.AddMilliseconds(totalMs), nextSend = start;
                    int rounds = 0;
                    bool bound = false;
                    while (DateTime.UtcNow < end)
                    {
                        if (rounds < 3 && DateTime.UtcNow >= nextSend)
                        {
                            byte[] q = Request("Marstek.GetDevice");
                            foreach (IPAddress t in bcast)
                                try { s.SendTo(q, new IPEndPoint(t, DefaultPort)); bound = true; } catch { }
                            if (rounds == 0 && sweepList != null)
                                foreach (IPAddress t in sweepList)
                                    try { s.SendTo(q, new IPEndPoint(t, DefaultPort)); bound = true; } catch { }
                            rounds++;
                            nextSend = nextSend.AddMilliseconds(1000);
                        }
                        if (!bound) { Thread.Sleep(200); continue; }
                        s.ReceiveTimeout = 250;
                        EndPoint ep = new IPEndPoint(IPAddress.Any, 0);
                        int n;
                        try { n = s.ReceiveFrom(buf, ref ep); }
                        catch (SocketException) { continue; }
                        Dictionary<string, object> d = Parse(buf, n);
                        if (d == null) continue;
                        string ip = ((IPEndPoint)ep).Address.ToString();
                        Dictionary<string, object> r = Get(d, "result") as Dictionary<string, object>;
                        string src = Convert.ToString(Get(d, "src"));
                        if (r == null && string.IsNullOrEmpty(src)) continue;
                        bool dup = false;
                        foreach (Device x in found) if (x.Ip == ip) dup = true;
                        if (dup) continue;
                        Device dev = FromResult(r, src, ip, DefaultPort);
                        if (dev != null) found.Add(dev);
                    }
                }
            }
            catch (Exception e)
            {
                Log.Write("discover: " + e.GetType().Name + " " + e.Message);
            }
            Log.Write("discover sweep=" + sweep + " targets=" + bcast.Count + (sweepList != null ? "+" + sweepList.Count : "") + " found=" + found.Count);
            return found;
        }

        // Broadcast first, then the /24 sweep.
        public static List<Device> FindAll()
        {
#if DEMO
            Thread.Sleep(3500);
            return new List<Device>();
#else
            List<Device> f = Discover(false, 3500);
            if (f.Count == 0) f = Discover(true, 4000);
            return f;
#endif
        }
    }
}
