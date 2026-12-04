// Marstek Tray (unofficial) — the home setup of the author's brother (04.12): ONE computer (the laptop) asks the station,
// the PCs show its data. Switched on by the old program's data\config.json next to the exe, nothing else changes:
//   source_file ""          -> "laptop": asks the station not more often than once in 600 s, writes data\state.json after every pass,
//                              copies it with scp to every share_to PC, listens on 127.0.0.1:link_port for the PCs' buttons and keeps
//                              ssh -R tunnels to them, eco (eco_local_auto + the "Eco" window), autostart = HKCU Run "MarstekTray".
//   source_file "state.json" -> "PC": never asks the station; shows the file the laptop copies; "Refresh" / "Eco" go to the laptop
//                              through 127.0.0.1:link_port (the laptop's tunnel).
// Formats = the old Python program (share.py, link.py, power_plan.py, state.py, config.py of 02.12), so old and new ones mix.
// Without data\config.json next to the exe: the usual program, nothing here runs.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace MarstekTray
{
    // ---------- the old program's data\config.json (read, and written back with .bak like config.py) ----------
    class BratCfg
    {
        public readonly string Path, DataDir;
        Dictionary<string, object> d;
        readonly object gate = new object();
        public static readonly Regex SshAlias = new Regex(@"^[A-Za-z0-9][A-Za-z0-9._@-]{0,63}$");
        static readonly Regex SharePathRx = new Regex(@"^(?!-)(?!.*\.\.)[A-Za-z0-9._/\\:-]{1,200}$");
        public static readonly Regex Guid = new Regex(@"^[0-9a-fA-F]{8}-(?:[0-9a-fA-F]{4}-){3}[0-9a-fA-F]{12}$");
        public const string LocalCmd = "cmd";

        BratCfg(string path, Dictionary<string, object> raw) { Path = path; DataDir = System.IO.Path.GetDirectoryName(path); d = raw; }

        public static BratCfg Read(string path)
        {
            Dictionary<string, object> raw = ReadJson(path);
            if (raw == null) raw = ReadJson(path + ".bak");
            return raw == null ? null : new BratCfg(path, raw);
        }

        public static Dictionary<string, object> ReadJson(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                string t = File.ReadAllText(path, Encoding.UTF8).TrimStart('\uFEFF');
                return new JavaScriptSerializer { MaxJsonLength = 1024 * 1024 }.DeserializeObject(t) as Dictionary<string, object>;
            }
            catch { return null; }
        }

        object Get(string k) { lock (gate) { object v; return d.TryGetValue(k, out v) ? v : null; } }

        public string Str(string k) { object v = Get(k); return v as string ?? ""; }
        public bool Bool(string k, bool def) { object v = Get(k); return v is bool ? (bool)v : def; }
        public int Int(string k, int def, int lo, int hi)
        {
            object v = Get(k);
            if (v == null || v is bool || v is string) return def;
            try { double x = Convert.ToDouble(v, CultureInfo.InvariantCulture); int i = (int)x; return i < lo ? lo : i > hi ? hi : i; } catch { return def; }
        }

        public string Ip { get { return Str("ip").Trim(); } }
        public int Port { get { return Int("port", 30000, 1, 65535); } }
        public string BleMac { get { return Str("ble_mac").Trim(); } }
        public string Model { get { return Str("model"); } }
        public int PollSeconds { get { return Int("poll_seconds", 60, 60, 3600); } }
        public int ExtraBatteries { get { return Int("extra_batteries", 0, 0, 5); } }
        public int LowPercent { get { return Int("low_percent", 20, 1, 99); } }
        public string SourceFile { get { string s = Str("source_file").Trim(); return s.Length > 260 ? "" : s; } }
        public int LinkPort { get { return Int("link_port", 0, 0, 65535); } }
        public int LinkRemotePort { get { return Int("link_remote_port", 0, 0, 65535); } }
        public string SharePath { get { string s = Str("share_path"); return SharePathRx.IsMatch(s) ? s : "marstek/data/state.json"; } }
        public bool Autostart { get { return Bool("autostart", false); } }
        public bool EcoLocalAuto { get { return Bool("eco_local_auto", false); } }
        public bool EcoManual { get { return Bool("eco_manual", false); } }
        public bool EcoAsk { get { return Bool("eco_ask", false); } }
        public string EcoLocalName { get { return Str("eco_local_name"); } }

        public List<string> ShareTo
        {
            get
            {
                List<string> l = new List<string>();
                object[] a = Get("share_to") as object[];
                if (a != null) foreach (object o in a) { string s = o as string; if (s != null && SshAlias.IsMatch(s) && !l.Contains(s) && l.Count < 8) l.Add(s); }
                return l;
            }
        }

        // [{"name", "ssh"}]
        public List<KeyValuePair<string, string>> EcoRemote
        {
            get
            {
                List<KeyValuePair<string, string>> l = new List<KeyValuePair<string, string>>();
                object[] a = Get("eco_remote") as object[];
                if (a != null)
                    foreach (object o in a)
                    {
                        Dictionary<string, object> e = o as Dictionary<string, object>;
                        object ssh, name;
                        if (e == null || !e.TryGetValue("ssh", out ssh) || !(ssh is string) || !SshAlias.IsMatch((string)ssh)) continue;
                        e.TryGetValue("name", out name);
                        l.Add(new KeyValuePair<string, string>((string)ssh, name as string ?? (string)ssh));
                    }
                return l;
            }
        }

        // argv list, the first one an absolute path; null = not set
        public string[] Argv(string k)
        {
            object[] a = Get(k) as object[];
            if (a == null || a.Length == 0 || a.Length > 16) return null;
            string[] r = new string[a.Length];
            for (int i = 0; i < a.Length; i++)
            {
                string s = a[i] as string;
                if (string.IsNullOrEmpty(s) || Regex.IsMatch(s, @"[\x00-\x1f]")) return null;
                r[i] = s;
            }
            return System.IO.Path.IsPathRooted(r[0]) ? r : null;
        }

        // {"local" | alias: GUID | "cmd"}
        public Dictionary<string, string> EcoSaved
        {
            get
            {
                Dictionary<string, string> r = new Dictionary<string, string>();
                Dictionary<string, object> m = Get("eco_saved") as Dictionary<string, object>;
                if (m != null)
                    foreach (KeyValuePair<string, object> kv in m)
                    {
                        string s = kv.Value as string;
                        if (s == null || !(kv.Key == "local" || SshAlias.IsMatch(kv.Key))) continue;
                        if (Guid.IsMatch(s) || (kv.Key == "local" && s == LocalCmd)) r[kv.Key] = s.ToLowerInvariant();
                    }
                return r;
            }
        }

        public void Set(string k, object v) { lock (gate) d[k] = v; }

        public void SetSaved(Dictionary<string, string> saved)
        {
            Dictionary<string, object> m = new Dictionary<string, object>();
            foreach (KeyValuePair<string, string> kv in saved) m[kv.Key] = kv.Value;
            Set("eco_saved", m);
        }

        // like config.py save(): temp file -> the old one to .bak -> replace; UTF-8 without BOM; unknown keys stay as they were
        public void Save()
        {
            lock (gate)
            {
                try
                {
                    string tmp = Path + ".tmp";
                    File.WriteAllText(tmp, Pretty(new JavaScriptSerializer { MaxJsonLength = 1024 * 1024 }.Serialize(d)), new UTF8Encoding(false));
                    if (File.Exists(Path)) { File.Copy(Path, Path + ".bak", true); File.Replace(tmp, Path, null); }
                    else File.Move(tmp, Path);
                }
                catch (Exception e) { Log.Write("role: cannot save " + Path + ": " + e.Message); }
            }
        }

        // two-space indent (the file is edited by hand, like config.py's indent=2)
        static string Pretty(string json)
        {
            StringBuilder sb = new StringBuilder();
            int ind = 0; bool str = false;
            for (int i = 0; i < json.Length; i++)
            {
                char c = json[i];
                if (str) { sb.Append(c); if (c == '\\') { sb.Append(json[++i]); } else if (c == '"') str = false; continue; }
                switch (c)
                {
                    case '"': str = true; sb.Append(c); break;
                    case '{': case '[':
                        if (i + 1 < json.Length && (json[i + 1] == '}' || json[i + 1] == ']')) { sb.Append(c).Append(json[++i]); break; }
                        sb.Append(c).Append('\n').Append(' ', 2 * ++ind); break;
                    case '}': case ']': sb.Append('\n').Append(' ', 2 * --ind).Append(c); break;
                    case ',': sb.Append(",\n").Append(' ', 2 * ind); break;
                    case ':': sb.Append(": "); break;
                    default: sb.Append(c); break;
                }
            }
            return sb.ToString();
        }
    }

    static class Rol
    {
        public static BratCfg C;
        public static bool On { get { return C != null; } }
        public static bool Laptop { get { return C != null && C.SourceFile.Length == 0; } }
        public static bool Pc { get { return C != null && C.SourceFile.Length > 0; } }
        // Vanya's rule (02.12): the station is asked only by the laptop and not more often than every 10 minutes
        public const int LaptopPoll = 600;
        public const int ManualGap = 120;          // "Refresh": not sooner than 2 min after ANY pass (poller.py MANUAL_GAP_SECONDS)
        public const int StaleSeconds = 25 * 60;   // share.py STALE_SECONDS: the PC shows "?" when the file is older
        public const int FailsOffline = 2;         // poller.py FAILS_OFFLINE
        public const string RunName = "MarstekTray";   // the old program's autostart name: taken over, our own one is not written
        public static int MinPoll { get { return Laptop ? Math.Max(LaptopPoll, C.PollSeconds) : 0; } }

        public static void Load()
        {
            try
            {
                string p = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "data", "config.json");
                if (!File.Exists(p)) return;
                C = BratCfg.Read(p);
                if (C == null) { Log.Write("role: data\\config.json next to the exe is not readable - the usual program"); return; }
                Log.Write("role: " + (Laptop ? "LAPTOP (asks the station every " + MinPoll + " s, shares to " + string.Join(", ", C.ShareTo.ToArray()) + ", link 127.0.0.1:" + C.LinkPort + " <- PCs' " + C.LinkRemotePort + ")"
                    : "PC (file mode: the station is never asked from here; data from " + StatePath + ", laptop link 127.0.0.1:" + C.LinkPort + ")") + "; config " + p);
            }
            catch (Exception e) { C = null; Log.Write("role: " + e.Message); }
        }

        public static string StatePath
        {
            get
            {
                if (C == null) return "";
                string s = Laptop ? "state.json" : Environment.ExpandEnvironmentVariables(C.SourceFile);
                return Path.IsPathRooted(s) ? s : Path.Combine(C.DataDir, s);
            }
        }

        public static string OpenSsh(string exe)
        {
            string dir = Path.Combine(Environment.GetEnvironmentVariable("SystemRoot") ?? @"C:\Windows", @"System32\OpenSSH");
#if STEND
            string over = Environment.GetEnvironmentVariable("MARSTEK_OPENSSH_DIR");
            if (!string.IsNullOrEmpty(over)) dir = over;
#endif
            string p = Path.Combine(dir, exe);
            return File.Exists(p) ? p : exe;
        }

        // "venus_a" -> "VenusA" (the name Marstek.GetDevice gives, what Stancii / Station expect)
        public static string NameOf(string model)
        {
            StringBuilder sb = new StringBuilder();
            foreach (string part in (model ?? "").Split('_', ' ', '-'))
                if (part.Length > 0) sb.Append(char.ToUpperInvariant(part[0])).Append(part.Substring(1));
            return sb.ToString();
        }

        public static double Unix(DateTime t) { return (t.ToUniversalTime() - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds; }
        public static DateTime FromUnix(double s) { return new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(s).ToLocalTime(); }

        public static double? Num(object v)
        {
            if (v == null || v is bool || v is string) return null;
            try { double x = Convert.ToDouble(v, CultureInfo.InvariantCulture); return double.IsNaN(x) || double.IsInfinity(x) ? (double?)null : x; } catch { return null; }
        }

        public static object Get(Dictionary<string, object> d, string k) { object v; return d != null && d.TryGetValue(k, out v) ? v : null; }

        // ---------- state.json (share.py) ----------
        public static Dictionary<string, object> ReadState(string path)
        {
            Dictionary<string, object> s = BratCfg.ReadJson(path);   // half a file (scp still writing) -> null, read again next time
            if (s == null || Num(Get(s, "format")) != 1 || !(Get(s, "entries") is Dictionary<string, object>)) return null;
            return s;
        }

        public static void WriteState(string path, Dictionary<string, object> s)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, new JavaScriptSerializer { MaxJsonLength = 1024 * 1024 }.Serialize(s), new UTF8Encoding(false));
            if (File.Exists(path)) File.Replace(tmp, path, null); else File.Move(tmp, path);
        }

        // the work mode from a state: entries["ES.GetMode"].result.mode (the old program and our laptop since 04.12 write it; an older laptop - null)
        public static string ModeOf(Dictionary<string, object> s)
        {
            Dictionary<string, object> en = Get(s, "entries") as Dictionary<string, object>;
            object m = Get(Get(Get(en, "ES.GetMode") as Dictionary<string, object>, "result") as Dictionary<string, object>, "mode");
            string t = m == null || m is Dictionary<string, object> || m is object[] ? null : Convert.ToString(m, CultureInfo.InvariantCulture).Trim();
            return string.IsNullOrEmpty(t) ? null : t.Length > 24 ? t.Substring(0, 24) : t;
        }

        // the reading from a state: ES.GetStatus result, else Bat.GetStatus soc
        public static Reading ReadingOf(Dictionary<string, object> s)
        {
            Dictionary<string, object> en = Get(s, "entries") as Dictionary<string, object>;
            Dictionary<string, object> es = Get(Get(en, "ES.GetStatus") as Dictionary<string, object>, "result") as Dictionary<string, object>;
            Reading r = Station.FromEs(es);
            double? ts = Num(Get(Get(en, "ES.GetStatus") as Dictionary<string, object>, "ts"));
            if (r == null)
            {
                Dictionary<string, object> be = Get(en, "Bat.GetStatus") as Dictionary<string, object>;
                double? soc = Num(Get(Get(be, "result") as Dictionary<string, object>, "soc"));
                if (!soc.HasValue) return null;
                r = new Reading(); r.Ok = true; r.Soc = Math.Max(0, Math.Min(100, (int)Math.Round(soc.Value)));
                ts = Num(Get(be, "ts"));
            }
            if (ts.HasValue && ts.Value > 0 && ts.Value < 4102444800) r.At = FromUnix(ts.Value);
            return r;
        }

        // ---------- texts of this mode (own small table, 4 languages; Lang.cs is generated) ----------
        static readonly Dictionary<string, string[]> texts = new Dictionary<string, string[]>
        {
            //                      en, uk, pl, de
            { "eco_menu", new[] { "Eco mode…", "Еко-режим…", "Tryb eko…", "Eco-Modus…" } },
            { "eco_title", new[] { "Eco mode", "Еко-режим", "Tryb eko", "Eco-Modus" } },
            { "eco_text", new[] { "Which computers? Eco: the power saver (the laptop: its own program). Normal: back as it was.", "Які комп'ютери? Еко — економія енергії (ноутбук — своя програма). Звичайний — повернути як було.", "Które komputery? Eko — oszczędzanie energii (laptop — własny program). Normalny — przywrócić jak było.", "Welche Computer? Eco — Energiesparen (Laptop: eigenes Programm). Normal — zurück wie vorher." } },
            { "eco_on", new[] { "Eco", "Еко", "Eko", "Eco" } },
            { "eco_off", new[] { "Normal", "Звичайний", "Normalny", "Normal" } },
            { "cancel", new[] { "Cancel", "Скасувати", "Anuluj", "Abbrechen" } },
            { "eco_wait", new[] { "Asking the laptop…", "Питаю ноутбук…", "Pytam laptopa…", "Frage den Laptop…" } },
            { "link_off", new[] { "The laptop does not answer (off or asleep?). The data comes from it every 10 minutes.", "Ноутбук не відповідає (вимкнений чи спить?). Дані йдуть з нього раз на 10 хвилин.", "Laptop nie odpowiada (wyłączony lub uśpiony?). Dane przychodzą z niego co 10 minut.", "Der Laptop antwortet nicht (aus oder im Ruhezustand?). Die Daten kommen alle 10 Minuten von ihm." } },
            { "eco_done_on", new[] { "Eco on: {0}", "Еко увімкнено: {0}", "Eko włączone: {0}", "Eco an: {0}" } },
            { "eco_done_off", new[] { "Back to normal: {0}", "Повернуто звичайний: {0}", "Przywrócono normalny: {0}", "Zurück auf normal: {0}" } },
            { "eco_done_fail", new[] { "Could not switch: {0}", "Не вдалося перемкнути: {0}", "Nie udało się przełączyć: {0}", "Umschalten fehlgeschlagen: {0}" } },
            { "eco_done_missing", new[] { "No power saver scheme on: {0}", "Немає схеми «Економія енергії»: {0}", "Brak schematu oszczędzania energii: {0}", "Kein Energiesparplan auf: {0}" } },
            { "eco_sent", new[] { "Sent to the laptop", "Передано ноутбуку", "Przekazano laptopowi", "An den Laptop gesendet" } },
        };

        public static string R(string key)
        {
            string[] t;
            if (!texts.TryGetValue(key, out t)) return key;
            int i = Array.IndexOf(Lang.Codes, Lang.Current);
            return t[i >= 0 && i < t.Length ? i : 0];
        }
    }

    // ---------- child processes: hidden, and killed with us even if we crash (a Job object) ----------
    static class Deti
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateJobObject(IntPtr a, string name);
        [DllImport("kernel32.dll")] static extern bool SetInformationJobObject(IntPtr job, int cls, IntPtr info, uint len);
        [DllImport("kernel32.dll")] static extern bool AssignProcessToJobObject(IntPtr job, IntPtr proc);
        [StructLayout(LayoutKind.Sequential)] struct BasicLimit { public long a, b; public uint Flags; public UIntPtr c, d; public uint e; public UIntPtr f; public uint g, h; }
        [StructLayout(LayoutKind.Sequential)] struct IoCounters { public ulong a, b, c, d, e, f; }
        [StructLayout(LayoutKind.Sequential)] struct ExtLimit { public BasicLimit Basic; public IoCounters Io; public UIntPtr p1, p2, p3, p4; }
        static IntPtr job = IntPtr.Zero;
        static readonly object gate = new object();

        static IntPtr Job()
        {
            lock (gate)
            {
                if (job != IntPtr.Zero) return job;
                IntPtr j = CreateJobObject(IntPtr.Zero, null);
                ExtLimit l = new ExtLimit();
                l.Basic.Flags = 0x2000;   // JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE
                int len = Marshal.SizeOf(typeof(ExtLimit));
                IntPtr p = Marshal.AllocHGlobal(len);
                try { Marshal.StructureToPtr(l, p, false); SetInformationJobObject(j, 9, p, (uint)len); }
                finally { Marshal.FreeHGlobal(p); }
                job = j;
                return j;
            }
        }

        public static Process Start(string exe, string[] args, string cwd, bool capture)
        {
            ProcessStartInfo si = new ProcessStartInfo(exe, Join(args));
            si.UseShellExecute = false; si.CreateNoWindow = true;
            si.WindowStyle = ProcessWindowStyle.Hidden;
            si.RedirectStandardInput = true;
            si.RedirectStandardOutput = capture; si.RedirectStandardError = capture;
            if (capture) { si.StandardOutputEncoding = Encoding.UTF8; si.StandardErrorEncoding = Encoding.UTF8; }
            if (!string.IsNullOrEmpty(cwd)) si.WorkingDirectory = cwd;
            Process p = Process.Start(si);
            try { AssignProcessToJobObject(Job(), p.Handle); } catch { }
            try { p.StandardInput.Close(); } catch { }
            return p;
        }

        // run and wait; code (-1 = did not start, -2 = timeout, killed), output
        public static int Run(string exe, string[] args, string cwd, int timeoutMs, out string output)
        {
            output = "";
            try
            {
                using (Process p = Start(exe, args, cwd, true))
                {
                    StringBuilder o = new StringBuilder();
                    p.OutputDataReceived += delegate(object s, DataReceivedEventArgs e) { if (e.Data != null) lock (o) o.AppendLine(e.Data); };
                    p.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e) { if (e.Data != null) lock (o) o.AppendLine(e.Data); };
                    p.BeginOutputReadLine(); p.BeginErrorReadLine();
                    if (!p.WaitForExit(timeoutMs)) { try { p.Kill(); } catch { } output = "timeout"; return -2; }
                    p.WaitForExit();
                    lock (o) output = o.ToString();
                    return p.ExitCode;
                }
            }
            catch (Exception e) { output = e.Message; return -1; }
        }

        // Windows command-line quoting (CommandLineToArgvW rules)
        static string Join(string[] args)
        {
            StringBuilder sb = new StringBuilder();
            foreach (string a in args)
            {
                if (sb.Length > 0) sb.Append(' ');
                if (a.Length > 0 && a.IndexOfAny(new[] { ' ', '\t', '"' }) < 0) { sb.Append(a); continue; }
                sb.Append('"');
                int bs = 0;
                foreach (char c in a)
                {
                    if (c == '\\') { bs++; continue; }
                    if (c == '"') { sb.Append('\\', bs * 2 + 1); bs = 0; sb.Append('"'); continue; }
                    sb.Append('\\', bs); bs = 0; sb.Append(c);
                }
                sb.Append('\\', bs * 2).Append('"');
            }
            return sb.ToString();
        }
    }

    // ---------- the link: one JSON line in, one out (link.py) ----------
    class LinkServer
    {
        TcpListener l;
        readonly Func<Dictionary<string, object>, Dictionary<string, object>> handle;
        public LinkServer(Func<Dictionary<string, object>, Dictionary<string, object>> h) { handle = h; }

        public bool Start(int port)
        {
            try { l = new TcpListener(IPAddress.Loopback, port); l.Start(8); }
            catch (Exception e) { Log.Write("link: cannot listen on 127.0.0.1:" + port + ": " + e.Message + " - the PCs' buttons will not work"); l = null; return false; }
            Thread t = new Thread(Accept); t.IsBackground = true; t.Start();
            Log.Write("link: listening on 127.0.0.1:" + port + " for the PCs' buttons");
            return true;
        }

        public void Stop() { try { if (l != null) l.Stop(); } catch { } }

        void Accept()
        {
            while (true)
            {
                TcpClient c;
                try { c = l.AcceptTcpClient(); } catch { return; }
                ThreadPool.QueueUserWorkItem(delegate { Serve(c); });
            }
        }

        void Serve(TcpClient c)
        {
            using (c)
            {
                try
                {
                    c.ReceiveTimeout = c.SendTimeout = 20000;
                    NetworkStream ns = c.GetStream();
                    Dictionary<string, object> ans;
                    try
                    {
                        Dictionary<string, object> req = new JavaScriptSerializer().DeserializeObject(Link.ReadLine(ns)) as Dictionary<string, object>;
                        ans = req == null ? Link.Err("unknown command") : handle(req);
                    }
                    catch (Exception e) { Log.Write("link: request failed: " + e.Message); ans = Link.Err("failed"); }
                    byte[] b = Encoding.UTF8.GetBytes(new JavaScriptSerializer { MaxJsonLength = 1024 * 1024 }.Serialize(ans) + "\n");
                    ns.Write(b, 0, b.Length);
                }
                catch { }
            }
        }
    }

    static class Link
    {
        public const int MaxLine = 64 * 1024;
        public static Dictionary<string, object> Err(string e) { Dictionary<string, object> d = new Dictionary<string, object>(); d["ok"] = false; d["error"] = e; return d; }

        public static string ReadLine(Stream s)
        {
            MemoryStream ms = new MemoryStream();
            byte[] b = new byte[4096];
            while (ms.Length < MaxLine)
            {
                int n = s.Read(b, 0, b.Length);
                if (n <= 0) break;
                int nl = Array.IndexOf(b, (byte)'\n', 0, n);
                ms.Write(b, 0, nl >= 0 ? nl : n);
                if (nl >= 0) break;
            }
            return Encoding.UTF8.GetString(ms.ToArray());
        }

        // the PC: one request to the laptop through the tunnel; null = the laptop does not answer
        public static Dictionary<string, object> Ask(int port, Dictionary<string, object> req, int timeoutMs = 20000)
        {
            try
            {
                using (TcpClient c = new TcpClient())
                {
                    IAsyncResult ar = c.BeginConnect(IPAddress.Loopback, port, null, null);
                    if (!ar.AsyncWaitHandle.WaitOne(3000)) return null;
                    c.EndConnect(ar);
                    c.ReceiveTimeout = c.SendTimeout = timeoutMs;
                    NetworkStream ns = c.GetStream();
                    byte[] b = Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(req) + "\n");
                    ns.Write(b, 0, b.Length);
                    string line = ReadLine(ns);
                    return line.Length == 0 ? null : new JavaScriptSerializer { MaxJsonLength = 1024 * 1024 }.DeserializeObject(line) as Dictionary<string, object>;
                }
            }
            catch { return null; }
        }
    }

    // ---------- the laptop keeps one ssh -R per PC (the laptop has no ssh server and a "Public" network) ----------
    class Tunnels
    {
        readonly List<string> aliases;
        readonly int local, remote;
        volatile bool stop;
        readonly Dictionary<string, Process> procs = new Dictionary<string, Process>();
        const int ReconnectSeconds = 60;

        public Tunnels(List<string> a, int localPort, int remotePort) { aliases = a; local = localPort; remote = remotePort; }

        public void Start()
        {
            foreach (string a in aliases) { string al = a; Thread t = new Thread(delegate() { Keep(al); }); t.IsBackground = true; t.Start(); }
        }

        public void Stop()
        {
            stop = true;
            lock (procs) foreach (Process p in procs.Values) { try { if (!p.HasExited) p.Kill(); } catch { } }
        }

        void Keep(string alias)
        {
            bool? up = null;
            string ssh = Rol.OpenSsh("ssh.exe");
            string[] args = { "-N", "-o", "BatchMode=yes", "-o", "ExitOnForwardFailure=yes", "-o", "ConnectTimeout=5", "-o", "ServerAliveInterval=30",
                              "-o", "ServerAliveCountMax=3", "-R", "127.0.0.1:" + remote + ":127.0.0.1:" + local, alias };
            while (!stop)
            {
                DateTime started = DateTime.UtcNow;
                try
                {
                    using (Process p = Deti.Start(ssh, args, null, false))
                    {
                        lock (procs) procs[alias] = p;
                        if (stop) { try { p.Kill(); } catch { } }
                        // alive after 10 s = the forward is set up (ExitOnForwardFailure would have ended it)
                        if (!p.WaitForExit(10000))
                        {
                            if (up != true) Log.Write("link: tunnel to " + alias + " is up");
                            up = true;
                            p.WaitForExit();
                        }
                        lock (procs) procs.Remove(alias);
                    }
                }
                catch (Exception e) { Log.Write("link: cannot start ssh for " + alias + ": " + e.Message); }
                if (stop) return;
                if (up != false) Log.Write("link: tunnel to " + alias + " is down (off? asleep?) - trying again every " + ReconnectSeconds + " s quietly");
                up = false;
                int wait = (int)Math.Max(5, ReconnectSeconds - (DateTime.UtcNow - started).TotalSeconds);
                for (int i = 0; i < wait * 2 && !stop; i++) Thread.Sleep(500);
            }
        }
    }

    // ---------- the laptop: state.json after every pass + scp to every share_to PC (share.py Sharer) ----------
    class Sharer
    {
        readonly BratCfg c;
        public readonly string Path;
        readonly object gate = new object();
        bool busy;
        readonly Dictionary<string, bool> last = new Dictionary<string, bool>();
        // entries like poller.py: the last good result stays when a later pass fails, status = the LAST attempt
        Dictionary<string, object> esRes, batRes, modeRes;
        double? esTs, batTs, modeTs, lastOk;
        string esStatus = "none", batStatus = "none", modeStatus = "none";
        int fails;
        bool online;
        readonly List<int> socHist = new List<int>();
        public DateTime Written = DateTime.MinValue;

        public Sharer(BratCfg cfg) { c = cfg; Path = Rol.StatePath; }

        public bool Online { get { lock (gate) return online; } }

        // what state.py looks at: the last known ES.GetStatus result (with _soc_falling) / Bat soc, online
        public Dictionary<string, object> Es { get { lock (gate) return esRes; } }
        public Dictionary<string, object> Bat { get { lock (gate) return batRes; } }

        // a restart: the previous run's last pass still counts (poller.py resume) - true when it is fresh enough
        public bool Resume(Dictionary<string, object> s, string ip)
        {
            double? written = Rol.Num(Rol.Get(s, "written"));
            if (!written.HasValue || (Rol.Get(s, "ip") as string) != ip) return false;
            double age = Rol.Unix(DateTime.Now) - written.Value;
            if (age < 0 || age >= Rol.MinPoll) return false;
            lock (gate)
            {
                Dictionary<string, object> en = Rol.Get(s, "entries") as Dictionary<string, object>;
                Dictionary<string, object> es = Rol.Get(en, "ES.GetStatus") as Dictionary<string, object>, bt = Rol.Get(en, "Bat.GetStatus") as Dictionary<string, object>;
                esRes = Rol.Get(es, "result") as Dictionary<string, object>; esTs = Rol.Num(Rol.Get(es, "ts")); esStatus = Rol.Get(es, "status") as string ?? "none";
                batRes = Rol.Get(bt, "result") as Dictionary<string, object>; batTs = Rol.Num(Rol.Get(bt, "ts")); batStatus = Rol.Get(bt, "status") as string ?? "none";
                Dictionary<string, object> md = Rol.Get(en, "ES.GetMode") as Dictionary<string, object>;
                modeRes = Rol.Get(md, "result") as Dictionary<string, object>; modeTs = Rol.Num(Rol.Get(md, "ts")); modeStatus = Rol.Get(md, "status") as string ?? "none";
                if (modeRes == null) modeTs = null;
                if (esRes == null && esTs.HasValue) esTs = null;
                lastOk = Rol.Num(Rol.Get(s, "last_ok"));
                online = Rol.Get(s, "online") is bool && (bool)Rol.Get(s, "online");
                double? soc = Rol.Num(Rol.Get(esRes, "bat_soc"));
                if (soc.HasValue) socHist.Add((int)soc.Value);
                Written = Rol.FromUnix(written.Value);
            }
            return true;
        }

        public void After(StationRun s, Reading r)
        {
            lock (gate)
            {
                double now = Rol.Unix(DateTime.Now);
                if (r.Ok && r.Raw != null)
                {
                    Dictionary<string, object> res = new Dictionary<string, object>(r.Raw);
                    double? soc = Rol.Num(Rol.Get(res, "bat_soc"));
                    bool falling = false;
                    if (soc.HasValue)
                    {
                        for (int i = Math.Max(0, socHist.Count - 2); i < socHist.Count; i++) if (socHist[i] > soc.Value) falling = true;
                        socHist.Add((int)soc.Value);
                        if (socHist.Count > 3) socHist.RemoveAt(0);
                    }
                    res["_soc_falling"] = falling;
                    esRes = res; esTs = now; esStatus = "ok";
                }
                else if (r.Ok)
                {
                    Dictionary<string, object> res = new Dictionary<string, object>();
                    res["soc"] = r.Soc;
                    batRes = res; batTs = now; batStatus = "ok";
                    if (esStatus == "ok" || esStatus == "none") esStatus = "noanswer";
                }
                else
                {
                    esStatus = "noanswer";
                    if (batRes != null) batStatus = "noanswer";
                }
                // ES.GetMode: asked in this pass only now and then (RoleWantMode); not answered -> the last result stays, status noanswer
                if (r.ModeRaw != null) { modeRes = new Dictionary<string, object>(r.ModeRaw); modeTs = now; modeStatus = "ok"; }
                else if (r.ModeAsked) modeStatus = "noanswer";
                if (r.Ok) { fails = 0; online = true; lastOk = now; }
                else if (++fails >= Rol.FailsOffline) online = false;
            }
            Dictionary<string, object> st = State();
            try { Rol.WriteState(Path, st); }
            catch (Exception e) { Log.Write("share: cannot write " + Path + ": " + e.Message); return; }
            Push();
        }

        public Dictionary<string, object> State()
        {
            lock (gate)
            {
                Dictionary<string, object> d = new Dictionary<string, object>();
                d["format"] = 1;
                d["written"] = Rol.Unix(DateTime.Now);
                Written = DateTime.Now;
                d["online"] = online;
                d["last_ok"] = lastOk;
                d["ip"] = c.Ip; d["port"] = c.Port; d["model"] = c.Model;
                d["poll_seconds"] = Rol.MinPoll;
                Dictionary<string, object> en = new Dictionary<string, object>();
                if (esStatus != "none" || esRes != null) en["ES.GetStatus"] = Entry(esRes, esTs, esStatus);
                if (batStatus != "none" || batRes != null) en["Bat.GetStatus"] = Entry(batRes, batTs, batStatus);
                if (modeStatus != "none" || modeRes != null) en["ES.GetMode"] = Entry(modeRes, modeTs, modeStatus);
                d["entries"] = en;
                return d;
            }
        }

        static Dictionary<string, object> Entry(Dictionary<string, object> res, double? ts, string status)
        {
            Dictionary<string, object> e = new Dictionary<string, object>();
            e["result"] = res; e["ts"] = res != null ? ts : null; e["status"] = status;
            return e;
        }

        void Push()
        {
            List<string> targets = c.ShareTo;
            if (targets.Count == 0) return;
            lock (gate) { if (busy) { Log.Write("share: previous copy still running, this pass is skipped"); return; } busy = true; }
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string scp = Rol.OpenSsh("scp.exe");
                    foreach (string alias in targets)
                    {
                        string outp;
                        // cwd + a bare file name: a "C:\..." path is never taken for a host name by scp
                        int code = Deti.Run(scp, new[] { "-q", "-B", "-o", "BatchMode=yes", "-o", "ConnectTimeout=4", "-o", "ServerAliveInterval=5", "-o", "ServerAliveCountMax=2",
                            System.IO.Path.GetFileName(Path), alias + ":" + c.SharePath }, System.IO.Path.GetDirectoryName(Path), 30000, out outp);
                        bool ok = code == 0;
                        bool was;
                        if (last.TryGetValue(alias, out was) && was == ok) continue;
                        last[alias] = ok;
                        string why = outp.Trim(); int nl = why.LastIndexOf('\n'); if (nl >= 0) why = why.Substring(nl + 1); if (why.Length > 120) why = why.Substring(0, 120);
                        Log.Write(ok ? "share: " + alias + " takes the data" : "share: " + alias + " does not take the data (code " + code + (why.Length > 0 ? ": " + why : "") + ") - off? skipped quietly until it answers");
                    }
                }
                finally { lock (gate) busy = false; }
            });
        }
    }

    // ---------- eco (power_plan.py EcoController, the parts this setup uses) ----------
    class Eco
    {
        readonly BratCfg c;
        readonly Action<string, List<string>> notify;   // kind (eco_on / eco_off / eco_normal / eco_failed / eco_missing), keys
        const string Saver = "a1841308-3541-4fab-bc81-f71556f20b4a";
        static readonly Regex AnyGuid = new Regex(@"[0-9a-fA-F]{8}-(?:[0-9a-fA-F]{4}-){3}[0-9a-fA-F]{12}");
        bool episode, restoreQueued, autoQueued;
        int calm, autoCalm;
        DateTime retryAt = DateTime.MinValue;
        readonly object gate = new object();
        readonly Queue<Action> queue = new Queue<Action>();
        bool working;

        public Eco(BratCfg cfg, Action<string, List<string>> n)
        {
            c = cfg; notify = n;
            if (c.EcoAsk) Log.Write("eco: eco_ask (the question window) is not in this build - the Eco window and eco_local_auto work");
        }

        void Submit(Action a)
        {
            lock (gate) { queue.Enqueue(a); if (working) return; working = true; }
            ThreadPool.QueueUserWorkItem(delegate
            {
                while (true)
                {
                    Action next;
                    lock (gate) { if (queue.Count == 0) { working = false; return; } next = queue.Dequeue(); }
                    try { next(); } catch (Exception e) { Log.Write("eco: operation failed: " + e.Message); }
                }
            });
        }

        bool Auto { get { return c.EcoLocalAuto && c.Argv("eco_local_on") != null; } }

        public string NameOf(string key)
        {
            if (key == "local") return c.EcoLocalName.Length > 0 ? c.EcoLocalName : Environment.MachineName;
            foreach (KeyValuePair<string, string> e in c.EcoRemote) if (e.Key == key) return e.Value;
            return key;
        }

        public List<KeyValuePair<string, string>> ManualTargets()
        {
            List<KeyValuePair<string, string>> l = new List<KeyValuePair<string, string>>();
            l.Add(new KeyValuePair<string, string>("local", NameOf("local")));
            l.AddRange(c.EcoRemote);
            return l;
        }

        // state.py compute_state: one kind per fresh pass
        public static string Kind(Dictionary<string, object> es, Dictionary<string, object> bat, bool online)
        {
            if (!online || (es == null && bat == null)) return "offline";
            double ongrid = Rol.Num(Rol.Get(es, "ongrid_power")) ?? 0, offgrid = Rol.Num(Rol.Get(es, "offgrid_power")) ?? 0;
            double? soc = Rol.Num(Rol.Get(es, "bat_soc")) ?? Rol.Num(Rol.Get(bat, "soc"));
            if (ongrid < -10) return "charging";
            if (ongrid > 10) return "discharging";
            if (offgrid > 5 && Rol.Get(es, "_soc_falling") is bool && (bool)Rol.Get(es, "_soc_falling")) return "battery";
            if (soc.HasValue && Math.Round(soc.Value) >= 100) return "full";
            return "idle";
        }

        public void Feed(string kind)
        {
            if (kind == "offline") return;
            if (FeedManual(kind)) return;
            FeedAuto(kind);
            if (kind == "discharging" || kind == "battery") { calm = 0; episode = true; return; }
            calm++;
            if (calm >= 2)
            {
                episode = false;
                if (c.Bool("eco_asked", false)) { c.Set("eco_asked", false); c.Save(); }
                if (c.EcoSaved.Count > 0 && !restoreQueued && DateTime.UtcNow >= retryAt) { restoreQueued = true; Submit(delegate { RestoreAll(null); }); }
            }
        }

        bool FeedManual(string kind)
        {
            if (!c.EcoManual) return false;
            if (c.EcoSaved.Count == 0) { c.Set("eco_manual", false); c.Save(); return false; }
            if ((kind == "charging" || kind == "discharging") && !restoreQueued && DateTime.UtcNow >= retryAt)
            {
                Log.Write("eco: the station shows the grid again, eco switched by hand goes back to normal");
                restoreQueued = true;
                Submit(delegate { RestoreAll(null); });
            }
            return true;
        }

        void FeedAuto(string kind)
        {
            if (!Auto) return;
            if (kind == "battery")
            {
                autoCalm = 0;
                if (!c.EcoSaved.ContainsKey("local") && !autoQueued)
                {
                    autoQueued = true;
                    Log.Write("eco: power cut, this computer goes to eco by itself (eco_local_auto)");
                    Submit(delegate { try { Apply(new List<string> { "local" }); } finally { autoQueued = false; } });
                }
                return;
            }
            autoCalm++;
            int need = kind == "charging" || kind == "discharging" ? 1 : 2;
            string v;
            if (autoCalm >= need && c.EcoSaved.TryGetValue("local", out v) && v == BratCfg.LocalCmd && !restoreQueued && DateTime.UtcNow >= retryAt)
            {
                Log.Write("eco: power is back, this computer goes back to normal (eco_local_auto)");
                restoreQueued = true;
                Submit(delegate { RestoreAll(new[] { "local" }); });
            }
        }

        List<string> Known(IEnumerable<string> keys)
        {
            List<string> l = new List<string>();
            foreach (string k in keys)
            {
                if (l.Count >= 16 || l.Contains(k)) continue;
                if (k == "local") { l.Add(k); continue; }
                foreach (KeyValuePair<string, string> e in c.EcoRemote) if (e.Key == k) { l.Add(k); break; }
            }
            return l;
        }

        // "Eco" pressed (here or on a PC): switch now, whatever the station shows; given back when the station shows the grid, or by "Normal"
        public void ApplyManual(IEnumerable<string> keys)
        {
            List<string> k = Known(keys);
            if (k.Count == 0) return;
            Log.Write("eco: switched by hand: " + string.Join(", ", k.ToArray()));
            Submit(delegate
            {
                Apply(k);
                if (c.EcoSaved.Count > 0 && !c.EcoManual) { c.Set("eco_manual", true); c.Save(); }
            });
        }

        public void NormalManual(IEnumerable<string> keys)
        {
            List<string> k = Known(keys);
            if (k.Count == 0) return;
            Log.Write("eco: back to normal by hand: " + string.Join(", ", k.ToArray()));
            Submit(delegate
            {
                Dictionary<string, string> saved = c.EcoSaved;
                if (k.Contains("local") && !saved.ContainsKey("local") && c.Argv("eco_local_on") != null) { saved["local"] = BratCfg.LocalCmd; c.SetSaved(saved); c.Save(); }
                RestoreSaved(k.ToArray(), "eco_normal");
            });
        }

        // ---- powercfg here or over ssh (key login, no prompts)
        int Powercfg(string key, out string output, params string[] args)
        {
            if (key == "local") return Deti.Run("powercfg", args, null, 15000, out output);
            List<string> a = new List<string> { "-o", "BatchMode=yes", "-o", "ConnectTimeout=8", key, "powercfg" };
            a.AddRange(args);
            return Deti.Run(Rol.OpenSsh("ssh.exe"), a.ToArray(), null, 40000, out output);
        }

        string Active(string key)
        {
            string o; int code = Powercfg(key, out o, "/getactivescheme");
            Match m = code == 0 ? AnyGuid.Match(o) : Match.Empty;
            return m.Success ? m.Value.ToLowerInvariant() : null;
        }

        bool HasSaver(string key)
        {
            string o; int code = Powercfg(key, out o, "/list");
            return code == 0 && o.ToLowerInvariant().Contains(Saver);
        }

        bool Activate(string key, string guid)
        {
            if (!BratCfg.Guid.IsMatch(guid ?? "")) { Log.Write("eco: refused a scheme id that is not a GUID"); return false; }
            string o; int code = Powercfg(key, out o, "/setactive", guid);
            return code == 0 && Active(key) == guid.ToLowerInvariant();
        }

        bool Program(string[] argv)
        {
            if (argv == null || !File.Exists(argv[0])) { Log.Write("eco: program not found: " + (argv == null ? "(empty)" : argv[0])); return false; }
            string[] rest = new string[argv.Length - 1];
            Array.Copy(argv, 1, rest, 0, rest.Length);
            string o; int code = Deti.Run(argv[0], rest, Path.GetDirectoryName(argv[0]), 120000, out o);
            if (code != 0) Log.Write("eco: program " + Path.GetFileName(argv[0]) + " exited with code " + code);
            return code == 0;
        }

        void Forget(string key) { Dictionary<string, string> s = c.EcoSaved; if (s.Remove(key)) { c.SetSaved(s); c.Save(); } }

        void Apply(List<string> keys)
        {
            List<string> on = new List<string>(), missing = new List<string>(), failed = new List<string>();
            foreach (string key in keys)
            {
                if (key == "local" && c.Argv("eco_local_on") != null)
                {
                    Dictionary<string, string> s = c.EcoSaved; s["local"] = BratCfg.LocalCmd; c.SetSaved(s); c.Save();
                    if (Program(c.Argv("eco_local_on"))) { Log.Write("eco: local eco program done"); on.Add(key); }
                    else { Log.Write("eco: the local eco program did not work"); Forget(key); failed.Add(key); }
                    continue;
                }
                string was = Active(key);
                if (was == null) { Log.Write("eco: cannot read the active power scheme of " + key); failed.Add(key); continue; }
                if (!HasSaver(key)) { Log.Write("eco: no power saver scheme on " + key); missing.Add(key); continue; }
                if (was == Saver) { Log.Write("eco: power saver is already on at " + key + ", nothing to switch or restore"); continue; }
                Dictionary<string, string> sv = c.EcoSaved; sv[key] = was; c.SetSaved(sv); c.Save();
                if (Activate(key, Saver)) { Log.Write("eco: " + key + " switched to power saver, scheme " + was + " saved"); on.Add(key); }
                else { Log.Write("eco: could not activate the power saver at " + key); Forget(key); failed.Add(key); }
            }
            if (missing.Count > 0) notify("eco_missing", missing);
            if (failed.Count > 0) notify("eco_failed", failed);
            if (on.Count > 0) notify("eco_on", on);
        }

        void RestoreAll(string[] only)
        {
            try { RestoreSaved(only, "eco_off"); } finally { restoreQueued = false; }
        }

        void RestoreSaved(string[] only, string kind)
        {
            List<string> restored = new List<string>();
            bool failed = false;
            foreach (KeyValuePair<string, string> kv in c.EcoSaved)
            {
                string key = kv.Key, guid = kv.Value;
                if (only != null && Array.IndexOf(only, key) < 0) continue;
                if (guid == BratCfg.LocalCmd)
                {
                    string[] off = c.Argv("eco_local_off");
                    if (off != null && !File.Exists(off[0])) Log.Write("eco: the local normal-mode program is gone, nothing to give back");
                    else if (off != null && !Program(off)) { failed = true; Log.Write("eco: the local normal-mode program failed, will try again later"); continue; }
                    else if (off != null) { Log.Write("eco: local normal-mode program done"); restored.Add(key); }
                    Forget(key);
                    continue;
                }
                if (key != "local" && !BratCfg.SshAlias.IsMatch(key)) { Forget(key); continue; }
                string now = Active(key);
                if (now == null) { failed = true; Log.Write("eco: " + key + " did not answer, will try to give the scheme back later"); continue; }
                if (now == Saver)
                {
                    if (Activate(key, guid)) { Log.Write("eco: " + key + ": scheme " + guid + " restored"); restored.Add(key); }
                    else { failed = true; Log.Write("eco: " + key + ": could not restore " + guid); continue; }
                }
                else Log.Write("eco: " + key + ": the scheme was changed by the person meanwhile, not touching it");
                Forget(key);
            }
            retryAt = failed ? DateTime.UtcNow.AddSeconds(60) : DateTime.MinValue;
            if (c.EcoManual && c.EcoSaved.Count == 0) { c.Set("eco_manual", false); c.Save(); }
            if (restored.Count > 0) notify(kind, restored);
        }
    }

    // ---------- the "Eco" window: tick the computers, Eco / Normal (like the old ui_eco) ----------
    class EcoForm : Form
    {
        public List<string> Keys = new List<string>();
        public bool On;
        readonly List<CheckBox> boxes = new List<CheckBox>();

        public EcoForm(List<KeyValuePair<string, string>> targets)
        {
            Text = Rol.R("eco_title");
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; StartPosition = FormStartPosition.CenterScreen;
            ShowInTaskbar = true; TopMost = true; AutoScaleMode = AutoScaleMode.Dpi; Font = SystemFonts.MessageBoxFont;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            FlowLayoutPanel p = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(14), WrapContents = false };
            p.Controls.Add(new Label { Text = Rol.R("eco_text"), AutoSize = true, MaximumSize = new Size(340, 0), Margin = new Padding(0, 0, 0, 10) });
            foreach (KeyValuePair<string, string> t in targets)
            {
                CheckBox cb = new CheckBox { Text = t.Value, Tag = t.Key, AutoSize = true };
                boxes.Add(cb); p.Controls.Add(cb);
            }
            FlowLayoutPanel b = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, AutoSize = true, Margin = new Padding(0, 12, 0, 0) };
            Button eco = new Button { Text = Rol.R("eco_on"), AutoSize = true }, norm = new Button { Text = Rol.R("eco_off"), AutoSize = true }, cancel = new Button { Text = Rol.R("cancel"), AutoSize = true, DialogResult = DialogResult.Cancel };
            eco.Click += delegate { Done(true); };
            norm.Click += delegate { Done(false); };
            b.Controls.Add(eco); b.Controls.Add(norm); b.Controls.Add(cancel);
            p.Controls.Add(b);
            Controls.Add(p);
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            CancelButton = cancel;
        }

        void Done(bool on)
        {
            Keys.Clear();
            foreach (CheckBox cb in boxes) if (cb.Checked) Keys.Add((string)cb.Tag);
            if (Keys.Count == 0) return;
            On = on; DialogResult = DialogResult.OK; Close();
        }
    }

    // ---------- the app side ----------
    partial class TrayApp
    {
        Sharer sharer;
        LinkServer link;
        Tunnels tunnels;
        Eco eco;
        System.Windows.Forms.Timer fileTimer;
        // the PC: the file as last read
        Dictionary<string, object> pcState;
        DateTime pcMtime = DateTime.MinValue; long pcSize = -1;
        double pcWritten = -1;
        bool pcFresh;
        DateTime pcManualUntil = DateTime.MinValue;
        // the laptop: a PC's "Refresh" waits for the pass it asked for
        readonly object linkGate = new object();
        ManualResetEvent linkDone;
        bool linkOk;
        DateTime lastFindAgain = DateTime.MinValue;
        bool ecoOpen;

        // before the station list is built: the station of config.json becomes (or stays) a station of the list
        void RoleInit()
        {
            Rol.Load();
            if (!Rol.On) return;
            BratCfg b = Rol.C;
            if (!cfg.Existed)
            {
                cfg.Autostart = b.Autostart; cfg.AutostartAsked = true;
                cfg.Low = b.LowPercent;
            }
            cfg.AutostartAsked = true;
            string ip = b.Ip;
            if (Rol.Pc)
            {
                Dictionary<string, object> s = Rol.ReadState(Rol.StatePath);
                if (s != null && Rol.Get(s, "ip") is string && ((string)Rol.Get(s, "ip")).Length > 0) ip = (string)Rol.Get(s, "ip");
            }
            if (ip.Length == 0) { Log.Write("role: config.json has no station ip yet"); return; }
            StationCfg st = null;
            foreach (StationCfg x in cfg.Stations)
                if ((b.BleMac.Length > 0 && string.Equals(x.Mac, b.BleMac, StringComparison.OrdinalIgnoreCase)) || x.Ip == ip) { st = x; break; }
            if (st == null)
            {
                st = new StationCfg();
                st.Id = cfg.NextId(); st.Ip = ip; st.Port = b.Port; st.Mac = b.BleMac; st.Name = Rol.NameOf(b.Model);
                if (b.Model == "venus_a") st.Batteries = 1 + b.ExtraBatteries;
                cfg.Stations.Add(st);
                cfg.Selected = st.Id;
                Log.Write("role: station " + st.Id + " from config.json: " + ip + ":" + b.Port + " " + st.Name);
            }
            else if (st.Ip != ip || st.Port != b.Port) { st.Ip = ip; st.Port = b.Port; }
            if (st.Name.Length == 0) st.Name = Rol.NameOf(b.Model);
            if (st.Mac.Length == 0) st.Mac = b.BleMac;
            if (Rol.Laptop && st.Poll < Rol.MinPoll) st.Poll = Rol.MinPoll;
            roleStation = st;
            cfg.Save();
        }

        StationCfg roleStation;
        StationRun RoleRun() { if (roleStation == null) return null; foreach (StationRun r in runs) if (r.Cfg == roleStation) return r; return null; }

        // after the window server and the timers: the laptop's server / tunnels / resume, the PC's file reader
        void RoleStart()
        {
            if (!Rol.On) return;
            Autostart.Set(cfg.Autostart);
            Vsplyvashka.EcoAction = OpenEco;
            if (Rol.Laptop)
            {
                sharer = new Sharer(Rol.C);
                eco = new Eco(Rol.C, EcoNotify);
                StationRun s = RoleRun();
                Dictionary<string, object> st = Rol.ReadState(sharer.Path);
                if (s != null && st != null && sharer.Resume(st, s.Cfg.Ip))
                {
                    double age = (DateTime.Now - sharer.Written).TotalSeconds;
                    s.pollAt = sharer.Written;
                    Reading r = Rol.ReadingOf(st);
                    if (r != null && sharer.Online) { s.last = r; s.lastSoc = r.Soc; }
                    if (s.mode == null) s.mode = Rol.ModeOf(st);
                    Log.Write("role: resumed from state.json: the last pass was " + (int)age + " s ago, the next one in " + (int)(Rol.MinPoll - age) + " s");
                }
                BratCfg b = Rol.C;
                if (b.LinkPort > 0 && b.LinkRemotePort > 0 && b.ShareTo.Count > 0)
                {
                    link = new LinkServer(LinkHandle);
                    if (link.Start(b.LinkPort)) { tunnels = new Tunnels(b.ShareTo, b.LinkPort, b.LinkRemotePort); tunnels.Start(); }
                }
            }
            else
            {
                fileTimer = new System.Windows.Forms.Timer();
                fileTimer.Interval = 5000;
                fileTimer.Tick += delegate { PcCheck(); };
                fileTimer.Start();
                PcCheck();
            }
            UpdateIcon();
        }

        void RoleStop()
        {
            if (fileTimer != null) fileTimer.Stop();
            if (link != null) link.Stop();
            if (tunnels != null) tunnels.Stop();
        }

        // Poll(): the laptop never asks sooner than its interval (a "Refresh": 2 min after ANY pass); the PC never asks at all
        bool RoleMayPoll(StationRun s)
        {
            if (!Rol.On) return true;
            if (Rol.Pc) return false;
            double ago = (DateTime.Now - s.pollAt).TotalSeconds;
            return s.manualPoll ? ago >= Rol.ManualGap : ago >= Rol.MinPoll - 1;
        }

        // the laptop: lighter passes (Vanya's rule) - the work mode once and then hourly, PV every 3rd pass
        bool RoleWantMode(StationRun s, bool want) { return Rol.Laptop ? s.mode == null || s.pollNo % 6 == 0 : want; }
        bool RoleWantPv(StationRun s, bool want) { return Rol.Laptop ? want && s.pollNo % 3 == 0 : want; }

        // FindAgain: never from a PC; from the laptop not more often than once an hour (poller.py REDISCOVER_SECONDS)
        bool RoleMayFind()
        {
            if (!Rol.On) return true;
            if (Rol.Pc) return false;
            if ((DateTime.Now - lastFindAgain).TotalSeconds < 3600) return false;
            lastFindAgain = DateTime.Now;
            return true;
        }

        // after every pass of the laptop: state.json + scp, eco, the PC's "Refresh" waiting for this pass
        void RoleAfterPass(StationRun s, Reading r)
        {
            if (!Rol.Laptop || s != RoleRun() || sharer == null) return;
            if (s.Cfg.Ip != Rol.C.Ip && s.Cfg.Ip.Length > 0) { Rol.C.Set("ip", s.Cfg.Ip); Rol.C.Save(); }   // the station moved (found again by MAC)
            sharer.After(s, r);
            eco.Feed(Eco.Kind(sharer.Es, sharer.Bat, sharer.Online));
            ManualResetEvent d = linkDone;
            if (d != null) { linkOk = r.Ok; d.Set(); }
        }

        int ManualLeft(StationRun s)
        {
            if (Rol.Pc) return PcManualLeft();
            double left = Rol.ManualGap - (DateTime.Now - s.pollAt).TotalSeconds;
            return left <= 0 ? 0 : (int)Math.Ceiling(left);
        }

        // ---- the laptop: the PCs' buttons (link.py handlers); runs on a pool thread
        Dictionary<string, object> LinkHandle(Dictionary<string, object> req)
        {
            string cmd = Rol.Get(req, "cmd") as string;
            Dictionary<string, object> ans = new Dictionary<string, object>();
            if (cmd == "refresh")
            {
                lock (linkGate)
                {
                    bool asked = false, answered = false;
                    ManualResetEvent done = new ManualResetEvent(false);
                    ui.Invoke((MethodInvoker)delegate
                    {
                        StationRun s = RoleRun();
                        if (s == null || s.polling || ManualLeft(s) > 0) return;
                        linkDone = done; linkOk = false;
                        asked = RefreshNow(s);
                        if (!asked) linkDone = null;
                    });
                    if (asked) answered = done.WaitOne(12000) && linkOk;
                    linkDone = null;
                    int left = 0;
                    ui.Invoke((MethodInvoker)delegate { StationRun s = RoleRun(); left = s == null ? 0 : ManualLeft(s); });
                    Log.Write("link: a PC pressed Refresh - station asked: " + asked + ", answered: " + answered);
                    ans["ok"] = true; ans["asked"] = asked; ans["answered"] = answered; ans["left"] = left; ans["state"] = sharer.State();
                    return ans;
                }
            }
            if (cmd == "eco_targets")
            {
                List<object> t = new List<object>();
                foreach (KeyValuePair<string, string> kv in eco.ManualTargets()) { Dictionary<string, object> x = new Dictionary<string, object>(); x["key"] = kv.Key; x["name"] = kv.Value; t.Add(x); }
                ans["ok"] = true; ans["targets"] = t;
                return ans;
            }
            if (cmd == "eco" || cmd == "normal")
            {
                List<string> keys = new List<string>();
                object[] a = Rol.Get(req, "keys") as object[];
                if (a != null) foreach (object o in a) if (o is string && keys.Count < 16) keys.Add((string)o);
                Log.Write("link: a PC pressed " + (cmd == "eco" ? "Eco" : "Normal"));
                if (cmd == "eco") eco.ApplyManual(keys); else eco.NormalManual(keys);
                ans["ok"] = true;
                return ans;
            }
            return Link.Err("unknown command");
        }

        void EcoNotify(string kind, List<string> keys)
        {
            List<string> names = new List<string>();
            foreach (string k in keys) names.Add(eco.NameOf(k));
            string key = kind == "eco_on" ? "eco_done_on" : kind == "eco_failed" ? "eco_done_fail" : kind == "eco_missing" ? "eco_done_missing" : "eco_done_off";
            string text = Rol.R(key).Replace("{0}", string.Join(", ", names.ToArray()));
            Post(delegate { Balloon(null, Rol.R("eco_title"), text, kind == "eco_failed" || kind == "eco_missing" ? ToolTipIcon.Warning : ToolTipIcon.Info); });
        }

        // ---- the "Eco" menu item: the laptop switches itself; a PC asks the laptop for the list and sends the choice
        void OpenEco()
        {
            if (ecoOpen || !Rol.On) return;
            if (Rol.Laptop) { ShowEco(eco.ManualTargets(), delegate(bool on, List<string> keys) { if (on) eco.ApplyManual(keys); else eco.NormalManual(keys); }); return; }
            ecoOpen = true;
            int port = Rol.C.LinkPort;
            ThreadPool.QueueUserWorkItem(delegate
            {
                Dictionary<string, object> req = new Dictionary<string, object>(); req["cmd"] = "eco_targets";
                Dictionary<string, object> ans = port > 0 ? Link.Ask(port, req) : null;
                Post(delegate
                {
                    ecoOpen = false;
                    object[] ts = Rol.Get(ans, "targets") as object[];
                    if (ts == null) { Balloon(null, Rol.R("eco_title"), Rol.R("link_off"), ToolTipIcon.Warning); return; }
                    List<KeyValuePair<string, string>> l = new List<KeyValuePair<string, string>>();
                    foreach (object o in ts) { Dictionary<string, object> x = o as Dictionary<string, object>; if (x != null && Rol.Get(x, "key") is string) l.Add(new KeyValuePair<string, string>((string)Rol.Get(x, "key"), Rol.Get(x, "name") as string ?? (string)Rol.Get(x, "key"))); }
                    ShowEco(l, delegate(bool on, List<string> keys)
                    {
                        ThreadPool.QueueUserWorkItem(delegate
                        {
                            Dictionary<string, object> q = new Dictionary<string, object>(); q["cmd"] = on ? "eco" : "normal"; q["keys"] = keys;
                            Dictionary<string, object> a = Link.Ask(port, q);
                            Post(delegate { Balloon(null, Rol.R("eco_title"), a != null && a["ok"] is bool && (bool)a["ok"] ? Rol.R("eco_sent") : Rol.R("link_off"), ToolTipIcon.Info); });
                        });
                    });
                });
            });
        }

        void ShowEco(List<KeyValuePair<string, string>> targets, Action<bool, List<string>> done)
        {
            if (ecoOpen) return;
            ecoOpen = true;
            try
            {
                using (EcoForm f = new EcoForm(targets))
                    if (f.ShowDialog() == DialogResult.OK) done(f.On, f.Keys);
            }
            finally { ecoOpen = false; }
        }

        // ---- the PC: the file the laptop copies (share.py FilePoller), looked at every 5 s
        void PcCheck()
        {
            StationRun s = RoleRun();
            string path = Rol.StatePath;
            bool isNew = false;
            try
            {
                FileInfo fi = new FileInfo(path);
                if (fi.Exists && (fi.LastWriteTimeUtc != pcMtime || fi.Length != pcSize))
                {
                    Dictionary<string, object> st = Rol.ReadState(path);
                    if (st != null)
                    {
                        double w = Rol.Num(Rol.Get(st, "written")) ?? 0;
                        isNew = pcState == null || w != pcWritten;
                        pcState = st; pcWritten = w; pcMtime = fi.LastWriteTimeUtc; pcSize = fi.Length;
                    }
                }
            }
            catch { }
            if (pcState == null || s == null) return;
            bool fresh = (DateTime.UtcNow - pcMtime).TotalSeconds <= Rol.StaleSeconds;
            if (pcFresh && !fresh) Log.Write("file mode: the data is older than " + Rol.StaleSeconds / 60 + " min - shown as \"?\"");
            pcFresh = fresh;
            bool online = fresh && Rol.Get(pcState, "online") is bool && (bool)Rol.Get(pcState, "online");
            if (isNew)
            {
                double? ps = Rol.Num(Rol.Get(pcState, "poll_seconds"));
                if (ps.HasValue && ps.Value >= 60 && ps.Value <= 86400) s.Cfg.Poll = (int)ps.Value;
                Reading r = Rol.ReadingOf(pcState);
                string m = Rol.ModeOf(pcState);
                if (m != null) s.mode = m;   // a file without ES.GetMode (an older laptop): the last known one stays, none -> no row in the window
                s.pollAt = DateTime.Now;
                if (r != null && online) OnReading(s, r);
            }
            int f = online ? 0 : 3;
            if (s.fails != f) { s.fails = f; UpdateIcon(s); }
        }

        int PcManualLeft()
        {
            double left = 0;
            if (pcWritten > 0) left = Rol.ManualGap - (Rol.Unix(DateTime.Now) - pcWritten);
            left = Math.Max(left, (pcManualUntil - DateTime.Now).TotalSeconds);
            return left <= 0 ? 0 : (int)Math.Min(Rol.ManualGap, Math.Ceiling(left));
        }

        // "Refresh" on a PC: the laptop makes one pass (its own gap decides), the answer goes into this PC's state.json
        bool PcRefresh(StationRun s)
        {
            int left = PcManualLeft();
            if (left > 0)
            {
                DateTime at = pcWritten > 0 ? Rol.FromUnix(pcWritten) : DateTime.Now;
                Ref(s, Lang.T("w_a_ref_recent").Replace("{0}", at.ToString("HH:mm", CultureInfo.InvariantCulture)).Replace("{1}", left.ToString(CultureInfo.InvariantCulture)), false);
                return false;
            }
            int port = Rol.C.LinkPort;
            if (port <= 0) { Ref(s, Rol.R("link_off"), true); return false; }
            pcManualUntil = DateTime.Now.AddSeconds(Rol.ManualGap);
            Ref(s, Lang.T("w_a_ref_busy"), false);
            Log.Write("refresh button: asking the laptop (the station is asked only there)");
            ThreadPool.QueueUserWorkItem(delegate
            {
                Dictionary<string, object> req = new Dictionary<string, object>(); req["cmd"] = "refresh";
                Dictionary<string, object> ans = Link.Ask(port, req);
                bool took = false;
                if (ans != null)
                {
                    Dictionary<string, object> st = Rol.Get(ans, "state") as Dictionary<string, object>;
                    if (st != null && Rol.Num(Rol.Get(st, "format")) == 1 && Rol.Get(st, "entries") is Dictionary<string, object>)
                    {
                        try { Rol.WriteState(Rol.StatePath, st); took = true; } catch (Exception e) { Log.Write("link: cannot write " + Rol.StatePath + ": " + e.Message); }
                    }
                }
                Post(delegate
                {
                    if (ans == null)
                    {
                        pcManualUntil = DateTime.MinValue;
                        Log.Write("refresh button: the laptop does not answer");
                        Ref(s, Rol.R("link_off"), true);
                        return;
                    }
                    double l = Rol.Num(Rol.Get(ans, "left")) ?? 0;
                    pcManualUntil = DateTime.Now.AddSeconds(Math.Max(0, Math.Min(3600, l)));
                    bool asked = Rol.Get(ans, "asked") is bool && (bool)ans["asked"], answered = Rol.Get(ans, "answered") is bool && (bool)ans["answered"];
                    Log.Write("refresh button: laptop asked the station: " + asked + ", station answered: " + answered + ", data taken: " + took + ", next in " + (int)l + " s");
                    if (took) PcCheck();
                    if (!asked)
                    {
                        DateTime at = pcWritten > 0 ? Rol.FromUnix(pcWritten) : DateTime.Now;
                        Ref(s, Lang.T("w_a_ref_recent").Replace("{0}", at.ToString("HH:mm", CultureInfo.InvariantCulture)).Replace("{1}", ((int)Math.Max(1, l)).ToString(CultureInfo.InvariantCulture)), false);
                    }
                    else if (answered) Ref(s, Lang.T("w_a_ref_ok").Replace("{0}", DateTime.Now.ToString("HH:mm", CultureInfo.InvariantCulture)), false);
                    else Ref(s, Lang.T("w_a_ref_fail"), true);
                });
            });
            return true;
        }
    }
}
