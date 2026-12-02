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
        public string Mode;
        public DateTime At = DateTime.Now;
    }

    static class Station
    {
        public const int DefaultPort = 30000;
        static readonly string[] ReadOnlyMethods = { "Marstek.GetDevice", "ES.GetStatus", "Bat.GetStatus", "ES.GetMode" };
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
        public static Dictionary<string, object> Ask(string ip, int port, string method, int timeoutMs)
        {
            byte[] q = Request(method);
            IPAddress addr;
            if (!IPAddress.TryParse(ip, out addr)) return null;
            try
            {
                using (Socket s = NewSocket(false))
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

        // ES.GetStatus (3 tries), then Bat.GetStatus (2 tries). Stations drop packets now and then.
        // work mode (Auto / UPS / Manual / Passive), as the Local API reports it — asked rarely (window open, every 5th poll); stations drop packets: 3 tries
        public static string Mode(string ip, int port)
        {
            for (int i = 0; i < 3; i++)
            {
                object v = Get(Ask(ip, port, "ES.GetMode", 2000), "mode");
                if (v != null) return Convert.ToString(v);
                Thread.Sleep(400);
            }
            return null;
        }

        public static Reading Read(string ip, int port)
        {
            for (int i = 0; i < 3; i++)
            {
                Dictionary<string, object> es = Ask(ip, port, "ES.GetStatus", 2000);
                double? soc = Num(es, "bat_soc");
                if (soc.HasValue)
                {
                    Reading r = new Reading();
                    r.Ok = true;
                    r.Soc = Clamp(soc.Value);
                    r.Grid = Num(es, "ongrid_power");
                    r.Backup = Num(es, "offgrid_power");
                    r.Solar = Num(es, "pv_power");
                    r.Battery = Num(es, "bat_power");
                    r.CapWh = Num(es, "bat_cap");
                    return r;
                }
                Thread.Sleep(400);
            }
            for (int i = 0; i < 2; i++)
            {
                Dictionary<string, object> bat = Ask(ip, port, "Bat.GetStatus", 2000);
                double? soc = Num(bat, "soc");
                if (soc.HasValue)
                {
                    Reading r = new Reading();
                    r.Ok = true;
                    r.Soc = Clamp(soc.Value);
                    return r;
                }
                Thread.Sleep(400);
            }
            return new Reading();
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
