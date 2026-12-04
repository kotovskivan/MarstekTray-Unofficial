// Marstek Tray (unofficial) — the app window: HTML page (embedded in the exe) in an Edge window without the address bar
// (--app, own profile), served by the tiny 127.0.0.1 server. Same way as our Heat / Unbound Soundtrack windows.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace MarstekTray
{
    static class Ui
    {
        // started by a click on the tray icon / the exe: let the Edge window come to the front
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern bool AllowSetForegroundWindow(int pid);

        static HttpServer srv;
        static Process win;
        static byte[] page, favicon;
        public static TrayApp App;
        public static string View = "search";   // what the window was opened for: search | find | about
        public static int ViewSeq;              // +1 on every Open: the open page follows the same menu item clicked again

        public static void Start(TrayApp app)
        {
            App = app;
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("index.html"))
            using (MemoryStream ms = new MemoryStream())
            {
                s.CopyTo(ms);
                page = ms.ToArray();
            }
            try
            {
                using (Icon ic = Icon.ExtractAssociatedIcon(Application.ExecutablePath))
                using (Bitmap b = ic.ToBitmap())
                using (MemoryStream ms = new MemoryStream())
                {
                    b.Save(ms, ImageFormat.Png);
                    favicon = ms.ToArray();
                }
            }
            catch { favicon = new byte[0]; }
            srv = new HttpServer(Handle);
            Thread t = new Thread(srv.Serve);
            t.IsBackground = true;
            t.Start();
            Log.Write("window server on 127.0.0.1:" + srv.Port);
        }

        public static bool IsOpen
        {
            get
            {
                try { return win != null && !win.HasExited; } catch { return false; }
            }
        }

        public static void Open(string view)
        {
            View = view;
            ViewSeq++;
            if (IsOpen) return;   // the page polls the state and switches by itself
            string url = "http://127.0.0.1:" + srv.Port + "/";
            string edge = EdgePath();
            if (edge != null)
            {
                try
                {
                    string prof = Path.Combine(Log.Dir, "edge");
                    NoTranslate(prof);
                    float scale = 1f;
                    using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) scale = g.DpiX / 96f;
                    Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                    int waW = (int)(wa.Width / scale), waH = (int)(wa.Height / scale);
                    int w = Math.Min(960, waW - 40), h = Math.Min(660, waH - 30);
                    int x = (int)(wa.Left / scale) + Math.Max(0, (waW - w) / 2), y = (int)(wa.Top / scale) + Math.Max(0, (waH - h) / 2);
                    ProcessStartInfo psi = new ProcessStartInfo(edge, "--app=" + url + " --user-data-dir=\"" + prof + "\" --no-first-run --no-default-browser-check" +
                        " --disable-features=Translate --window-size=" + w + "," + h + " --window-position=" + x + "," + y);
                    psi.UseShellExecute = false;
                    try { AllowSetForegroundWindow(-1); } catch { }
                    win = Process.Start(psi);
                    Log.Write("window: Edge " + w + "x" + h);
                    return;
                }
                catch (Exception e) { Log.Write("edge: " + e.Message); }
            }
            win = null;
            Log.Write("no Edge: opening the default browser");
            try { Process.Start(url); } catch (Exception e) { Log.Write("browser: " + e.Message); }
        }

        public static void Close()
        {
            try
            {
                if (IsOpen)
                {
                    ProcessStartInfo k = new ProcessStartInfo("taskkill", "/T /F /PID " + win.Id);
                    k.UseShellExecute = false;
                    k.CreateNoWindow = true;
                    using (Process p = Process.Start(k)) p.WaitForExit(5000);
                }
            }
            catch (Exception e) { Log.Write("close window: " + e.Message); }
            win = null;
        }

        public static void Stop()
        {
            Close();
            if (srv != null) srv.Stop();
        }

        // Edge: never offer "Translate this page" in our window (as in Heat: Preferences of our own profile)
        static void NoTranslate(string prof)
        {
            try
            {
                string f = Path.Combine(prof, "Default", "Preferences");
                System.Web.Script.Serialization.JavaScriptSerializer js = new System.Web.Script.Serialization.JavaScriptSerializer();
                js.MaxJsonLength = int.MaxValue;
                Dictionary<string, object> d = File.Exists(f) ? js.Deserialize<Dictionary<string, object>>(File.ReadAllText(f)) : new Dictionary<string, object>();
                if (d == null) return;
                object o;
                Dictionary<string, object> tr = d.TryGetValue("translate", out o) ? o as Dictionary<string, object> : null;
                if (tr == null) d["translate"] = tr = new Dictionary<string, object>();
                if (tr.TryGetValue("enabled", out o) && Equals(o, false)) return;
                tr["enabled"] = false;
                Directory.CreateDirectory(Path.GetDirectoryName(f));
                File.WriteAllText(f, js.Serialize(d), new UTF8Encoding(false));
            }
            catch (Exception e) { Log.Write("edge, translate setting: " + e.Message); }
        }

        static string EdgePath()
        {
            foreach (string p in new string[] {
                @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
                @"C:\Program Files\Microsoft\Edge\Application\msedge.exe",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Edge\Application\msedge.exe") })
                if (File.Exists(p)) return p;
            return null;
        }

        public const string BugForm = "https://forms.gle/iTHjGx9VbypUK4Lo8";

        // the icon for the settings tile: the same drawing code as the tray icon, drawn right at the tile size in device pixels
        // (48 CSS px x the screen scale), so it is sharp, not a 16 px icon stretched. The tray icon itself stays pixel-sharp at 16 / 20 / 24 px.
        static readonly Dictionary<string, byte[]> previews = new Dictionary<string, byte[]>();

        public static System.Drawing.Bitmap Preview(string key, int soc, bool light, int px)
        {
            px = Math.Max(32, Math.Min(144, px));
            return Znachki.Draw(key, soc, false, true, 20, false, px, light);
        }

        static void Handle(Req r, Resp s)
        {
            switch (r.Path)
            {
                case "/":
                case "/index.html":
                    // the page language from the start, or Edge offers to translate it
                    s.Bytes(200, "text/html; charset=utf-8", Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(page).Replace("<html lang=\"en\"", "<html lang=\"" + Lang.Current + "\"")));
                    return;
                case "/favicon.png":
                    s.Bytes(200, "image/png", favicon);
                    return;
                case "/api/state":
                    s.Json(App.UiState());
                    return;
                case "/api/icon":
                    {
                        // the icon preview for the settings — drawn by the same code as the real tray icon
                        string key = r.Q["key"] ?? "";
                        bool light = r.Q["light"] == "1";
                        int soc = 67; int.TryParse(r.Q["soc"] ?? "67", out soc);
                        // the tile size in device pixels (48 CSS px x the screen scale): drawn big and smooth, not a 16 px icon stretched
                        int px = 96; int.TryParse(r.Q["px"] ?? "96", out px);
                        string ck = key + "|" + light + "|" + px + "|" + soc;
                        byte[] png;
                        lock (previews)
                            if (!previews.TryGetValue(ck, out png))
                            {
                                using (System.Drawing.Bitmap bmp = Preview(key, soc, light, px))
                                using (MemoryStream ms = new MemoryStream())
                                {
                                    bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                                    png = ms.ToArray();
                                }
                                if (previews.Count > 200) previews.Clear();
                                previews[ck] = png;
                            }
                        s.Bytes(200, "image/png", png);
                        return;
                    }
            }
            if (r.Method != "POST") return;
            Dictionary<string, object> b = r.JsonBody();
            object v;
            switch (r.Path)
            {
                case "/api/lang":
                    App.UiCall(delegate { App.SetLang(b.TryGetValue("code", out v) ? Convert.ToString(v) : "auto"); });
                    s.Json(App.UiState());
                    return;
                case "/api/research":
                    App.UiCall(delegate { App.Research(); });
                    s.Json(App.UiState());
                    return;
                case "/api/use":
                    {
                        string ip = b.TryGetValue("ip", out v) ? Convert.ToString(v) : "";
                        App.UiCall(delegate { App.UseChoice(ip); });
                        s.Json(App.UiState());
                        return;
                    }
                case "/api/connect":
                    {
                        bool add = b.TryGetValue("add", out v) && v is bool && (bool)v;   // from the "Add station" screen
                        s.Json(App.ConnectManual(b.TryGetValue("ip", out v) ? Convert.ToString(v) : "", add));   // probe runs on this request thread
                        return;
                    }
                // several stations (03.12): choose / rename / remove / search for new / add a found one
                case "/api/station/select":
                case "/api/station/rename":
                case "/api/station/remove":
                    {
                        int id = 0;
                        if (b.TryGetValue("id", out v)) int.TryParse(Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture), out id);
                        string name = b.TryGetValue("name", out v) ? Convert.ToString(v) : "";
                        string path = r.Path;
                        bool ok = false;
                        App.UiCall(delegate
                        {
                            if (path == "/api/station/select") ok = App.SelectStation(id);
                            else if (path == "/api/station/rename") ok = App.RenameStation(id, name);
                            else ok = App.RemoveStation(id);
                        });
                        Dictionary<string, object> st = App.UiState();
                        st["ok"] = ok;
                        s.Json(st);
                        return;
                    }
                case "/api/station/find":
                    App.UiCall(delegate { App.FindNew(); });
                    s.Json(App.UiState());
                    return;
                case "/api/station/add":
                    {
                        string ip = b.TryGetValue("ip", out v) ? Convert.ToString(v) : "";
                        App.UiCall(delegate { App.AddChoice(ip); });
                        s.Json(App.UiState());
                        return;
                    }
                case "/api/closing":
                    s.Json(new Dictionary<string, object>());
                    return;
                case "/api/sborka":
                    {
                        // the icon builder preview: exactly what the tray will draw (Sborka.cs) — the window swaps its own preview for these
                        Dictionary<string, object> spec = b.TryGetValue("spec", out v) ? v as Dictionary<string, object> : null;
                        int low = 20;
                        if (b.TryGetValue("low", out v)) int.TryParse(Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture), out low);
                        List<object> png = new List<object>();
                        if (spec != null && b.TryGetValue("items", out v) && v is System.Collections.IEnumerable)
                            foreach (object o in (System.Collections.IEnumerable)v)
                            {
                                Dictionary<string, object> it = o as Dictionary<string, object>;
                                if (it == null || png.Count >= 24) break;
                                object x;
                                int n = 16, soc = 67, phase = 0;
                                if (it.TryGetValue("n", out x)) int.TryParse(Convert.ToString(x, System.Globalization.CultureInfo.InvariantCulture), out n);
                                if (it.TryGetValue("soc", out x)) int.TryParse(Convert.ToString(x, System.Globalization.CultureInfo.InvariantCulture), out soc);
                                if (it.TryGetValue("phase", out x)) int.TryParse(Convert.ToString(x, System.Globalization.CultureInfo.InvariantCulture), out phase);
                                string st = it.TryGetValue("st", out x) ? Convert.ToString(x) : "dis";
                                bool light = it.TryGetValue("light", out x) && x is bool && (bool)x;
                                n = Math.Max(16, Math.Min(64, n));
                                using (System.Drawing.Bitmap bm = Sborka.Draw(spec, st == "off" ? (int?)null : soc, st == "chg", st == "dis", low, st == "off", n, light, phase))
                                using (MemoryStream ms = new MemoryStream())
                                {
                                    bm.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                                    png.Add("data:image/png;base64," + Convert.ToBase64String(ms.ToArray()));
                                }
                            }
                        Dictionary<string, object> res = new Dictionary<string, object>();
                        res["png"] = png;
                        s.Json(res);
                        return;
                    }
                case "/api/mine":
                    {
                        bool ok = false;
                        App.UiCall(delegate { ok = App.SaveMine(b); });
                        lock (previews) previews.Clear();
                        Dictionary<string, object> st = App.UiState();
                        st["ok"] = ok;
                        s.Json(st);
                        return;
                    }
                case "/api/set":
                    {
                        string key = b.TryGetValue("key", out v) ? Convert.ToString(v) : "";
                        object raw = b.TryGetValue("value", out v) ? v : null;
                        string val = raw is bool ? ((bool)raw ? "1" : "0") : Convert.ToString(raw, System.Globalization.CultureInfo.InvariantCulture);
                        bool ok = false;
                        App.UiCall(delegate { ok = App.SetOption(key, val); });
                        Dictionary<string, object> st = App.UiState();
                        st["ok"] = ok;
                        s.Json(st);
                        return;
                    }
                case "/api/bug":
                    // the bug report form (Google Forms, opens without sign-in) in the default browser; the address is fixed here, not taken from the page
                    try { Process.Start(BugForm); } catch { }
                    s.Json(new Dictionary<string, object>());
                    return;
                case "/api/log":
                    try { Process.Start("explorer.exe", "\"" + Log.Dir + "\""); } catch { }
                    s.Json(new Dictionary<string, object>());
                    return;
                case "/api/poll":
                    {
                        int sec = 0;
                        bool acc = b.TryGetValue("accept", out v) && v is bool && (bool)v;
                        if (b.TryGetValue("sec", out v)) int.TryParse(Convert.ToString(v), out sec);
                        bool ok = false;
                        App.UiCall(delegate { ok = App.SetPoll(sec, acc); });
                        Dictionary<string, object> st = App.UiState();
                        st["ok"] = ok;
                        s.Json(st);
                        return;
                    }
                case "/api/refresh":
                    {
                        bool ok = false;
                        App.UiCall(delegate { ok = App.RefreshNow(); });
                        Dictionary<string, object> st = App.UiState();
                        st["ok"] = ok;
                        s.Json(st);
                        return;
                    }
                case "/api/ble":
                    Dictionary<string, object> no = new Dictionary<string, object>();
                    no["ok"] = false;
                    no["text"] = "";
                    s.Json(no);
                    return;
            }
        }
    }
}
