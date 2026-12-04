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
#if STEND
        // stand build (04.12, laptop / PC roles): one instance per folder, settings in %TEMP%\MarstekTray-stend-<folder>, test Run key
        public static readonly string Id = "Local\\MarstekTrayStend-" + StendTag;
        public static string StendTag { get { return ((uint)System.IO.Path.GetDirectoryName(Application.ExecutablePath).ToLowerInvariant().GetHashCode()).ToString("x8"); } }
#elif DEMO
        // demo build for showing the windows: the search never finds a station, settings in %TEMP%, no autostart
        const string Id = "Local\\MarstekTrayUnofficialDemo";
#elif PROBA
        // test build next to the installed program: real search and station, own settings in %TEMP%\MarstekTray-demo, no autostart / shortcut
        const string Id = "Local\\MarstekTrayUnofficialProba";
#else
        const string Id = "Local\\MarstekTrayUnofficial";
#endif
        static readonly string MutexName = Id;
        public static readonly string ShowEvent = Id + ".Show";
        public static readonly string QuitEvent = Id + ".Quit";

        [STAThread]
        static int Main(string[] args)
        {
            string a0 = args.Length > 0 ? args[0].ToLowerInvariant() : "";
            if (a0 == "--quit") return Signal(QuitEvent) ? 0 : 1;
            if (a0 == "--selftest") return SelfTest(args.Length > 1 ? args[1] : null);
            if (a0 == "--znachki-png") return IconsPng(args.Length > 1 ? args[1] : ".");
            if (a0 == "--vsplyvashka-png") return PopupPng(args.Length > 1 ? args[1] : ".", args.Length > 2 ? args[2] : "uk", args.Length > 3 ? args[3] : "");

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

        // --vsplyvashka-png <folder> [lang]: the clock popups (flyout + menu, dark + light) as PNG with sample data, nothing shown
        static int PopupPng(string dir, string lang, string models)
        {
            Lang.Set(lang);
            TrayView v = TrayApp.SampleView();
            if (models == "all") Vsplyvashka.PngModels(dir, v);
            else Vsplyvashka.Png(dir, v);
            return 0;
        }

        // --znachki-png <folder>: the 10 icons as the settings previews (48 CSS px at 100 / 150 / 200 % = 48 / 72 / 96 px) and as the tray draws them (16 / 24 / 32), dark + light; vremya.txt = ms per preview
        static int IconsPng(string dir)
        {
            Directory.CreateDirectory(dir);
            System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch(); int n = 0;
            foreach (string k in Znachki.Keys)
                foreach (bool light in new bool[] { false, true })
                {
                    string t = light ? "svitla" : "temna";
                    foreach (int px in new int[] { 48, 72, 96 })
                    {
                        sw.Start(); Bitmap b = Ui.Preview(k, 67, light, px); sw.Stop(); n++;
                        using (b) b.Save(Path.Combine(dir, k + "-" + t + "-prevyu-" + px + ".png"), System.Drawing.Imaging.ImageFormat.Png);
                    }
                    foreach (int px in new int[] { 16, 24, 32 })
                        using (Bitmap b = Znachki.Draw(k, 67, false, true, 20, false, px, light)) b.Save(Path.Combine(dir, k + "-" + t + "-trej-" + px + ".png"), System.Drawing.Imaging.ImageFormat.Png);
                }
            File.WriteAllText(Path.Combine(dir, "vremya.txt"), "previews: " + n + ", ms each: " + (sw.ElapsedMilliseconds / (double)n).ToString("0.0", CultureInfo.InvariantCulture));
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
                Reading r = Station.Read(d.Ip, d.Port, Station.BatVer(d.Name, d.Ver));
                sb.AppendLine("  " + d + " mac=" + d.Mac + " fw=" + d.Ver + " -> " + (r.Ok ? "soc " + r.Soc + "%, grid " + r.Grid + " W, backup " + r.Backup + " W, solar " + r.Solar + " W, cap " + r.CapWh + " Wh" : "no reading"));
                if (r.Ok)
                {
                    sb.AppendLine("    counters kWh: grid in " + r.GridInKwh + ", grid out " + r.GridOutKwh + ", pv " + r.PvKwh + ", load " + r.LoadKwh);
                    if (Station.HasPvInputs(d.Name))
                    {
                        List<PvInput> pv = Station.Solar(d.Ip, d.Port);
                        if (pv == null) sb.AppendLine("    PV.GetStatus: no answer");
                        else foreach (PvInput p in pv) sb.AppendLine("    PV" + p.N + ": " + p.Power + " W, " + p.Volt + " V, " + p.Amp + " A, work=" + p.Work);
                    }
                    BatInfo bi = Station.Battery(d.Ip, d.Port, Station.BatVer(d.Name, d.Ver));
                    if (bi == null) sb.AppendLine("    Bat.GetStatus: " + (Station.BatVer(d.Name, d.Ver) == 0 ? "not asked (firmware " + d.Ver + " < " + Station.MinGoodVer(d.Name) + ")" : "no answer"));
                    else sb.AppendLine("    battery: temp " + bi.Temp + " C, left " + bi.RemainWh + " Wh, rated " + bi.RatedWh + " Wh, charge " + bi.CanCharge + ", discharge " + bi.CanDischarge);
                }
            }
            sb.AppendLine(bad == 0 ? "RESULT OK" : "RESULT ERRORS " + bad);
            File.WriteAllText(Path.Combine(dir, "selftest.txt"), sb.ToString(), new UTF8Encoding(false));
            return bad == 0 ? 0 : 2;
        }
    }

    partial class TrayApp : ApplicationContext
    {
        readonly Config cfg;
        readonly NotifyIcon tray;
        readonly Control ui;
        readonly System.Windows.Forms.Timer timer;
        readonly bool silent;
        EventWaitHandle showEv, quitEv;
        List<Device> choices = new List<Device>();
        int searches;
        DateTime searchEnd = DateTime.MinValue;
        System.Windows.Forms.Timer fast;

        // several stations (03.12): one StationRun per station of the settings, each on its own timer (Tick)
        readonly List<StationRun> runs = new List<StationRun>();
        bool searching, exiting;
        DateTime lastSearch = DateTime.MinValue;
        string lastTip = "";
        // "Add station": the search for new ones (the window shows found / already added)
        bool addSearching;
        List<Device> addFound = new List<Device>();
        // the popup at the clock shows this station
        StationRun flyRun;

        public TrayApp(bool fromAutostart)
        {
            silent = fromAutostart;
            cfg = Config.Load();
            RoleInit();   // the brother's laptop / PC (data\config.json next to the exe): Noutbuk.cs
            foreach (StationCfg c in cfg.Stations) runs.Add(new StationRun(c));
            Lang.Set(cfg.Lang);
            ui = new Control();
            ui.CreateControl();
            IntPtr force = ui.Handle;

            tray = new NotifyIcon();
            tray.Icon = Icons.Make(cfg.Icon, null, false, false, cfg.Low, true);
            tray.Text = "Marstek: " + Lang.T("searching");
            // own Windows 11 popups (Vsplyvashka.cs): left click = the flyout, right click = the menu
            tray.MouseClick += delegate(object s, MouseEventArgs e) { StationRun r = MainRun(); if (e.Button == MouseButtons.Left) LeftClick(r); else if (e.Button == MouseButtons.Right) RightClick(r); };
            // the taskbar turned light / dark: the icon follows
            Microsoft.Win32.SystemEvents.UserPreferenceChanged += delegate { Post(UpdateIcon); };
#if STEND
            tray.Visible = Environment.GetEnvironmentVariable("MARSTEK_STEND_NOTRAY") != "1";   // stand on Vanya's PC: no icon at his clock
#else
            tray.Visible = true;
#endif

            if (!cfg.Existed || cfg.Migrated) cfg.Save();
            if (cfg.AutostartAsked && cfg.Autostart) Autostart.Set(true);   // a new install: only after the answer in the window

            showEv = new EventWaitHandle(false, EventResetMode.AutoReset, Program.ShowEvent);
            quitEv = new EventWaitHandle(false, EventResetMode.AutoReset, Program.QuitEvent);
            ThreadPool.RegisterWaitForSingleObject(showEv, delegate { Post(delegate { if (!cfg.HasStation) Search(true); else OpenMain(); }); }, null, -1, false);
            ThreadPool.RegisterWaitForSingleObject(quitEv, delegate { Post(Exit); }, null, -1, false);

            timer = new System.Windows.Forms.Timer();
            timer.Interval = 10 * 1000;
            timer.Tick += delegate { Tick(); };
            timer.Start();
            // while the window is open and there is no station yet: search again and again (the window closes when found)
            // свой значок «по черзі з цифрою»: каждые 2 с цифра <-> знак (только когда в этом состоянии есть знак)
            phaseTimer = new System.Windows.Forms.Timer();
            phaseTimer.Interval = 2000;
            phaseTimer.Tick += delegate
            {
                // several stations: blinks when at least one icon at the clock has a sign in its state
                bool alt = false;
                foreach (StationRun r in runs)
                {
                    if (r.icon == null && r != MainRun()) continue;
                    int? psoc = (!r.Offline && r.last != null) ? (int?)r.last.Soc : null;
                    string ptc = r.TrendCode();
                    alt |= Sborka.Alternates(MoiZnachki.Spec(cfg.Icon), psoc, ptc == "charging", ptc == "discharging", cfg.Low, psoc == null);
                }
                if (!alt && Znachki.Phase == 0) { phaseLogged = false; return; }
                if (alt && !phaseLogged) { phaseLogged = true; Log.Write("icon: " + cfg.Icon + " by turns with the number (2 s)"); }
                Znachki.Phase = alt ? 1 - Znachki.Phase : 0;
                UpdateIcon();
            };
            phaseTimer.Start();
            fast = new System.Windows.Forms.Timer();
            fast.Interval = 2000;
            fast.Tick += delegate { if (!cfg.HasStation && Ui.IsOpen && !searching && choices.Count < 2 && (DateTime.Now - searchEnd).TotalSeconds >= 4) Search(false); };
            fast.Start();

            Ui.Start(this);
            if (!Rol.On) Shortcut.Ensure();   // the brother's laptop / PC: no Start menu shortcut (04.12)
            SyncIcons();
            RoleStart();
            if (cfg.HasStation) { foreach (StationRun r in runs) Poll(r); if (!silent && !Rol.On) OpenMain(); }   // laptop / PC: no window by itself (Vanya may be playing)
            else if (!Rol.On) Search(!silent);
        }

        void Post(MethodInvoker m)
        {
            try { if (!exiting) ui.BeginInvoke(m); } catch { }
        }

        // the selected station (the window, the single icon); null = no station yet
        StationRun Sel
        {
            get
            {
                StationCfg c = cfg.Sel;
                foreach (StationRun r in runs) if (r.Cfg == c) return r;
                return null;
            }
        }

        StationRun RunById(int id) { foreach (StationRun r in runs) if (r.Cfg.Id == id) return r; return null; }

        // the main icon shows the selected station, or (one icon per station) the first one
        StationRun MainRun() { return cfg.IconEach && runs.Count > 0 ? runs[0] : Sel; }

        // each station on its own timer: due by its own poll interval
        void Tick()
        {
            if (cfg.HasStation) { foreach (StationRun r in runs.ToArray()) if ((DateTime.Now - r.pollAt).TotalSeconds >= r.EffPoll() - 1) Poll(r); }
            else if (!Rol.On && !Ui.IsOpen && (DateTime.Now - lastSearch).TotalMinutes >= 3) Search(false);
        }

        // ---------- station ----------

        void Poll(StationRun s)
        {
            if (s.polling) return;
            if (!RoleMayPoll(s)) { s.manualPoll = false; return; }   // the laptop: not sooner than its interval; a PC: never
            s.polling = true;
            s.pollAt = DateTime.Now;
            string ip = s.Cfg.Ip;
            int port = s.Cfg.Port;
            bool wantMode = RoleWantMode(s, ((s.mode == null || (Ui.IsOpen && s == Sel)) && s.modeMiss < 2) || s.pollNo % 5 == 0);
            s.pollNo++;
            int ver = s.Cfg.Ver;
            string name = s.Cfg.Name;
            bool wantVer = ver == 0 && !s.verAsked;
            if (wantVer) s.verAsked = true;
            bool wantPv = RoleWantPv(s, Station.HasPvInputs(name) && (DateTime.Now - s.pvAt).TotalSeconds >= 110);
            if (wantPv) s.pvAt = DateTime.Now;
            bool wantBat = (DateTime.Now - s.batAt).TotalMinutes >= 5;
            ThreadPool.QueueUserWorkItem(delegate
            {
                // one request at a time to this station, 1.5 s of silence between them (Station.Ask; other stations do not wait)
                Reading r = Station.Read(ip, port, Station.BatVer(name, ver));
                int newVer = r.Ok && wantVer ? Station.Firmware(ip, port) : 0;
                int v = ver > 0 ? ver : newVer;
                if (r.Ok && wantMode)
                {
                    r.ModeAsked = true;
                    r.ModeRaw = Station.ModeResult(ip, port);
                    if (r.ModeRaw != null) r.Mode = Convert.ToString(r.ModeRaw["mode"]);
                }
                List<PvInput> pv = r.Ok && wantPv ? Station.Solar(ip, port) : null;
                BatInfo bi = r.Ok && wantBat && Station.BatVer(name, v) > 0 ? Station.Battery(ip, port, v) : null;
                Post(delegate
                {
                    s.polling = false;
                    if (!runs.Contains(s)) return;   // removed meanwhile
                    if (r.Mode != null) s.mode = r.Mode;
                    if (r.ModeAsked) s.modeMiss = r.Mode != null ? 0 : s.modeMiss + 1;
                    if (newVer > 0 && s.Cfg.Ip == ip) { s.Cfg.Ver = newVer; cfg.Save(); Log.Write("firmware " + newVer + " (" + ip + ")"); }
                    if (pv != null) { s.pvInputs = pv; s.pvGot = DateTime.Now; }
                    if (r.Ok && wantBat && Station.BatVer(name, v) > 0) s.batAt = DateTime.Now;
                    if (bi != null) s.batInfo = bi;
                    OnReading(s, r);
                });
            });
        }

        void OnReading(StationRun s, Reading r)
        {
            if (s.manualPoll)
            {
                s.manualPoll = false;
                s.refMsg = r.Ok ? Lang.T("w_a_ref_ok").Replace("{0}", DateTime.Now.ToString("HH:mm", CultureInfo.InvariantCulture)) : Lang.T("w_a_ref_fail");
                s.refErr = !r.Ok; s.refAt = DateTime.Now;
            }
            if (r.Ok)
            {
                if (r.Soc == 0 && s.last != null && s.last.Soc >= 10 && !s.zeroOnce)
                {
                    s.zeroOnce = true;
                    Log.Write("0 % right after " + s.last.Soc + " % (" + s.Cfg.Ip + "): kept the old value until 0 repeats");
                    r.Soc = s.last.Soc;
                }
                else if (r.Soc != 0) s.zeroOnce = false;
                // Venus A v148 sends pv_power 0 always: the sum of the PV inputs instead (when they are fresh)
                double pvSum = s.PvSum();
                if ((r.Solar ?? 0) <= 0 && pvSum > 0) r.Solar = pvSum;
                if (s.fails >= 3) Log.Write("station answers again: " + s.Cfg.Ip);
                s.fails = 0;
                s.last = r;
                Track(s, r.Soc);
                s.Flow(r);
            }
            else
            {
                s.fails++;
                if (s.fails == 1 || s.fails % 10 == 0) Log.Write("no answer from " + s.Cfg.Ip + ":" + s.Cfg.Port + " (" + s.fails + ")");
                if (s.fails % 3 == 0 && RoleMayFind()) FindAgain(s);
            }
            UpdateIcon(s);
            RoleAfterPass(s, r);
        }

        // one network search at a time (broadcast + /24): whoever asks while it runs gets the same answer
        List<Action<List<Device>>> findWaiters = new List<Action<List<Device>>>();
        void FindAll(Action<List<Device>> done)
        {
            findWaiters.Add(done);
            if (searching) return;
            searching = true;
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<Device> f = Station.FindAll();
                Post(delegate
                {
                    searching = false;
                    List<Action<List<Device>>> w = findWaiters;
                    findWaiters = new List<Action<List<Device>>>();
                    foreach (Action<List<Device>> a in w) a(f);
                });
            });
        }

        // the station's address may have changed (DHCP): look for the same station (by its MAC) again.
        // Several stations: only by MAC, and never onto the address of another own station.
        void FindAgain(StationRun s)
        {
            if (s.finding) return;
            s.finding = true;
            string mac = s.Cfg.Mac;
            FindAll(delegate(List<Device> f)
            {
                s.finding = false;
                if (!runs.Contains(s)) return;
                Device hit = null;
                foreach (Device d in f)
                {
                    bool same = mac.Length > 0 ? string.Equals(d.Mac, mac, StringComparison.OrdinalIgnoreCase) : runs.Count == 1 && f.Count == 1;
                    if (!same) continue;
                    bool taken = false;
                    foreach (StationRun o in runs) if (o != s && o.Cfg.Ip == d.Ip && o.Cfg.Port == d.Port) taken = true;
                    if (!taken) hit = d;
                }
                if (hit != null && (hit.Ip != s.Cfg.Ip || hit.Port != s.Cfg.Port))
                {
                    Log.Write("station moved: " + s.Cfg.Ip + " -> " + hit.Ip);
                    s.Cfg.Ip = hit.Ip;
                    s.Cfg.Port = hit.Port;
                    if (hit.Ver > 0) s.Cfg.Ver = hit.Ver;
                    cfg.Save();
                    Poll(s);
                }
            });
        }

        // no station yet: look for one (one found -> it, several -> the window asks)
        bool searchAsked;
        void Search(bool showWindow)
        {
            if (showWindow) { if (cfg.HasStation) { FindNew(); Ui.Open("find"); } else Ui.Open("search"); }
            if (cfg.HasStation || searchAsked) return;
            searchAsked = true;
            lastSearch = DateTime.Now;
            FindAll(delegate(List<Device> f)
            {
                searchAsked = false;
                searchEnd = DateTime.Now;
                if (cfg.HasStation) return;
                searches++;
                if (f.Count == 1) AddStation(f[0], true);
                else if (f.Count > 1) { choices = f; Ui.Open("search"); }
                UpdateIcon();
            });
            UpdateIcon();
        }

        StationRun Known(Device d) { foreach (StationRun r in runs) if (r.Is(d)) return r; return null; }

        // a station into the list (not instead of the old one); it becomes the selected one. Already in the list: just selected.
        public StationRun AddStation(Device d, bool announce)
        {
            StationRun had = Known(d);
            if (had != null) { cfg.Selected = had.Cfg.Id; cfg.Save(); UpdateIcon(); return had; }
            bool first = runs.Count == 0;
            StationCfg c = new StationCfg();
            c.Id = cfg.NextId(); c.Ip = d.Ip; c.Port = d.Port; c.Mac = d.Mac ?? ""; c.Name = d.Name; c.Ver = d.Ver;
            if (!first) c.Poll = Config.SafePoll;
            cfg.Stations.Add(c);
            cfg.Selected = c.Id;
            cfg.Save();
            StationRun s = new StationRun(c);
            runs.Add(s);
            Log.Write("station " + c.Id + ": " + d + " mac=" + d.Mac + " fw=" + d.Ver + " (stations: " + runs.Count + ")");
            choices = new List<Device>();
            if (announce) Balloon(null, Lang.T("found_title"), Lang.F("found_text", d.Model(), d.Address()), ToolTipIcon.Info);
            if (first && Ui.IsOpen) Ui.View = "main";
            SyncIcons();
            Poll(s);
            UpdateIcon();
            return s;
        }

        // ---------- several stations: choose / rename / remove (window) ----------

        public bool SelectStation(int id)
        {
            StationRun s = RunById(id);
            if (s == null) return false;
            if (cfg.Selected != id) { cfg.Selected = id; cfg.Save(); Log.Write("selected station " + id + " (" + s.Cfg.Ip + ")"); }
            if (s.mode == null && s.modeMiss < 2 && !s.polling && (DateTime.Now - s.pollAt).TotalSeconds >= 30) Poll(s);
            UpdateIcon();
            return true;
        }

        public bool RenameStation(int id, string name)
        {
            StationRun s = RunById(id);
            if (s == null) return false;
            string l = StationCfg.CleanLabel(name);
            if (l == Device.Pretty(s.Cfg.Name)) l = "";   // the model name itself = no own name
            s.Cfg.Label = l;
            cfg.Save();
            Log.Write("station " + id + " renamed");
            UpdateIcon();
            return true;
        }

        // only from this program: the station itself and its Marstek settings stay as they are
        public bool RemoveStation(int id)
        {
            StationRun s = RunById(id);
            if (s == null) return false;
            runs.Remove(s);
            cfg.Stations.Remove(s.Cfg);
            if (s.icon != null) { s.icon.Visible = false; s.icon.Dispose(); s.icon = null; }
            if (flyRun == s) { Vsplyvashka.CloseAll(); flyRun = null; }
            if (cfg.Sel != null) cfg.Selected = cfg.Sel.Id; else cfg.Selected = 0;
            cfg.Save();
            Log.Write("station " + id + " removed (" + s.Cfg.Ip + "), left: " + runs.Count);
            if (runs.Count == 0)
            {
                // the last one: as the first start — search
                searches = 0;
                choices = new List<Device>();
                Ui.View = "search";
                Search(false);
            }
            SyncIcons();
            UpdateIcon();
            return true;
        }

        // the "Add station" screen: search for new ones (found ones already in the list come back marked)
        public void FindNew()
        {
            addSearching = true;
            addFound = new List<Device>();
            FindAll(delegate(List<Device> f) { addSearching = false; addFound = f; });
        }

        public void AddChoice(string address)
        {
            foreach (Device d in addFound)
                if (d.Address() == address && Known(d) == null) { AddStation(d, false); return; }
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
            StationRun sel = Sel;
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
            d["viewSeq"] = Ui.ViewSeq;
            d["searching"] = searching;
            d["searches"] = searches;
            d["ble"] = false;
            d["poll"] = EffPoll();
            d["notifyBattery"] = cfg.NotifyBattery;
            d["notifyLow"] = cfg.NotifyLow;
            d["low"] = cfg.Low;
            d["autostart"] = cfg.Autostart && Autostart.IsOn();
            d["askAutostart"] = !cfg.AutostartAsked;
            d["icon"] = cfg.Icon;
            d["topView"] = cfg.TopView;
            d["topHide"] = cfg.TopHide;
            d["flowView"] = cfg.FlowView;
            d["batteries"] = cfg.Batteries;
            d["iconEach"] = cfg.IconEach;
            d["lightTaskbar"] = Znachki.LightTaskbar();
            List<object> icons = new List<object>();
            foreach (string k in Znachki.Keys) icons.Add(Pair(k, Znachki.Name(k, Lang.Current)));
            d["icons"] = icons;
            d["mine"] = MoiZnachki.ForUi();
            d["pollText"] = PollText(EffPoll());
            d["ctShared"] = cfg.HasStation && Station.SharesCt(cfg.Name);
            if (sel != null)
            {
                Dictionary<string, object> s = new Dictionary<string, object>();
                Reading last = sel.last;
                s["id"] = sel.Cfg.Id;
                s["name"] = sel.Cfg.Shown;
                s["model"] = Device.Pretty(sel.Cfg.Name);
                s["modelKey"] = Stancii.KeyFor(sel.Cfg.Name);
                s["ip"] = IpText(sel.Cfg);
                s["soc"] = last != null ? (object)last.Soc : null;
                s["pct"] = last != null ? Lang.Pct(last.Soc) : "";
                s["status"] = last != null ? sel.Trend() : "";
                s["trend"] = last != null ? sel.TrendCode() : "";
                s["online"] = !sel.Offline;
                s["updated"] = last != null ? last.At.ToString("HH:mm", CultureInfo.InvariantCulture) : "";
                s["grid"] = last != null ? (object)last.Grid : null;
                s["gridIn"] = sel.GridIn();
                s["eta"] = sel.Eta();
                s["backup"] = last != null ? (object)last.Backup : null;
                s["solar"] = last != null ? (object)last.Solar : null;
                s["battery"] = last != null ? (object)last.Battery : null;
                double? capWh = sel.CapWh();
                s["cap"] = capWh.HasValue ? (object)Math.Round(capWh.Value / 1000.0, 2) : null;
                double? leftWh = sel.LeftWh();
                s["left"] = leftWh.HasValue ? (object)Math.Round(leftWh.Value / 1000.0, 2) : null;
                s["fw"] = sel.Cfg.Ver > 0 ? (object)sel.Cfg.Ver : null;
                s["temp"] = sel.batInfo != null && sel.batInfo.Temp.HasValue && (DateTime.Now - sel.batInfo.At).TotalMinutes < 20 ? (object)Math.Round(sel.batInfo.Temp.Value, 1) : null;
                s["energy"] = sel.Energy();
                s["pv"] = sel.PvList();
                s["mode"] = sel.mode;   // null = the station does not report a mode -> the window hides the row
                s["canRefresh"] = !sel.polling && (Rol.On ? ManualLeft(sel) == 0 : (DateTime.Now - sel.pollAt).TotalSeconds >= 30);
                s["refMsg"] = sel.RefNow;
                s["refErr"] = sel.refErr;
                d["station"] = s;
            }
            else d["station"] = null;
            // all stations, for the list under the name and in the settings
            List<object> all = new List<object>();
            foreach (StationRun r in runs)
            {
                Dictionary<string, object> x = new Dictionary<string, object>();
                x["id"] = r.Cfg.Id;
                x["name"] = r.Cfg.Shown;
                x["model"] = Device.Pretty(r.Cfg.Name);
                x["modelKey"] = Stancii.KeyFor(r.Cfg.Name);
                x["ip"] = IpText(r.Cfg);
                x["soc"] = r.last != null ? (object)r.last.Soc : null;
                x["trend"] = r.last != null ? r.TrendCode() : "";
                x["online"] = !r.Offline;
                double? cw = r.CapWh();
                x["cap"] = cw.HasValue ? (object)Math.Round(cw.Value / 1000.0, 2) : null;
                x["batteries"] = r.Cfg.Batteries;
                x["selected"] = r == sel;
                all.Add(x);
            }
            d["stations"] = all;
            // "Add station": what the search found; the ones already in the list are marked (with their own name)
            Dictionary<string, object> add = new Dictionary<string, object>();
            add["searching"] = addSearching;
            List<object> found = new List<object>();
            foreach (Device c in addFound)
            {
                StationRun k = Known(c);
                Dictionary<string, object> x = new Dictionary<string, object>();
                x["model"] = c.Model();
                x["modelKey"] = Stancii.KeyFor(c.Model());
                x["ip"] = c.Address();
                x["mac"] = c.Mac;
                x["added"] = k != null;
                x["name"] = k != null ? k.Cfg.Shown : "";
                found.Add(x);
            }
            add["found"] = found;
            d["add"] = add;
            List<object> ch = new List<object>();
            foreach (Device c in choices)
            {
                Dictionary<string, object> x = new Dictionary<string, object>();
                x["model"] = c.Model();
                x["modelKey"] = Stancii.KeyFor(c.Model());
                x["ip"] = c.Address();
                x["mac"] = c.Mac;
                ch.Add(x);
            }
            d["choices"] = ch;
            return d;
        }

        static string IpText(StationCfg c) { return c.Port == Station.DefaultPort ? c.Ip : c.Ip + ":" + c.Port; }

        static Dictionary<string, object> Pair(string code, string name)
        {
            Dictionary<string, object> p = new Dictionary<string, object>();
            p["code"] = code;
            p["name"] = name;
            return p;
        }

        // the old "search again" (the "Your station" screen): with several stations nothing is forgotten — the "Add station" screen instead
        public void Research()
        {
            Log.Write("search again from the window -> add station");
            if (!cfg.HasStation) { searches = 0; choices = new List<Device>(); Ui.View = "search"; Search(false); return; }
            FindNew();
            Ui.Open("find");
        }

        public void UseChoice(string address)
        {
            foreach (Device d in choices)
                if (d.Address() == address) { AddStation(d, true); return; }
        }

        // manual IP from the window; runs on the request thread (the probe takes up to 8 s). add: from the "Add station" screen
        public Dictionary<string, object> ConnectManual(string text, bool add)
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
            bool known = false;
            UiCall(delegate { foreach (StationRun r in runs) if (r.Cfg.Ip == addr && r.Cfg.Port == port) known = true; });
            if (known)
            {
                res["ok"] = false;
                res["text"] = Lang.T("w_st_already_ip").Replace("{0}", shown);
                return res;
            }
            Device dev = Station.Probe(addr, port);
            if (dev == null)
            {
                Log.Write("manual " + shown + ": no answer");
                res["ok"] = false;
                res["text"] = Lang.F("noanswer", shown);
                return res;
            }
            // the same station under another address (by MAC): already in the list
            bool same = false;
            UiCall(delegate { same = Known(dev) != null; });
            if (same && add)
            {
                res["ok"] = false;
                res["text"] = Lang.T("w_st_already_ip").Replace("{0}", shown);
                return res;
            }
            UiCall(delegate { AddStation(dev, !add); });
            res["ok"] = true;
            res["text"] = dev.ToString();
            return res;
        }

        // ---------- trend and notifications ----------

        void Track(StationRun s, int soc)
        {
            DateTime now = DateTime.Now;
            if (s.lastSoc.HasValue)
            {
                if (soc > s.lastSoc.Value) { s.dir = 1; s.dirAt = now; s.peak = soc; s.batSent = false; s.fallingPolls = 0; }
                else if (soc < s.lastSoc.Value) { s.dir = -1; s.dirAt = now; }
            }
            if (!s.peak.HasValue || soc > s.peak.Value) s.peak = soc;
            // charge going down: 1 point below the peak (2 near 100% — stations dip 100 -> 99 while full), seen twice in a row
            int need = s.peak.Value >= 99 ? 2 : 1;
            if (s.peak.Value - soc >= need) s.fallingPolls++; else s.fallingPolls = 0;
            if (s.fallingPolls >= 2 && !s.batSent)
            {
                s.batSent = true;
                Log.Write("charge going down (" + s.Cfg.Ip + "): " + s.peak + " -> " + soc);
                if (cfg.NotifyBattery) Balloon(s, Named(s, Lang.T("bat_title")), Lang.F("bat_text", Lang.Pct(soc)), ToolTipIcon.Info);
            }
            if (soc <= cfg.Low && !s.lowSent)
            {
                s.lowSent = true;
                Log.Write("low charge (" + s.Cfg.Ip + "): " + soc);
                if (cfg.NotifyLow) Balloon(s, Named(s, Lang.T("low_title")), Lang.F("low_text", Lang.Pct(soc)), ToolTipIcon.Warning);
            }
            if (soc > cfg.Low + 2) s.lowSent = false;
            s.lastSoc = soc;
        }

        // several stations: «Гараж · Заряд падає» — which station the notification is about
        string Named(StationRun s, string title) { return runs.Count > 1 ? s.Cfg.Shown + " · " + title : title; }

        // ---------- the tray icons: one (the selected station) or one per station ----------

        // the icons match the setting and the list: one per station from the second on (the first / selected one is the main icon)
        void SyncIcons()
        {
            if (exiting) return;
            foreach (StationRun r in runs)
            {
                bool want = cfg.IconEach && runs.IndexOf(r) > 0;
                if (want && r.icon == null)
                {
                    StationRun me = r;
                    NotifyIcon ni = new NotifyIcon();
                    ni.Icon = Icons.Make(cfg.Icon, null, false, false, cfg.Low, true);
                    ni.Text = "Marstek";
                    ni.MouseClick += delegate(object o, MouseEventArgs e) { if (e.Button == MouseButtons.Left) LeftClick(me); else if (e.Button == MouseButtons.Right) RightClick(me); };
                    ni.Visible = true;
                    r.icon = ni;
                }
                else if (!want && r.icon != null) { r.icon.Visible = false; r.icon.Dispose(); r.icon = null; }
                r.lastTip = "";
            }
        }

        NotifyIcon IconOf(StationRun s) { return s != null && s.icon != null ? s.icon : tray; }

        void UpdateIcon()
        {
            if (exiting) return;
            if (!cfg.HasStation)
            {
                Icon old = tray.Icon;
                tray.Icon = Icons.Make(cfg.Icon, null, false, false, cfg.Low, true);
                if (old != null) old.Dispose();
                string t = "Marstek " + (searching ? Lang.T("searching") : Lang.T("notfound_tip"));
                if (t != lastTip) { lastTip = t; Log.Write("icon: " + t); }
                tray.Text = t.Length > 63 ? t.Substring(0, 62) + "…" : t;
                if (Vsplyvashka.IsOpen) Vsplyvashka.Update(View(null));
                return;
            }
            foreach (StationRun r in runs.ToArray()) UpdateIcon(r);
        }

        void UpdateIcon(StationRun s)
        {
            if (exiting || s == null) return;
            if (s.icon == null && s != MainRun()) { if (Vsplyvashka.IsOpen && flyRun == s) Vsplyvashka.Update(View(s)); return; }   // no own icon: not shown at the clock
            NotifyIcon ni = IconOf(s);
            int? soc = (!s.Offline && s.last != null) ? (int?)s.last.Soc : null;
            Icon old = ni.Icon;
            string tc = s.TrendCode();
            ni.Icon = Icons.Make(cfg.Icon, soc, tc == "charging", tc == "discharging", cfg.Low, soc == null);
            if (old != null) old.Dispose();
            if (Vsplyvashka.IsOpen && (flyRun == s || flyRun == null)) Vsplyvashka.Update(View(s));
            string tip = (runs.Count > 1 ? s.Cfg.Shown : "Marstek") + " " + s.StatusLine();
            if (tip != s.lastTip)
            {
                // state changes only (not every minute): first reading, charge, trend, offline
                s.lastTip = tip;
                string pw = s.PowerLine();
                Log.Write("icon: " + tip + (pw.Length > 0 ? " | " + pw : "") + (runs.Count > 1 ? " (" + s.Cfg.Ip + ")" : ""));
            }
            string upd = s.UpdatedLine();
            if (upd.Length > 0) tip += "\n" + upd;
            ni.Text = tip.Length > 63 ? tip.Substring(0, 62) + "…" : tip;
        }

        void Balloon(StationRun s, string title, string text, ToolTipIcon icon)
        {
            if (exiting) return;
            if (string.IsNullOrEmpty(text)) text = " ";
            IconOf(s).ShowBalloonTip(8000, title, text, icon);
        }

        void LeftClick(StationRun s)
        {
            flyRun = s;
            Vsplyvashka.Flyout(View(s), delegate { RefreshNow(s); }, delegate { OpenStation(s); }, delegate { Ui.Open("settings"); });
        }

        void RightClick(StationRun s)
        {
            flyRun = s;
            Vsplyvashka.Menu(View(s), delegate { OpenStation(s); }, delegate { RefreshNow(s); LeftClick(s); }, delegate { Search(true); },
                delegate { Ui.Open("settings"); }, delegate { Exit(); });
        }

        // "All data" / "Open" from the popup of a station: the window with that station
        void OpenStation(StationRun s)
        {
            if (!cfg.HasStation) { Search(true); return; }
            if (s != null && runs.Contains(s)) SelectStation(s.Cfg.Id);
            OpenMain();
        }

        // what the popups show, in the current language (the same words as the window)
        TrayView View(StationRun r)
        {
            TrayView v = new TrayView();
            if (r == null || !runs.Contains(r)) r = cfg.HasStation ? MainRun() : null;
            v.HasStation = r != null;
            v.Online = r != null && !r.Offline;
            v.Title = r != null ? r.Cfg.Shown : "Marstek Tray";
            v.ModelKey = Stancii.KeyFor(r != null ? r.Cfg.Name : "");
            if (r == null) v.Status = Cap(searching ? Lang.T("searching") : Lang.T("notfound_tip"));
            else if (r.last == null) v.Status = Cap(r.fails > 0 ? Lang.T("offline") : Lang.T("searching"));
            else v.Status = Cap(v.Online ? Lang.T("w_d_online") : Lang.T("offline")) + " · " + Lang.T("w_a_upd").Replace("{0}", r.last.At.ToString("HH:mm", CultureInfo.InvariantCulture));
            if (r != null && r.last != null && v.Online)
            {
                v.Soc = r.last.Soc;
                v.Grid = r.last.Grid ?? 0; v.Backup = r.last.Backup ?? 0; v.Solar = r.last.Solar ?? 0;
                v.Trend = r.TrendCode();
                FillState(v);
                v.Eta = r.Eta();
            }
            v.CanRefresh = true;   // always answers (RefreshNow says why not)
            if (Rol.On) v.TEco = Rol.R("eco_menu");
            string rn = r != null ? r.RefNow : noStRef;
            if (rn.Length > 0) { v.Status = rn; v.StatusErr = r != null ? r.refErr : true; }
            Texts(v);
            if (cfg.HasStation) v.TFind = Lang.T("w_st_add") + "…";   // the menu: "Add station…" (opens the window screen)
            return v;
        }

        static void Texts(TrayView v)
        {
            v.TRefresh = Lang.T("w_d_refresh"); v.TAll = Lang.T("w_a_all"); v.TSettings = Lang.T("w_a_settings"); v.TOpen = Lang.T("w_a_open");
            v.TRefreshNow = Lang.T("refresh"); v.TFind = Lang.T("find"); v.TExit = Lang.T("exit");
        }

        // «! Від батареї · 218 Вт» / «Заряджається · 640 Вт» / «Від мережі · 240 Вт» / «Повна» / «Очікування» — like the window
        static void FillState(TrayView v)
        {
            if (v.Trend == "discharging") { v.Mark = "!"; v.State = Lang.T("w_a_from_bat") + (v.Backup > 0 ? " · " + W(v.Backup) : ""); }
            else if (v.Trend == "charging") v.State = Cap(Lang.T("charging")) + (v.Grid < 0 ? " · " + W(v.Grid) : v.Solar > 0 ? " · " + W(v.Solar) : "");
            else if (v.Trend == "full") v.State = Cap(Lang.T("full"));
            else if (v.Backup > 0) v.State = Cap(Lang.T("backup")) + " · " + W(v.Backup);   // grid or battery behind it: not known yet
            else v.State = Cap(Lang.T("w_d_idle"));
        }

        static string W(double w) { return Math.Round(Math.Abs(w)).ToString(CultureInfo.InvariantCulture) + " " + Lang.T("w_a_w"); }
        static string Cap(string s) { return string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1); }

        // sample data for --vsplyvashka-png
        public static TrayView SampleView()
        {
            TrayView v = new TrayView();
            v.HasStation = v.Online = v.CanRefresh = true; v.Title = "Venus A"; v.Soc = 67; v.Backup = 218; v.Trend = "discharging";
            v.Eta = Lang.T("w_a_eta_empty").Replace("{0}", StationRun.Dur(4160 * 0.67 / 218));
            v.Status = Cap(Lang.T("w_d_online")) + " · " + Lang.T("w_a_upd").Replace("{0}", "20:28");
            FillState(v); Texts(v);
            return v;
        }

        System.Windows.Forms.Timer phaseTimer;
        bool phaseLogged;

        // the icon builder: save / delete an own icon (znachki.json); a saved icon is set next to the clock right away (Vanya 03.12)
        public bool SaveMine(Dictionary<string, object> b)
        {
            object v;
            string act = b.TryGetValue("action", out v) ? Convert.ToString(v) : "";
            string id = b.TryGetValue("id", out v) ? Convert.ToString(v) : "";
            if (act == "delete")
            {
                if (!MoiZnachki.Delete(id)) return false;
                if (cfg.Icon == "my:" + id) { string bs = MoiZnachki.LastBase; cfg.Icon = Array.IndexOf(Znachki.Keys, bs) >= 0 ? bs : "digits"; cfg.Save(); }
                Log.Write("icon builder: deleted " + id);
                UpdateIcon();
                return true;
            }
            string name = b.TryGetValue("name", out v) ? Convert.ToString(v) : "";
            string bas = b.TryGetValue("base", out v) ? Convert.ToString(v) : "";
            Dictionary<string, object> spec = b.TryGetValue("spec", out v) ? v as Dictionary<string, object> : null;
            if (spec == null) return false;
            string key = MoiZnachki.Save(id, name, bas, spec);
            if (key == null) return false;
            cfg.Icon = key; Znachki.Phase = 0; cfg.Save();
            Log.Write("icon builder: saved " + key + " \"" + name + "\" (base " + bas + "), set next to the clock");
            UpdateIcon();
            return true;
        }

        // settings from the window (everything the old tray menu had)
        public bool SetOption(string key, string val)
        {
            int n;
            switch (key)
            {
                case "notifyBattery": cfg.NotifyBattery = val == "1" || val == "true"; break;
                case "notifyLow": cfg.NotifyLow = val == "1" || val == "true"; break;
                case "low":
                    if (!int.TryParse(val, out n) || Array.IndexOf(new int[] { 10, 20, 30, 50 }, n) < 0) return false;
                    cfg.Low = n; foreach (StationRun r in runs) r.lowSent = false; break;
                case "autostart":
                case "autostartAnswer":   // the first-run question in the window
                    cfg.Autostart = val == "1" || val == "true"; cfg.AutostartAsked = true; Autostart.Set(cfg.Autostart); break;
                case "icon":
                    if (!Znachki.Exists(val)) return false;
                    cfg.Icon = val; Znachki.Phase = 0; break;
                case "topView":
                    if (Array.IndexOf(Config.TopViews, val) < 0) return false;
                    cfg.TopView = val; break;
                case "topHide": cfg.TopHide = Config.CleanTopHide(val); break;
                case "flowView":
                    if (Array.IndexOf(Config.FlowViews, val) < 0) return false;
                    cfg.FlowView = val; break;
                case "batteries":   // Venus A picture of the selected station: modules 1..6, 0 = auto from the capacity
                    if (!int.TryParse(val, out n) || n < 0 || n > Config.MaxBatteries || !cfg.HasStation) return false;
                    cfg.Batteries = n; break;
                case "iconEach":   // one tray icon per station
                    cfg.IconEach = val == "1" || val == "true"; cfg.Save(); SyncIcons(); break;
                default: return false;
            }
            cfg.Save();
            Log.Write("setting " + key + "=" + val);
            UpdateIcon();
            return true;
        }

        // the program window with the station data; the mode is asked once when it opens (if the last poll is old)
        public void OpenMain()
        {
            Ui.Open("main");
            StationRun s = Sel;
            if (s != null && s.mode == null && s.modeMiss < 2 && !s.polling && (DateTime.Now - s.pollAt).TotalSeconds >= 30) Poll(s);
        }

        // "Refresh" (window, flyout, menu) always answers: "Updating…" -> "Updated at …", or why not and what to do. Not more often than every 30 s.
        string noStRef = "";
        public bool RefreshNow() { return RefreshNow(Sel); }

        bool RefreshNow(StationRun s)
        {
            if (s == null || !runs.Contains(s)) { noStRef = Lang.T("w_a_ref_nost"); if (Vsplyvashka.IsOpen) Vsplyvashka.Update(View(null)); return false; }
            if (Rol.Pc) return PcRefresh(s);   // a PC: the laptop asks the station
            if (s.polling) { Ref(s, Lang.T("w_a_ref_busy"), false); return false; }
            double ago = (DateTime.Now - s.pollAt).TotalSeconds;
            int gap = Rol.Laptop ? Rol.ManualGap : 30;   // the laptop: 2 min after ANY pass (the old program's gap)
            if (ago < gap)
            {
                Ref(s, Lang.T("w_a_ref_recent").Replace("{0}", s.pollAt.ToString("HH:mm", CultureInfo.InvariantCulture)).Replace("{1}", ((int)Math.Ceiling(gap - ago)).ToString(CultureInfo.InvariantCulture)), false);
                return false;
            }
            s.manualPoll = true;
            Ref(s, Lang.T("w_a_ref_busy"), false);
            Poll(s);
            return true;
        }

        void Ref(StationRun s, string text, bool err)
        {
            s.refMsg = text; s.refErr = err; s.refAt = DateTime.Now;
            if (Vsplyvashka.IsOpen && (flyRun == s || flyRun == null)) Vsplyvashka.Update(View(s));
        }

        // the selected station; Venus C / E 2.0: never faster than 2 min
        int EffPoll() { StationRun s = Sel; return s != null ? s.EffPoll() : Config.SafePoll; }

        public static string PollText(int sec)
        {
            return sec >= 60 && sec % 60 == 0 ? Lang.F("w_poll_min", sec / 60) : Lang.F("w_poll_sec", sec);
        }

        // from the menu (2 min and more) or from the risk window (less than 2 min, only after "I take full responsibility") — for the selected station
        public bool SetPoll(int sec, bool accepted = false)
        {
            if (sec < Config.MinPoll || !cfg.HasStation) return false;
            if (sec < Config.SafePoll && !accepted) return false;
            if (sec < Config.SafePoll && Station.SharesCt(cfg.Name)) return false;   // Venus C / E 2.0: not faster than 2 min
            cfg.Poll = sec;
            cfg.Save();
            Log.Write("poll every " + sec + " s (" + cfg.Ip + ")" + (sec < Config.SafePoll ? " (below 2 min, accepted the risk)" : ""));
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
            RoleStop();
            Vsplyvashka.CloseAll();
            timer.Stop();
            tray.Visible = false;
            tray.Dispose();
            foreach (StationRun r in runs) if (r.icon != null) { r.icon.Visible = false; r.icon.Dispose(); r.icon = null; }
            Ui.Stop();
            ExitThread();
        }
    }
}
