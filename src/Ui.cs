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
                    int w = Math.Min(840, waW - 40), h = Math.Min(620, waH - 30);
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
                    s.Json(App.ConnectManual(b.TryGetValue("ip", out v) ? Convert.ToString(v) : ""));   // probe runs on this request thread
                    return;
                case "/api/closing":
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
