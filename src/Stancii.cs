// Marstek Tray (unofficial) — the station picture by model (18 drawings from redizajn/foto/stancii.js, accepted by Vanya 02.12).
// For the clock popups (WPF): the body is a PNG made from that drawing with all lights off (res/stancii/<key>.png, perenos/stancii-png.py),
// the lights, the charge and the BATTERY wave are drawn on top here, from res/stancii/stancii.json (which light is GRID / BACKUP / BATTERY / PV / WIFI).
// The window (web/index.html) draws the same SVG itself (FOTO.draw). Models without a photo get the closest drawing of the family, unknown ones a neutral box.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace MarstekTray
{
    static class Stancii
    {
        // the API name (Marstek.GetDevice "device", e.g. "VenusA", "VenusE 3.0") -> drawing key
        public static string KeyFor(string name)
        {
            string n = (name ?? "").ToLowerInvariant().Replace(" ", "").Replace("-", "").Replace("_", "");
            if (n.Contains("venusa")) return "venus-a";
            if (n.Contains("venusepro")) return "venus-e-pro";          // also E Pro2 (no photo): the same family
            if (n.Contains("venusd")) return "venus-d";
            if (n.Contains("venusemini")) return "venus-e-mini";
            if (n.Contains("venusemax") || n.Contains("venusmax")) return "venus-e-max";
            if (n.Contains("venuse4")) return "venus-e-4";
            if (n.Contains("venuse3") || n.Contains("venusegen3")) return "venus-e-3";
            if (n.Contains("venusg")) return "venus-g";                 // also G TP (no photo)
            if (n.Contains("venusx")) return "venus-x";
            if (n.Contains("venusc") || n.Contains("venuse")) return "venus-c-e";
            if (n.Contains("v6000")) return "v6000";
            if (n.Contains("marsiplus") || n.Contains("marsplus")) return "mars-i-plus";
            if (n.Contains("mars")) return "mars-i-se";
            if (n.Contains("b2500")) return "b2500-d";
            if (n.Contains("jupitercplus")) return "jupiter-c-plus";
            if (n.Contains("jupiter")) return "jupiter-c-e";
            if (n.Contains("v500")) return "v500";
            if (n.Contains("m5000")) return "m5000";
            return "venus-c-e";   // unknown (Venus B …): a neutral black box, no other model's name on it
        }

        public static readonly string[] Keys = { "venus-a", "venus-e-pro", "venus-d", "venus-e-3", "venus-c-e", "venus-e-4", "venus-e-mini", "venus-e-max", "venus-g",
            "venus-x", "v6000", "mars-i-se", "mars-i-plus", "b2500-d", "jupiter-c-plus", "jupiter-c-e", "v500", "m5000" };

        static Dictionary<string, object> meta;

        static Dictionary<string, object> Meta()
        {
            if (meta != null) return meta;
            meta = new Dictionary<string, object>();
            try
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("stancii.json"))
                using (StreamReader r = new StreamReader(s))
                    meta = new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Dictionary<string, object>>(r.ReadToEnd());
            }
            catch { }
            return meta;
        }

        public static string Name(string key)
        {
            object mo;
            if (Meta().TryGetValue(key, out mo)) { Dictionary<string, object> m = mo as Dictionary<string, object>; if (m != null && m.ContainsKey("name")) return Convert.ToString(m["name"]); }
            return key;
        }

        static double D(object o) { return Convert.ToDouble(o, System.Globalization.CultureInfo.InvariantCulture); }

        // the picture cut to the body (the drawing's W x H; legs, shadow go outside), fitted into maxW x maxH; null when not available
        public static FrameworkElement Picture(TrayView v, double maxW, double maxH)
        {
            string key = string.IsNullOrEmpty(v.ModelKey) ? "venus-a" : v.ModelKey;
            object mo;
            if (!Meta().TryGetValue(key, out mo)) return null;
            Dictionary<string, object> m = mo as Dictionary<string, object>;
            System.Collections.ArrayList vb = m["vb"] as System.Collections.ArrayList;
            double vx = D(vb[0]), vy = D(vb[1]), vw = D(vb[2]), vh = D(vb[3]);
            double W = vw + 2 * vx, H = (vh - 4) / 1.08;        // stancii.js wrap(): padX = W*4 %, padT = 4, padB = H*8 %
            if (Math.Abs(vy + 4) > 0.01) H = vh + vy;            // not that layout: keep the whole box
            BitmapImage img = new BitmapImage();
            try
            {
                Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("stancii." + key + ".png");
                if (s == null) return null;
                img.BeginInit(); img.StreamSource = s; img.CacheOption = BitmapCacheOption.OnLoad; img.EndInit(); img.Freeze();
            }
            catch { return null; }
            Canvas box = new Canvas(); box.Width = W; box.Height = H; box.ClipToBounds = false;
            Image im = new Image(); im.Source = img; im.Width = vw; im.Height = vh; im.Stretch = Stretch.Fill;
            RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality);
            Canvas.SetLeft(im, vx); Canvas.SetTop(im, vy); box.Children.Add(im);
            int soc = v.Soc.HasValue ? Math.Max(0, Math.Min(100, v.Soc.Value)) : 0;
            Brush on = new SolidColorBrush(Color.FromRgb(0xF4, 0xF6, 0xFA)); on.Freeze();
            foreach (object lo in (System.Collections.ArrayList)m["leds"])
            {
                Dictionary<string, object> l = lo as Dictionary<string, object>;
                string role = Convert.ToString(l["r"]);
                double x = D(l["x"]), y = D(l["y"]), w = D(l["w"]), h = D(l["h"]), rx = D(l["rx"]);
                if (role == "battery")
                {
                    if (!v.Online || !v.Soc.HasValue) continue;
                    double p = w * soc / 100, rest = w - p;
                    if (p > 0) Add(box, Led(Math.Max(h, p), h, rx, on), x, y);
                    if (rest > 1 && (v.Trend == "discharging" || v.Trend == "charging"))
                    {
                        // charge percent .. 100 %: discharging — goes out from 100 % back to the percent; charging — runs from the percent to 100 %; 1.7 s
                        double r = rest + h / 2;
                        bool dis = v.Trend == "discharging";
                        Rectangle wave = Led(dis ? r : 0, h, rx, on);
                        DoubleAnimationUsingKeyFrames an = new DoubleAnimationUsingKeyFrames(); an.RepeatBehavior = RepeatBehavior.Forever; an.Duration = TimeSpan.FromSeconds(1.7);
                        if (dis) { K(an, 0, r); K(an, .085, r); K(an, 1.547, 0); K(an, 1.7, 0); }
                        else { K(an, 0, 0); K(an, .153, 0); K(an, 1.615, r); K(an, 1.7, r); }
                        Add(box, wave, x + p - h / 2, y);
                        wave.BeginAnimation(Rectangle.WidthProperty, an);
                    }
                    continue;
                }
                bool lit = v.Online && (role == "wifi" || (role == "grid" && Math.Abs(v.Grid) >= 1) || (role == "backup" && v.Backup >= 1) || (role == "solar" && v.Solar >= 1));
                if (lit) Add(box, Led(w, h, rx, on), x, y);
            }
            Viewbox vbx = new Viewbox(); vbx.Stretch = Stretch.Uniform; vbx.Child = box;
            double sc = Math.Min(maxW / W, maxH / H);
            vbx.Width = W * sc; vbx.Height = H * sc;
            return vbx;
        }

        static Rectangle Led(double w, double h, double rx, Brush fill)
        {
            Rectangle r = new Rectangle(); r.Width = w; r.Height = h; r.RadiusX = r.RadiusY = rx; r.Fill = fill;
            r.Effect = new DropShadowEffect { Color = Colors.White, ShadowDepth = 0, BlurRadius = Math.Max(3, h * 2), Opacity = .9 };
            return r;
        }

        static void Add(Canvas c, UIElement e, double x, double y) { Canvas.SetLeft(e, x); Canvas.SetTop(e, y); c.Children.Add(e); }
        static void K(DoubleAnimationUsingKeyFrames an, double t, double val) { an.KeyFrames.Add(new LinearDoubleKeyFrame(val, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(t)))); }
    }
}
