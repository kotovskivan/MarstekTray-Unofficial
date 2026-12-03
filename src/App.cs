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
#elif PROBA
        // test build next to the installed program: real search and station, own settings in %TEMP%\MarstekTray-demo, no autostart / shortcut
        const string Id = "Local\\MarstekTrayUnofficialProba";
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

    class TrayApp : ApplicationContext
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
        // a lone 0 % right after a higher charge: firmwares send it now and then (aiomarstek keeps the old value until 0 repeats)
        bool zeroOnce;
        // rare extra reads: PV inputs (Venus A / D, not more than every ~2 min), battery details (firmware 150+, every 5 min), firmware once
        List<PvInput> pvInputs;
        DateTime pvAt = DateTime.MinValue, pvGot = DateTime.MinValue;
        BatInfo batInfo;
        DateTime batAt = DateTime.MinValue;
        bool verAsked;

        public TrayApp(bool fromAutostart)
        {
            silent = fromAutostart;
            cfg = Config.Load();
            Lang.Set(cfg.Lang);
            ui = new Control();
            ui.CreateControl();
            IntPtr force = ui.Handle;

            tray = new NotifyIcon();
            tray.Icon = Icons.Make(cfg.Icon, null, false, false, cfg.Low, true);
            tray.Text = "Marstek: " + Lang.T("searching");
            // own Windows 11 popups (Vsplyvashka.cs): left click = the flyout, right click = the menu
            tray.MouseClick += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) LeftClick(); else if (e.Button == MouseButtons.Right) RightClick(); };
            // the taskbar turned light / dark: the icon follows
            Microsoft.Win32.SystemEvents.UserPreferenceChanged += delegate { Post(UpdateIcon); };
            tray.Visible = true;

            if (!cfg.Existed) cfg.Save();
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
            if (cfg.HasStation) { if ((DateTime.Now - pollAt).TotalSeconds >= EffPoll() - 1) Poll(); }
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
            int ver = cfg.Ver;
            string name = cfg.Name;
            bool wantVer = ver == 0 && !verAsked;
            if (wantVer) verAsked = true;
            bool wantPv = Station.HasPvInputs(cfg.Name) && (DateTime.Now - pvAt).TotalSeconds >= 110;
            if (wantPv) pvAt = DateTime.Now;
            bool wantBat = (DateTime.Now - batAt).TotalMinutes >= 5;
            ThreadPool.QueueUserWorkItem(delegate
            {
                // one request at a time, 1.5 s of silence between them (Station.Ask)
                Reading r = Station.Read(ip, port, Station.BatVer(name, ver));
                int newVer = r.Ok && wantVer ? Station.Firmware(ip, port) : 0;
                int v = ver > 0 ? ver : newVer;
                if (r.Ok && wantMode) r.Mode = Station.Mode(ip, port);
                List<PvInput> pv = r.Ok && wantPv ? Station.Solar(ip, port) : null;
                BatInfo bi = r.Ok && wantBat && Station.BatVer(name, v) > 0 ? Station.Battery(ip, port, v) : null;
                Post(delegate
                {
                    polling = false;
                    if (r.Mode != null) mode = r.Mode;
                    if (newVer > 0 && cfg.HasStation && cfg.Ip == ip) { cfg.Ver = newVer; cfg.Save(); Log.Write("firmware " + newVer); }
                    if (pv != null) { pvInputs = pv; pvGot = DateTime.Now; }
                    if (r.Ok && wantBat && Station.BatVer(name, v) > 0) batAt = DateTime.Now;
                    if (bi != null) batInfo = bi;
                    OnReading(r);
                });
            });
        }

        void OnReading(Reading r)
        {
            if (manualPoll)
            {
                manualPoll = false;
                refMsg = r.Ok ? Lang.T("w_a_ref_ok").Replace("{0}", DateTime.Now.ToString("HH:mm", CultureInfo.InvariantCulture)) : Lang.T("w_a_ref_fail");
                refErr = !r.Ok; refAt = DateTime.Now;
            }
            if (r.Ok)
            {
                if (r.Soc == 0 && last != null && last.Soc >= 10 && !zeroOnce)
                {
                    zeroOnce = true;
                    Log.Write("0 % right after " + last.Soc + " %: kept the old value until 0 repeats");
                    r.Soc = last.Soc;
                }
                else if (r.Soc != 0) zeroOnce = false;
                // Venus A v148 sends pv_power 0 always: the sum of the PV inputs instead (when they are fresh)
                double pvSum = PvSum();
                if ((r.Solar ?? 0) <= 0 && pvSum > 0) r.Solar = pvSum;
                if (fails >= 3) Log.Write("station answers again: " + cfg.Ip);
                fails = 0;
                last = r;
                Track(r.Soc);
                Flow(r);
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
                        if (hit.Ver > 0) cfg.Ver = hit.Ver;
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
            cfg.Ver = d.Ver;
            cfg.Save();
            Log.Write("station: " + d + " mac=" + d.Mac + " fw=" + d.Ver);
            pvInputs = null; batInfo = null; verAsked = false; zeroOnce = false;
            pvAt = batAt = DateTime.MinValue;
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
            d["lightTaskbar"] = Znachki.LightTaskbar();
            List<object> icons = new List<object>();
            foreach (string k in Znachki.Keys) icons.Add(Pair(k, Znachki.Name(k, Lang.Current)));
            d["icons"] = icons;
            d["pollText"] = PollText(EffPoll());
            d["ctShared"] = cfg.HasStation && Station.SharesCt(cfg.Name);
            if (cfg.HasStation)
            {
                Dictionary<string, object> s = new Dictionary<string, object>();
                s["model"] = Device.Pretty(cfg.Name);
                s["modelKey"] = Stancii.KeyFor(cfg.Name);
                s["ip"] = cfg.Port == Station.DefaultPort ? cfg.Ip : cfg.Ip + ":" + cfg.Port;
                s["soc"] = last != null ? (object)last.Soc : null;
                s["pct"] = last != null ? Lang.Pct(last.Soc) : "";
                s["status"] = last != null ? Trend() : "";
                s["trend"] = last != null ? TrendCode() : "";
                s["online"] = !Offline;
                s["updated"] = last != null ? last.At.ToString("HH:mm", CultureInfo.InvariantCulture) : "";
                s["grid"] = last != null ? (object)last.Grid : null;
                s["gridIn"] = GridIn();
                s["eta"] = Eta();
                s["backup"] = last != null ? (object)last.Backup : null;
                s["solar"] = last != null ? (object)last.Solar : null;
                s["battery"] = last != null ? (object)last.Battery : null;
                double? capWh = CapWh();
                s["cap"] = capWh.HasValue ? (object)Math.Round(capWh.Value / 1000.0, 2) : null;
                double? leftWh = LeftWh();
                s["left"] = leftWh.HasValue ? (object)Math.Round(leftWh.Value / 1000.0, 2) : null;
                s["fw"] = cfg.Ver > 0 ? (object)cfg.Ver : null;
                s["fwOld"] = cfg.Ver > 0 && cfg.Ver < Station.MinGoodVer(cfg.Name);
                s["temp"] = batInfo != null && batInfo.Temp.HasValue && (DateTime.Now - batInfo.At).TotalMinutes < 20 ? (object)Math.Round(batInfo.Temp.Value, 1) : null;
                s["energy"] = Energy();
                s["pv"] = PvList();
                s["mode"] = mode;
                s["canRefresh"] = !polling && (DateTime.Now - pollAt).TotalSeconds >= 30;
                s["refMsg"] = RefNow;
                s["refErr"] = refErr;
                d["station"] = s;
            }
            else d["station"] = null;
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
            cfg.Ver = 0;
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

        // what the powers say right now. Venus A sends no bat_power; ongrid_power is the inverter's grid side:
        // minus = it takes power from the grid into the battery (Vanya's Venus A 02.12 22:13: -1210 W = "battery 1.21 kW charging" in the Marstek app,
        // grid 1.44 kW = 1210 + 234 W of the backup outlet), plus = the battery gives power out to the grid side.
        // 0 W: the grid passes through to the backup outlet, OR (grid down) the battery feeds the outlet — only the charge going down tells which.
        string FlowCode()
        {
            if (last == null) return "";
            double g = last.Grid ?? 0, s = last.Solar ?? 0, b = last.Backup ?? 0;
            if (g < -5) return "charging";
            if (g > 5) return "discharging";
            if (s > b + 10) return "charging";
            return "";
        }

        // ---------- time to full / to empty: the power into the battery, averaged over the last 10 minutes ----------
        readonly List<KeyValuePair<DateTime, double>> flowLog = new List<KeyValuePair<DateTime, double>>();

        // W into the battery (+ charging, - discharging). Venus A sends no bat_power: the inverter's grid side (minus = from the grid into the battery)
        // plus the sun; at 0 W on the inverter the battery feeds the backup socket only when the charge is going down.
        void Flow(Reading r)
        {
            double g = r.Grid ?? 0, b = r.Backup ?? 0, s = r.Solar ?? 0, p;
            if (g < -5 || g > 5) p = -g + s;
            else p = TrendCode() == "discharging" ? s - b : s;
            DateTime now = DateTime.Now;
            flowLog.Add(new KeyValuePair<DateTime, double>(now, p));
            flowLog.RemoveAll(delegate(KeyValuePair<DateTime, double> x) { return (now - x.Key).TotalMinutes > 10.5; });
        }

        // «до повної ≈ 1 год 05 хв» / «вистачить на ≈ 7 год 40 хв» / «майже повна» / «майже порожня» / ""
        // Idea from taurgis/has-marstek-local-api (idea only, own code): stop at the discharge floor (DOD 88 % -> 12 %; Rev 3.1.2 can not read DOD, so 88 % by default),
        // conversion loss 0.93, own use of the station ~20 W. Rough by nature (up to ~12 % off at 100 W), hence the sign of approximation.
        const double FloorPct = 12, Eff = 0.93, SelfW = 20;
        string Eta()
        {
            double? capWh = CapWh();
            if (last == null || !capWh.HasValue || flowLog.Count == 0 || Offline) return "";
            double avg = 0;
            foreach (KeyValuePair<DateTime, double> x in flowLog) avg += x.Value;
            avg /= flowLog.Count;
            string tc = TrendCode();
            double cap = capWh.Value;
            if (tc == "charging" && avg > 20)
            {
                if (last.Soc >= 98) return Lang.T("w_a_almost");
                double into = avg * Eff - SelfW;   // W that really goes into the cells
                if (into < 10) return "";
                return Lang.T("w_a_eta_full").Replace("{0}", Dur(cap * (100 - last.Soc) / 100.0 / into));
            }
            if (tc == "discharging" && avg < -20)
            {
                if (last.Soc <= FloorPct + 1) return Lang.T("w_t5_empty_soon");
                double drain = -avg / Eff + SelfW;  // W taken from the cells
                return Lang.T("w_a_eta_empty").Replace("{0}", Dur(cap * (last.Soc - FloorPct) / 100.0 / drain));
            }
            return "";
        }

        // total capacity: ES.GetStatus bat_cap, else Bat.GetStatus rated_capacity
        double? CapWh()
        {
            if (last != null && last.CapWh.HasValue && last.CapWh.Value > 0) return last.CapWh;
            if (batInfo != null && batInfo.RatedWh.HasValue && batInfo.RatedWh.Value > 0) return batInfo.RatedWh;
            return null;
        }

        // energy left: Bat.GetStatus bat_capacity when it fits the charge (some firmwares send it in 10 Wh steps -> x10), else capacity x charge
        double? LeftWh()
        {
            double? cap = CapWh();
            if (last == null || !cap.HasValue) return null;
            double expect = cap.Value * last.Soc / 100.0;
            if (batInfo != null && batInfo.RemainWh.HasValue && (DateTime.Now - batInfo.At).TotalMinutes < 20 && expect > 100)
            {
                double rw = batInfo.RemainWh.Value;
                if (Math.Abs(rw - expect) <= expect * 0.25) return rw;
                if (Math.Abs(rw * 10 - expect) <= expect * 0.25) return rw * 10;
            }
            return expect;
        }

        // counters since the station started counting, kWh; only the ones the station really fills (0 = not counted on this firmware)
        List<object> Energy()
        {
            List<object> l = new List<object>();
            if (last == null) return l;
            AddKwh(l, "w_t5_grid_in", last.GridInKwh);
            AddKwh(l, "w_t5_grid_out", last.GridOutKwh);
            AddKwh(l, "w_t5_pv_total", last.PvKwh);
            AddKwh(l, "w_t5_load_total", last.LoadKwh);
            return l;
        }

        static void AddKwh(List<object> l, string key, double? kwh)
        {
            if (!kwh.HasValue || kwh.Value <= 0) return;
            Dictionary<string, object> d = new Dictionary<string, object>();
            d["k"] = Lang.T(key);
            d["v"] = Math.Round(kwh.Value, kwh.Value < 100 ? 1 : 0);
            l.Add(d);
        }

        // PV inputs with power right now (fresh: last 6 min); empty when nothing is on the inputs
        List<object> PvList()
        {
            List<object> l = new List<object>();
            if (pvInputs == null || (DateTime.Now - pvGot).TotalMinutes > 6) return l;
            foreach (PvInput p in pvInputs)
            {
                if (p.Power < 1) continue;
                Dictionary<string, object> d = new Dictionary<string, object>();
                d["n"] = p.N; d["w"] = Math.Round(p.Power); d["v"] = Math.Round(p.Volt, 1); d["a"] = Math.Round(p.Amp, 1);
                l.Add(d);
            }
            return l;
        }

        double PvSum()
        {
            if (pvInputs == null || (DateTime.Now - pvGot).TotalMinutes > 6) return 0;
            double sum = 0;
            foreach (PvInput p in pvInputs) sum += p.Power;
            return sum;
        }

        static string Dur(double hours)
        {
            int min = (int)Math.Round(hours * 60 / 5.0) * 5;
            if (min < 5) min = 5;
            if (min >= 100 * 60) return "99+ " + Lang.T("w_a_hm").Split(' ')[1];
            if (min < 60) return Lang.T("w_a_min").Replace("{0}", min.ToString(CultureInfo.InvariantCulture));
            return Lang.T("w_a_hm").Replace("{0}", (min / 60).ToString(CultureInfo.InvariantCulture)).Replace("{1}", (min % 60).ToString("00", CultureInfo.InvariantCulture));
        }

        // from the grid right now, W (minus = out to the grid): the inverter's grid side + the backup outlet when the grid feeds it
        double? GridIn()
        {
            if (last == null || !last.Grid.HasValue) return null;
            double g = last.Grid.Value, b = last.Backup ?? 0;
            if (g < -5) return -g + b;
            if (g > 5) return -g;
            return TrendCode() == "discharging" ? 0 : b;
        }

        // "full" / "charging" / "discharging" / "": the powers first (right now), then the charge going up / down in the last 30 minutes
        string TrendCode()
        {
            if (last == null) return "";
            if (last.Soc >= 100) return "full";
            string f = FlowCode();
            if (f != "") return f;
            if (dir != 0 && (DateTime.Now - dirAt).TotalMinutes < 30) return dir > 0 ? "charging" : "discharging";
            return "";
        }

        string Trend()
        {
            string c = TrendCode();
            return c == "" ? "" : Lang.T(c);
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
            string tc = TrendCode();
            tray.Icon = Icons.Make(cfg.Icon, soc, tc == "charging", tc == "discharging", cfg.Low, soc == null);
            if (old != null) old.Dispose();
            if (Vsplyvashka.IsOpen) Vsplyvashka.Update(View());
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
            Vsplyvashka.Flyout(View(), delegate { RefreshNow(); }, delegate { if (cfg.HasStation) OpenMain(); else Search(true); }, delegate { Ui.Open("settings"); });
        }

        void RightClick()
        {
            Vsplyvashka.Menu(View(), delegate { if (cfg.HasStation) OpenMain(); else Search(true); }, delegate { RefreshNow(); LeftClick(); }, delegate { Search(true); },
                delegate { Ui.Open("settings"); }, delegate { Exit(); });
        }

        // what the popups show, in the current language (the same words as the window)
        TrayView View()
        {
            TrayView v = new TrayView();
            v.HasStation = cfg.HasStation;
            v.Online = cfg.HasStation && !Offline;
            v.Title = cfg.HasStation ? Device.Pretty(cfg.Name) : "Marstek Tray";
            v.ModelKey = Stancii.KeyFor(cfg.Name);
            if (!cfg.HasStation) v.Status = Cap(searching ? Lang.T("searching") : Lang.T("notfound_tip"));
            else if (last == null) v.Status = Cap(fails > 0 ? Lang.T("offline") : Lang.T("searching"));
            else v.Status = Cap(v.Online ? Lang.T("w_d_online") : Lang.T("offline")) + " · " + Lang.T("w_a_upd").Replace("{0}", last.At.ToString("HH:mm", CultureInfo.InvariantCulture));
            if (last != null && v.Online)
            {
                v.Soc = last.Soc;
                v.Grid = last.Grid ?? 0; v.Backup = last.Backup ?? 0; v.Solar = last.Solar ?? 0;
                v.Trend = TrendCode();
                FillState(v);
                v.Eta = Eta();
            }
            v.CanRefresh = true;   // always answers (RefreshNow says why not)
            if (RefNow.Length > 0) { v.Status = RefNow; v.StatusErr = refErr; }
            Texts(v);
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
            v.Eta = Lang.T("w_a_eta_empty").Replace("{0}", Dur(4160 * 0.67 / 218));
            v.Status = Cap(Lang.T("w_d_online")) + " · " + Lang.T("w_a_upd").Replace("{0}", "20:28");
            FillState(v); Texts(v);
            return v;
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
                    cfg.Low = n; lowSent = false; break;
                case "autostart":
                case "autostartAnswer":   // the first-run question in the window
                    cfg.Autostart = val == "1" || val == "true"; cfg.AutostartAsked = true; Autostart.Set(cfg.Autostart); break;
                case "icon":
                    if (Array.IndexOf(Znachki.Keys, val) < 0) return false;
                    cfg.Icon = val; break;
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
            if (cfg.HasStation && mode == null && !polling && (DateTime.Now - pollAt).TotalSeconds >= 30) Poll();
        }

        // "Refresh" (window, flyout, menu) always answers: "Updating…" -> "Updated at …", or why not and what to do. Not more often than every 30 s.
        string refMsg = "";
        bool refErr, manualPoll;
        DateTime refAt = DateTime.MinValue;

        public bool RefreshNow()
        {
            if (!cfg.HasStation) { Ref(Lang.T("w_a_ref_nost"), true); return false; }
            if (polling) { Ref(Lang.T("w_a_ref_busy"), false); return false; }
            double ago = (DateTime.Now - pollAt).TotalSeconds;
            if (ago < 30)
            {
                Ref(Lang.T("w_a_ref_recent").Replace("{0}", pollAt.ToString("HH:mm", CultureInfo.InvariantCulture)).Replace("{1}", ((int)Math.Ceiling(30 - ago)).ToString(CultureInfo.InvariantCulture)), false);
                return false;
            }
            manualPoll = true;
            Ref(Lang.T("w_a_ref_busy"), false);
            Poll();
            return true;
        }

        void Ref(string text, bool err)
        {
            refMsg = text; refErr = err; refAt = DateTime.Now;
            if (Vsplyvashka.IsOpen) Vsplyvashka.Update(View());
        }

        string RefNow { get { return (DateTime.Now - refAt).TotalSeconds < 12 ? refMsg : ""; } }

        // Venus C / E 2.0: never faster than 2 min, even if settings.ini says so (saved before, or another station)
        int EffPoll() { return cfg.HasStation && Station.SharesCt(cfg.Name) && cfg.Poll < Config.SafePoll ? Config.SafePoll : cfg.Poll; }

        public static string PollText(int sec)
        {
            return sec >= 60 && sec % 60 == 0 ? Lang.F("w_poll_min", sec / 60) : Lang.F("w_poll_sec", sec);
        }

        // from the menu (2 min and more) or from the risk window (less than 2 min, only after "I take full responsibility")
        public bool SetPoll(int sec, bool accepted = false)
        {
            if (sec < Config.MinPoll) return false;
            if (sec < Config.SafePoll && !accepted) return false;
            if (sec < Config.SafePoll && cfg.HasStation && Station.SharesCt(cfg.Name)) return false;   // Venus C / E 2.0: not faster than 2 min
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
            Vsplyvashka.CloseAll();
            timer.Stop();
            tray.Visible = false;
            tray.Dispose();
            Ui.Stop();
            ExitThread();
        }
    }
}
