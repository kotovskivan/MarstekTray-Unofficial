// Marstek Tray (unofficial) — settings, log, autostart (HKCU Run, no admin), tray icon drawing.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace MarstekTray
{
    class Config
    {
        public string Ip = "", Mac = "", Name = "", Lang = "auto";
        public int Port = Station.DefaultPort, Low = 20;
        public int Ver;   // station firmware ("ver" of Marstek.GetDevice); 0 = not known yet
        // how often the station is asked, seconds. Default 2 min (tested on the author's own Venus A: 0 s hung the station, 2 min is fine)
        public const int SafePoll = 120, MinPoll = 10;
        public int Poll = SafePoll;
        public bool NotifyLow = true, NotifyBattery = true, Autostart = true;
        public string Icon = "digits";   // the tray icon style (Znachki.Keys)
        public bool Existed;
        public bool AutostartAsked;   // the first-run question «Start with Windows?» answered (an install from before it: counts as answered)

        public static string Dir
        {
#if DEMO || PROBA
            get { return Path.Combine(Path.GetTempPath(), "MarstekTray-demo"); }
#else
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MarstekTray"); }
#endif
        }

        static string FilePath
        {
            get { return Path.Combine(Dir, "settings.ini"); }
        }

        public bool HasStation
        {
            get { return Ip.Length > 0; }
        }

        public static Config Load()
        {
            Config c = new Config();
            try
            {
                if (!File.Exists(FilePath)) return c;
                c.Existed = true;
                c.AutostartAsked = true;   // settings from an earlier run: autostart is already set up, do not ask
                foreach (string raw in File.ReadAllLines(FilePath, Encoding.UTF8))
                {
                    int eq = raw.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = raw.Substring(0, eq).Trim(), v = raw.Substring(eq + 1).Trim();
                    int n;
                    switch (k)
                    {
                        case "ip": c.Ip = v; break;
                        case "port": if (int.TryParse(v, out n) && n > 0 && n < 65536) c.Port = n; break;
                        case "mac": c.Mac = v; break;
                        case "ver": if (int.TryParse(v, out n) && n > 0) c.Ver = n; break;
                        case "name": c.Name = v; break;
                        case "lang": c.Lang = v; break;
                        case "low": if (int.TryParse(v, out n) && n > 0 && n < 100) c.Low = n; break;
                        case "poll": if (int.TryParse(v, out n) && n >= MinPoll && n <= 24 * 3600) c.Poll = n; break;
                        case "notify_low": c.NotifyLow = v != "0"; break;
                        case "notify_battery": c.NotifyBattery = v != "0"; break;
                        case "autostart": c.Autostart = v != "0"; break;
                        case "autostart_asked": c.AutostartAsked = v != "0"; break;
                        case "icon": if (Array.IndexOf(Znachki.Keys, v) >= 0) c.Icon = v; break;
                    }
                }
            }
            catch (Exception e) { Log.Write("settings read: " + e.Message); }
            return c;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                string[] lines = {
                    "# Marstek Tray (unofficial) settings",
                    "ip=" + Ip, "port=" + Port, "mac=" + Mac, "ver=" + Ver, "name=" + Name, "lang=" + Lang, "low=" + Low, "poll=" + Poll,
                    "notify_low=" + (NotifyLow ? 1 : 0), "notify_battery=" + (NotifyBattery ? 1 : 0), "autostart=" + (Autostart ? 1 : 0), "autostart_asked=" + (AutostartAsked ? 1 : 0), "icon=" + Icon
                };
                File.WriteAllLines(FilePath, lines, new UTF8Encoding(false));
                Existed = true;
            }
            catch (Exception e) { Log.Write("settings write: " + e.Message); }
        }
    }

    static class Log
    {
        static readonly object gate = new object();

        public static string Dir
        {
#if DEMO || PROBA
            get { return Path.Combine(Path.GetTempPath(), "MarstekTray-demo"); }
#else
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MarstekTray"); }
#endif
        }

        public static void Write(string s)
        {
            lock (gate)
            {
                try
                {
                    Directory.CreateDirectory(Dir);
                    string f = Path.Combine(Dir, "log.txt");
                    if (File.Exists(f) && new FileInfo(f).Length > 256 * 1024)
                    {
                        string old = Path.Combine(Dir, "log.old.txt");
                        if (File.Exists(old)) File.Delete(old);
                        File.Move(f, old);
                    }
                    File.AppendAllText(f, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "  " + s + "\r\n", new UTF8Encoding(false));
                }
                catch { }
            }
        }
    }

    static class Autostart
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public const string ValueName = "Marstek Tray (unofficial)";

        static string Command
        {
            get { return "\"" + Application.ExecutablePath + "\" --autostart"; }
        }

        public static void Set(bool on)
        {
#if DEMO || PROBA
            if (on || !on) return;
#endif
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (on)
                    {
                        if (!string.Equals(k.GetValue(ValueName) as string, Command, StringComparison.OrdinalIgnoreCase))
                        {
                            k.SetValue(ValueName, Command);
                            Log.Write("autostart on: " + Command);
                        }
                    }
                    else if (k.GetValue(ValueName) != null)
                    {
                        k.DeleteValue(ValueName, false);
                        Log.Write("autostart off");
                    }
                }
            }
            catch (Exception e) { Log.Write("autostart: " + e.Message); }
        }

        public static bool IsOn()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey))
                    return k != null && k.GetValue(ValueName) != null;
            }
            catch { return false; }
        }
    }

    static class Icons
    {
        static readonly Color Back = Color.FromArgb(255, 38, 40, 44);
        static readonly Color Green = Color.FromArgb(255, 40, 170, 75);
        static readonly Color Yellow = Color.FromArgb(255, 215, 160, 0);
        static readonly Color Red = Color.FromArgb(255, 215, 50, 45);
        static readonly Color Grey = Color.FromArgb(255, 120, 122, 128);

        public static int TraySize
        {
            get { int s = SystemInformation.SmallIconSize.Width; return s < 16 ? 16 : s; }
        }

        static Color Level(int soc, int low)
        {
            return soc <= low ? Red : soc < 50 ? Yellow : Green;
        }

        // soc == null: grey icon with "?" (no station / no answer)
        public static Bitmap Draw(int? soc, int low, int size)
        {
            Bitmap b = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(b))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                float r = Math.Max(2f, size / 5f);
                RectangleF box = new RectangleF(0.5f, 0.5f, size - 1f, size - 1f);
                using (GraphicsPath shape = Rounded(box, r))
                {
                    using (SolidBrush bg = new SolidBrush(soc.HasValue ? Back : Grey)) g.FillPath(bg, shape);
                    if (soc.HasValue && soc.Value > 0)
                    {
                        // low charge: the whole icon turns red, otherwise filled from the bottom like a gauge
                        float h = soc.Value <= low ? size : (size - 1f) * Math.Max(soc.Value, 8) / 100f;
                        g.SetClip(shape);
                        using (SolidBrush lv = new SolidBrush(Level(soc.Value, low)))
                            g.FillRectangle(lv, 0, size - h - 0.5f, size, h + 1);
                        g.ResetClip();
                    }
                }
                string text = soc.HasValue ? soc.Value.ToString(CultureInfo.InvariantCulture) : "?";
                DrawText(g, text, size);
            }
            return b;
        }

        static void DrawText(Graphics g, string text, int size)
        {
            FontFamily ff;
            try { ff = new FontFamily("Segoe UI"); } catch { ff = FontFamily.GenericSansSerif; }
            float maxW = text.Length >= 3 ? size * 1.02f : size * 0.92f, maxH = size * 0.74f;
            float em = size * 0.95f;
            GraphicsPath p = null;
            RectangleF bb = RectangleF.Empty;
            for (int i = 0; i < 40; i++)
            {
                if (p != null) p.Dispose();
                p = new GraphicsPath();
                using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
                    p.AddString(text, ff, (int)FontStyle.Bold, em, PointF.Empty, sf);
                bb = p.GetBounds();
                if (bb.Width <= maxW && bb.Height <= maxH) break;
                em *= 0.94f;
            }
            using (Matrix m = new Matrix())
            {
                m.Translate((size - bb.Width) / 2f - bb.X, (size - bb.Height) / 2f - bb.Y);
                p.Transform(m);
            }
            float pw = Math.Max(1.6f, size / 8f);
            using (Pen outline = new Pen(Color.FromArgb(200, 0, 0, 0), pw))
            {
                outline.LineJoin = LineJoin.Round;
                g.DrawPath(outline, p);
            }
            g.FillPath(Brushes.White, p);
            p.Dispose();
            ff.Dispose();
        }

        static GraphicsPath Rounded(RectangleF r, float rad)
        {
            GraphicsPath p = new GraphicsPath();
            float d = rad * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        // the chosen style (settings: Значок), like the taskbar (light / dark)
        public static Icon Make(string key, int? soc, bool charging, bool discharging, int low, bool offline)
        {
            using (Bitmap b = Znachki.Draw(key, soc, charging, discharging, low, offline, TraySize, Znachki.LightTaskbar()))
                return ToIcon(b);
        }

        public static Icon Make(int? soc, int low)
        {
            using (Bitmap b = Draw(soc, low, TraySize))
                return ToIcon(b);
        }

        // 32-bit ICO in memory (no GDI handles to free)
        public static Icon ToIcon(Bitmap b)
        {
            int w = b.Width, h = b.Height;
            int maskRow = ((w + 31) / 32) * 4;
            int img = 40 + w * h * 4 + maskRow * h;
            MemoryStream ms = new MemoryStream();
            BinaryWriter bw = new BinaryWriter(ms);
            bw.Write((short)0); bw.Write((short)1); bw.Write((short)1);
            bw.Write((byte)(w >= 256 ? 0 : w)); bw.Write((byte)(h >= 256 ? 0 : h)); bw.Write((byte)0); bw.Write((byte)0);
            bw.Write((short)1); bw.Write((short)32); bw.Write(img); bw.Write(22);
            bw.Write(40); bw.Write(w); bw.Write(h * 2); bw.Write((short)1); bw.Write((short)32);
            bw.Write(0); bw.Write(w * h * 4 + maskRow * h); bw.Write(0); bw.Write(0); bw.Write(0); bw.Write(0);
            BitmapData bd = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                byte[] row = new byte[w * 4];
                for (int y = h - 1; y >= 0; y--)
                {
                    System.Runtime.InteropServices.Marshal.Copy(new IntPtr(bd.Scan0.ToInt64() + (long)y * bd.Stride), row, 0, row.Length);
                    bw.Write(row);
                }
            }
            finally { b.UnlockBits(bd); }
            bw.Write(new byte[maskRow * h]);
            bw.Flush();
            ms.Position = 0;
            return new Icon(ms);
        }
    }
}
