// Marstek Tray (unofficial) — battery charge of a Marstek station next to the clock.
// Reads the station over its Local API (UDP 30000, Get methods only). Never writes anything to the station.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Marstek Tray (unofficial)")]
[assembly: AssemblyDescription("Unofficial tray battery indicator for Marstek stations (read-only Local API)")]
[assembly: AssemblyProduct("Marstek Tray (unofficial)")]
[assembly: AssemblyCopyright("MIT License")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace MarstekTray
{
    static class Program
    {
        public const string Version = "1.0.0";
#if DEMO
        // demo build for showing the windows: the search never finds a station, settings in %TEMP%, no autostart
        const string Id = "Local\\MarstekTrayUnofficialDemo";
#else
        const string Id = "Local\\MarstekTrayUnofficial";
#endif
        const string MutexName = Id;
        public const string ShowEvent = Id + ".Show";
        public const string QuitEvent = Id + ".Quit";

        [STAThread]
        static int Main(string[] args)
        {
            string a0 = args.Length > 0 ? args[0].ToLowerInvariant() : "";
            if (a0 == "--quit") return Signal(QuitEvent) ? 0 : 1;
            if (a0 == "--selftest") return SelfTest(args.Length > 1 ? args[1] : null);

            bool created;
            using (Mutex m = new Mutex(true, MutexName, out created))
            {
                if (!created)
                {
                    Signal(ShowEvent);
                    return 0;
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e) { Log.Write("ui error: " + e.Exception); };
                AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e) { Log.Write("fatal: " + e.ExceptionObject); };
                Log.Write("start " + Version + " args=" + string.Join(" ", args) + " exe=" + Application.ExecutablePath);
                Application.Run(new TrayApp(a0 == "--autostart"));
                Log.Write("exit");
            }
            return 0;
        }

        static bool Signal(string name)
        {
            EventWaitHandle h;
            if (!EventWaitHandle.TryOpenExisting(name, out h)) return false;
            using (h) h.Set();
            return true;
        }

        // --selftest [folder]: languages, icons, network search; writes selftest.txt (+ icon PNGs) and exits.
        static int SelfTest(string dir)
        {
            if (string.IsNullOrEmpty(dir)) dir = Log.Dir;
            Directory.CreateDirectory(dir);
            StringBuilder sb = new StringBuilder();
            int bad = 0;
            sb.AppendLine("Marstek Tray (unofficial) " + Version + " selftest " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            List<string> miss = Lang.Missing();
            sb.AppendLine("languages: " + Lang.Codes.Length + ", missing keys: " + (miss.Count == 0 ? "none" : string.Join(", ", miss.ToArray())));
            if (miss.Count > 0) bad++;
            foreach (string c in Lang.Codes)
            {
                Lang.Set(c);
                try { string.Format(Lang.T("nf_text"), "x"); Lang.F("found_text", "a", "b"); Lang.F("noanswer", "1.2.3.4"); Lang.F("notify_low", Lang.Pct(20)); Lang.F("bat_text", Lang.Pct(55)); }
                catch (Exception e) { sb.AppendLine("format error " + c + ": " + e.Message); bad++; }
            }
            foreach (int size in new int[] { 16, 20, 24, 32, 64 })
                foreach (int? soc in new int?[] { null, 5, 20, 45, 87, 100 })
                {
                    try
                    {
                        using (Bitmap b = Icons.Draw(soc, 20, size))
                        {
                            b.Save(Path.Combine(dir, "icon-" + size + "-" + (soc.HasValue ? soc.Value.ToString() : "none") + ".png"), System.Drawing.Imaging.ImageFormat.Png);
                            using (Icon ic = Icons.ToIcon(b)) { }
                        }
                    }
                    catch (Exception e) { sb.AppendLine("icon error " + size + "/" + soc + ": " + e.Message); bad++; }
                }
            List<System.Net.IPAddress> sweep = new List<System.Net.IPAddress>();
            List<System.Net.IPAddress> bc = Station.BroadcastTargets(sweep);
            sb.AppendLine("broadcast targets: " + string.Join(", ", bc.ConvertAll(x => x.ToString()).ToArray()) + "; sweep addresses: " + sweep.Count);
            List<Device> f = Station.FindAll();
            sb.AppendLine("stations found: " + f.Count);
            foreach (Device d in f)
            {
                Reading r = Station.Read(d.Ip, d.Port);
                sb.AppendLine("  " + d + " mac=" + d.Mac + " -> " + (r.Ok ? "soc " + r.Soc + "%, grid " + r.Grid + " W, backup " + r.Backup + " W, solar " + r.Solar + " W" : "no reading"));
            }
            sb.AppendLine(bad == 0 ? "RESULT OK" : "RESULT ERRORS " + bad);
            File.WriteAllText(Path.Combine(dir, "selftest.txt"), sb.ToString(), new UTF8Encoding(false));
            return bad == 0 ? 0 : 2;
        }
    }

    class TrayApp : ApplicationContext
    {
        readonly Config cfg;
        readonly NotifyIcon tray;
        readonly ContextMenuStrip menu;
        readonly Control ui;
        readonly System.Windows.Forms.Timer timer;
        readonly bool silent;
        EventWaitHandle showEv, quitEv;
        List<Device> choices = new List<Device>();
        int searches;
        DateTime searchEnd = DateTime.MinValue;
        System.Windows.Forms.Timer fast;

        bool polling, searching, exiting;
        int fails;
        Reading last;
        DateTime lastSearch = DateTime.MinValue;
        string lastTip = "";
        DateTime pollAt = DateTime.MinValue;
        string mode;
        int pollNo;
        // trend / notifications
        int? lastSoc, peak;
        int dir, fallingPolls;
        DateTime dirAt;
        bool batSent, lowSent;

        public TrayApp(bool fromAutostart)
        {
            silent = fromAutostart;
            cfg = Config.Load();
            Lang.Set(cfg.Lang);
            ui = new Control();
            ui.CreateControl();
            IntPtr force = ui.Handle;

            menu = new ContextMenuStrip();
            menu.Opening += delegate { BuildMenu(); };
            BuildMenu();
            tray = new NotifyIcon();
            tray.Icon = Icons.Make(null, cfg.Low);
            tray.Text = "Marstek: " + Lang.T("searching");
            tray.ContextMenuStrip = menu;
            tray.MouseClick += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) LeftClick(); };
            tray.Visible = true;

            if (!cfg.Existed) cfg.Save();
            if (cfg.Autostart) Autostart.Set(true);

            showEv = new EventWaitHandle(false, EventResetMode.AutoReset, Program.ShowEvent);
            quitEv = new EventWaitHandle(false, EventResetMode.AutoReset, Program.QuitEvent);
            ThreadPool.RegisterWaitForSingleObject(showEv, delegate { Post(delegate { if (!cfg.HasStation) Search(true); else OpenMain(); }); }, null, -1, false);
            ThreadPool.RegisterWaitForSingleObject(quitEv, delegate { Post(Exit); }, null, -1, false);

            timer = new System.Windows.Forms.Timer();
            timer.Interval = 10 * 1000;
            timer.Tick += delegate { Tick(); };
            timer.Start();
            // while the window is open and there is no station yet: search again and again (the window closes when found)
            fast = new System.Windows.Forms.Timer();
            fast.Interval = 2000;
            fast.Tick += delegate { if (!cfg.HasStation && Ui.IsOpen && !searching && choices.Count < 2 && (DateTime.Now - searchEnd).TotalSeconds >= 4) Search(false); };
            fast.Start();

            Ui.Start(this);
            Shortcut.Ensure();
            if (cfg.HasStation) { Poll(); if (!silent) OpenMain(); }
            else Search(!silent);
        }

        void Post(MethodInvoker m)
        {
            try { if (!exiting) ui.BeginInvoke(m); } catch { }
        }

        void Tick()
        {
            if (cfg.HasStation) { if ((DateTime.Now - pollAt).TotalSeconds >= cfg.Poll - 1) Poll(); }
            else if (!Ui.IsOpen && (DateTime.Now - lastSearch).TotalMinutes >= 3) Search(false);
        }

        // ---------- station ----------

        void Poll()
        {
            if (polling || !cfg.HasStation) return;
            polling = true;
            pollAt = DateTime.Now;
            string ip = cfg.Ip;
            int port = cfg.Port;
            bool wantMode = mode == null || Ui.IsOpen || pollNo % 5 == 0;
            pollNo++;
            ThreadPool.QueueUserWorkItem(delegate
            {
                Reading r = Station.Read(ip, port);
                if (r.Ok && wantMode) { Thread.Sleep(300); r.Mode = Station.Mode(ip, port); }
                Post(delegate { polling = false; if (r.Mode != null) mode = r.Mode; OnReading(r); });
            });
        }

        void OnReading(Reading r)
        {
            if (r.Ok)
            {
                if (fails >= 3) Log.Write("station answers again: " + cfg.Ip);
                fails = 0;
                last = r;
                Track(r.Soc);
            }
            else
            {
                fails++;
                if (fails == 1 || fails % 10 == 0) Log.Write("no answer from " + cfg.Ip + ":" + cfg.Port + " (" + fails + ")");
                if (fails % 3 == 0) FindAgain();
            }
            UpdateIcon();
        }

        // the station's address may have changed (DHCP): look for the same station (by its MAC) again
        void FindAgain()
        {
            if (searching) return;
            searching = true;
            string mac = cfg.Mac;
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<Device> f = Station.FindAll();
                Post(delegate
                {
                    searching = false;
                    Device hit = null;
                    foreach (Device d in f)
                        if ((mac.Length > 0 && string.Equals(d.Mac, mac, StringComparison.OrdinalIgnoreCase)) || (mac.Length == 0 && f.Count == 1)) hit = d;
                    if (hit != null && (hit.Ip != cfg.Ip || hit.Port != cfg.Port))
                    {
                        Log.Write("station moved: " + cfg.Ip + " -> " + hit.Ip);
                        cfg.Ip = hit.Ip;
                        cfg.Port = hit.Port;
                        cfg.Save();
                        Poll();
                    }
                });
            });
        }

        void Search(bool showWindow)
        {
            if (showWindow) Ui.Open("search");
            if (searching) return;
            searching = true;
            lastSearch = DateTime.Now;
            UpdateIcon();
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<Device> f = Station.FindAll();
                Post(delegate
                {
                    searching = false;
                    searchEnd = DateTime.Now;
                    if (cfg.HasStation) return;
                    searches++;
                    if (f.Count == 1) UseDevice(f[0], true);
                    else if (f.Count > 1) { choices = f; Ui.Open("search"); }
                    UpdateIcon();
                });
            });
        }

        public void UseDevice(Device d, bool announce)
        {
            cfg.Ip = d.Ip;
            cfg.Port = d.Port;
            cfg.Mac = d.Mac;
            cfg.Name = d.Name;
            cfg.Save();
            Log.Write("station: " + d + " mac=" + d.Mac);
            last = null;
            fails = 0;
            lastSoc = peak = null;
            dir = 0;
            batSent = lowSent = false;
            choices = new List<Device>();
            if (announce) Balloon(Lang.T("found_title"), Lang.F("found_text", d.Model(), d.Address()), ToolTipIcon.Info);
            if (Ui.IsOpen) Ui.View = "main";
            Poll();
            UpdateIcon();
        }

        // ---------- for the window (Ui.cs) ----------

        public void UiCall(MethodInvoker m)
        {
            try { if (!exiting) ui.Invoke(m); } catch { }
        }

        public Dictionary<string, object> UiState()
        {
            Dictionary<string, object> st = null;
            UiCall(delegate { st = State(); });
            return st ?? new Dictionary<string, object>();
        }

        Dictionary<string, object> State()
        {
            Dictionary<string, object> d = new Dictionary<string, object>();
            d["version"] = Program.Version;
            d["lang"] = Lang.Current;
            d["langSetting"] = cfg.Lang;
            List<object> langs = new List<object>();
            langs.Add(Pair("auto", Lang.T("auto")));
            for (int i = 0; i < Lang.Codes.Length; i++) langs.Add(Pair(Lang.Codes[i], Lang.Names[i]));
            d["langs"] = langs;
            d["t"] = Lang.All();
            d["view"] = Ui.View;
            d["searching"] = searching;
            d["searches"] = searches;
            d["ble"] = false;
            d["poll"] = cfg.Poll;
            d["pollText"] = PollText(cfg.Poll);
            if (cfg.HasStation)
            {
                Dictionary<string, object> s = new Dictionary<string, object>();
                s["model"] = Device.Pretty(cfg.Name);
                s["ip"] = cfg.Port == Station.DefaultPort ? cfg.Ip : cfg.Ip + ":" + cfg.Port;
                s["soc"] = last != null ? (object)last.Soc : null;
                s["pct"] = last != null ? Lang.Pct(last.Soc) : "";
                s["status"] = last != null ? Trend() : "";
                s["online"] = !Offline;
                s["updated"] = last != null ? last.At.ToString("HH:mm", CultureInfo.InvariantCulture) : "";
                s["grid"] = last != null ? (object)last.Grid : null;
                s["backup"] = last != null ? (object)last.Backup : null;
                s["solar"] = last != null ? (object)last.Solar : null;
                s["battery"] = last != null ? (object)last.Battery : null;
                s["cap"] = last != null && last.CapWh.HasValue ? (object)Math.Round(last.CapWh.Value / 1000.0, 2) : null;
                s["left"] = last != null && last.CapWh.HasValue ? (object)Math.Round(last.CapWh.Value * last.Soc / 100000.0, 2) : null;
                s["mode"] = mode;
                s["canRefresh"] = !polling && (DateTime.Now - pollAt).TotalSeconds >= 30;
                d["station"] = s;
            }
            else d["station"] = null;
            List<object> ch = new List<object>();
            foreach (Device c in choices)
            {
                Dictionary<string, object> x = new Dictionary<string, object>();
                x["model"] = c.Model();
                x["ip"] = c.Address();
                x["mac"] = c.Mac;
                ch.Add(x);
            }
            d["choices"] = ch;
            return d;
        }

        static Dictionary<string, object> Pair(string code, string name)
        {
            Dictionary<string, object> p = new Dictionary<string, object>();
            p["code"] = code;
            p["name"] = name;
            return p;
        }

        // "search again" from the window: forget the station and look for one
        public void Research()
        {
            Log.Write("search again from the window (was " + cfg.Ip + ")");
            cfg.Ip = cfg.Mac = cfg.Name = "";
            cfg.Port = Station.DefaultPort;
            cfg.Save();
            last = null;
            fails = 0;
            searches = 0;
            choices = new List<Device>();
            Ui.View = "search";
            UpdateIcon();
            Search(false);
        }

        public void UseChoice(string address)
        {
            foreach (Device d in choices)
                if (d.Address() == address) { UseDevice(d, true); return; }
        }

        // manual IP from the window; runs on the request thread (the probe takes up to 8 s)
        public Dictionary<string, object> ConnectManual(string text)
        {
            Dictionary<string, object> res = new Dictionary<string, object>();
            string s = (text ?? "").Trim();
            int port = Station.DefaultPort;
            int colon = s.LastIndexOf(':');
            bool bad = false;
            if (colon > 0)
            {
                int p;
                if (!int.TryParse(s.Substring(colon + 1), out p) || p < 1 || p > 65535) bad = true;
                else { port = p; s = s.Substring(0, colon); }
            }
            System.Net.IPAddress a;
            if (bad || s.Split('.').Length != 4 || !System.Net.IPAddress.TryParse(s, out a) || a.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
            {
                res["ok"] = false;
                res["text"] = Lang.T("badip");
                return res;
            }
            string addr = a.ToString();
            string shown = port == Station.DefaultPort ? addr : addr + ":" + port;
            Device dev = Station.Probe(addr, port);
            if (dev == null)
            {
                Log.Write("manual " + shown + ": no answer");
                res["ok"] = false;
                res["text"] = Lang.F("noanswer", shown);
                return res;
            }
            UiCall(delegate { UseDevice(dev, true); });
            res["ok"] = true;
            res["text"] = dev.ToString();
            return res;
        }

        // ---------- trend and notifications ----------

        void Track(int soc)
        {
            DateTime now = DateTime.Now;
            if (lastSoc.HasValue)
            {
                if (soc > lastSoc.Value) { dir = 1; dirAt = now; peak = soc; batSent = false; fallingPolls = 0; }
                else if (soc < lastSoc.Value) { dir = -1; dirAt = now; }
            }
            if (!peak.HasValue || soc > peak.Value) peak = soc;
            // charge going down: 1 point below the peak (2 near 100% — stations dip 100 -> 99 while full), seen twice in a row
            int need = peak.Value >= 99 ? 2 : 1;
            if (peak.Value - soc >= need) fallingPolls++; else fallingPolls = 0;
            if (fallingPolls >= 2 && !batSent)
            {
                batSent = true;
                Log.Write("charge going down: " + peak + " -> " + soc);
                if (cfg.NotifyBattery) Balloon(Lang.T("bat_title"), Lang.F("bat_text", Lang.Pct(soc)), ToolTipIcon.Info);
            }
            if (soc <= cfg.Low && !lowSent)
            {
                lowSent = true;
                Log.Write("low charge: " + soc);
                if (cfg.NotifyLow) Balloon(Lang.T("low_title"), Lang.F("low_text", Lang.Pct(soc)), ToolTipIcon.Warning);
            }
            if (soc > cfg.Low + 2) lowSent = false;
            lastSoc = soc;
        }

        string Trend()
        {
            if (last == null) return "";
            if (last.Soc >= 100) return Lang.T("full");
            if (dir != 0 && (DateTime.Now - dirAt).TotalMinutes < 30) return Lang.T(dir > 0 ? "charging" : "discharging");
            return "";
        }

        bool Offline
        {
            get { return last == null || fails >= 3; }
        }

        string StatusLine()
        {
            if (!cfg.HasStation) return searching ? Lang.T("searching") : Lang.T("notfound_tip");
            if (last == null) return fails > 0 ? Lang.T("offline") : Lang.T("searching");
            string s = Lang.Pct(last.Soc);
            string t = Trend();
            if (t.Length > 0) s += " · " + t;
            if (fails >= 3) s += " · " + Lang.T("offline");
            return s;
        }

        string PowerLine()
        {
            if (last == null || !last.Ok) return "";
            List<string> parts = new List<string>();
            if (last.Grid.HasValue) parts.Add(Lang.T("grid") + " " + Watts(last.Grid.Value));
            if (last.Backup.HasValue && last.Backup.Value != 0) parts.Add(Lang.T("backup") + " " + Watts(last.Backup.Value));
            if (last.Solar.HasValue && last.Solar.Value != 0) parts.Add(Lang.T("solar") + " " + Watts(last.Solar.Value));
            return string.Join(" · ", parts.ToArray());
        }

        static string Watts(double w)
        {
            return Math.Round(w).ToString(CultureInfo.InvariantCulture) + " W";
        }

        string UpdatedLine()
        {
            return last == null ? "" : Lang.F("updated", last.At.ToString("HH:mm", CultureInfo.InvariantCulture));
        }

        void UpdateIcon()
        {
            if (exiting) return;
            int? soc = (!Offline && last != null) ? (int?)last.Soc : null;
            Icon old = tray.Icon;
            tray.Icon = Icons.Make(soc, cfg.Low);
            if (old != null) old.Dispose();
            string tip = "Marstek " + StatusLine();
            if (tip != lastTip)
            {
                // state changes only (not every minute): first reading, charge, trend, offline
                lastTip = tip;
                string pw = PowerLine();
                Log.Write("icon: " + tip + (pw.Length > 0 ? " | " + pw : ""));
            }
            string upd = UpdatedLine();
            if (upd.Length > 0) tip += "\n" + upd;
            tray.Text = tip.Length > 63 ? tip.Substring(0, 62) + "…" : tip;
        }

        void Balloon(string title, string text, ToolTipIcon icon)
        {
            if (exiting) return;
            if (string.IsNullOrEmpty(text)) text = " ";
            tray.ShowBalloonTip(8000, title, text, icon);
        }

        void LeftClick()
        {
            if (!cfg.HasStation) { Search(true); return; }
            OpenMain();
        }

        // the program window with the station data; the mode is asked once when it opens (if the last poll is old)
        public void OpenMain()
        {
            Ui.Open("main");
            if (cfg.HasStation && mode == null && !polling && (DateTime.Now - pollAt).TotalSeconds >= 30) Poll();
        }

        // "Refresh" in the window: not more often than every 30 s
        public bool RefreshNow()
        {
            if (!cfg.HasStation || polling || (DateTime.Now - pollAt).TotalSeconds < 30) return false;
            Poll();
            return true;
        }

        // ---------- menu ----------

        void BuildMenu()
        {
            menu.Items.Clear();
            Info(StatusLine());
            if (cfg.HasStation) Info(Device.Pretty(cfg.Name) + " · " + (cfg.Port == Station.DefaultPort ? cfg.Ip : cfg.Ip + ":" + cfg.Port));
            string p = PowerLine();
            if (p.Length > 0) Info(p);
            string u = UpdatedLine();
            if (u.Length > 0) Info(u);
            menu.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem open = Item(menu.Items, Lang.T("w_open"), delegate { if (cfg.HasStation) OpenMain(); else Search(true); });
            open.Font = new Font(open.Font, FontStyle.Bold);

            if (cfg.HasStation)
            {
                ToolStripMenuItem rf = Item(menu.Items, Lang.T("refresh"), delegate { if ((DateTime.Now - pollAt).TotalSeconds >= 30) Poll(); });
                rf.Enabled = (DateTime.Now - pollAt).TotalSeconds >= 30;
            }
            Item(menu.Items, Lang.T("find"), delegate { if (cfg.HasStation) Ui.Open("find"); else Search(true); });

            ToolStripMenuItem notify = new ToolStripMenuItem(Lang.T("notify"));
            ToolStripMenuItem nb = Item(notify.DropDownItems, Lang.T("notify_bat"), delegate { cfg.NotifyBattery = !cfg.NotifyBattery; cfg.Save(); });
            nb.Checked = cfg.NotifyBattery;
            ToolStripMenuItem nl = Item(notify.DropDownItems, Lang.F("notify_low", Lang.Pct(cfg.Low)), delegate { cfg.NotifyLow = !cfg.NotifyLow; cfg.Save(); });
            nl.Checked = cfg.NotifyLow;
            notify.DropDownItems.Add(new ToolStripSeparator());
            foreach (int lv in new int[] { 10, 20, 30, 50 })
            {
                int v = lv;
                ToolStripMenuItem li = Item(notify.DropDownItems, Lang.Pct(v), delegate { cfg.Low = v; lowSent = false; cfg.Save(); UpdateIcon(); });
                li.Checked = cfg.Low == v;
            }
            menu.Items.Add(notify);

            ToolStripMenuItem every = new ToolStripMenuItem(Lang.T("w_poll_menu"));
            foreach (int sec in new int[] { 120, 300, 600, 1800 })
            {
                int v = sec;
                ToolStripMenuItem pi = Item(every.DropDownItems, PollText(v) + (v == Config.SafePoll ? " " + Lang.T("w_poll_rec") : ""), delegate { SetPoll(v); });
                pi.Checked = cfg.Poll == v;
            }
            every.DropDownItems.Add(new ToolStripSeparator());
            ToolStripMenuItem risky = Item(every.DropDownItems, Lang.T("w_poll_more") + (cfg.Poll < Config.SafePoll ? " (" + PollText(cfg.Poll) + ")" : ""), delegate { Ui.Open("interval"); });
            risky.Checked = cfg.Poll < Config.SafePoll;
            menu.Items.Add(every);

            ToolStripMenuItem lang = new ToolStripMenuItem(Lang.T("language"));
            ToolStripMenuItem auto = Item(lang.DropDownItems, Lang.T("auto"), delegate { SetLang("auto"); });
            auto.Checked = cfg.Lang == "auto";
            for (int i = 0; i < Lang.Codes.Length; i++)
            {
                string c = Lang.Codes[i];
                ToolStripMenuItem li = Item(lang.DropDownItems, Lang.Names[i], delegate { SetLang(c); });
                li.Checked = cfg.Lang == c;
            }
            menu.Items.Add(lang);

            ToolStripMenuItem au = Item(menu.Items, Lang.T("autostart"), delegate
            {
                cfg.Autostart = !cfg.Autostart;
                Autostart.Set(cfg.Autostart);
                cfg.Save();
            });
            au.Checked = cfg.Autostart && Autostart.IsOn();
            Item(menu.Items, Lang.T("w_about"), delegate { Ui.Open("about"); });
            menu.Items.Add(new ToolStripSeparator());
            Item(menu.Items, Lang.T("exit"), delegate { Exit(); });
        }

        void Info(string s)
        {
            ToolStripMenuItem i = new ToolStripMenuItem(s);
            i.Enabled = false;
            menu.Items.Add(i);
        }

        static ToolStripMenuItem Item(ToolStripItemCollection to, string text, EventHandler click)
        {
            ToolStripMenuItem i = new ToolStripMenuItem(text);
            i.Click += click;
            to.Add(i);
            return i;
        }

        public static string PollText(int sec)
        {
            return sec >= 60 && sec % 60 == 0 ? Lang.F("w_poll_min", sec / 60) : Lang.F("w_poll_sec", sec);
        }

        // from the menu (2 min and more) or from the risk window (less than 2 min, only after "I take full responsibility")
        public bool SetPoll(int sec, bool accepted = false)
        {
            if (sec < Config.MinPoll) return false;
            if (sec < Config.SafePoll && !accepted) return false;
            cfg.Poll = sec;
            cfg.Save();
            Log.Write("poll every " + sec + " s" + (sec < Config.SafePoll ? " (below 2 min, accepted the risk)" : ""));
            return true;
        }

        public void SetLang(string code)
        {
            if (code != "auto" && Array.IndexOf(Lang.Codes, code) < 0) code = "auto";   // only the 4 languages
            cfg.Lang = code;
            cfg.Save();
            Lang.Set(code);
            UpdateIcon();
        }

        void Exit()
        {
            if (exiting) return;
            exiting = true;
            timer.Stop();
            tray.Visible = false;
            tray.Dispose();
            Ui.Stop();
            ExitThread();
        }
    }
}
