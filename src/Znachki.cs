// Marstek Tray (unofficial) — все 10 значков у часов в одном файле: набор A «Батарейка» + набор B «Станция».
// Точка входа — класс MarstekTray.Znachki (в конце файла): Keys, Name, Draw, LightTaskbar.
// Рисование — дословно из redizajn/ikonki-A/IconsA.cs и redizajn/ikonki-B/proto/IconsB.cs, только разведено
// по пространствам имен MarstekTray.ZnachkiA / MarstekTray.ZnachkiB. C# 5 (csc из .NET Framework 4.x).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using Microsoft.Win32;
using System.Collections.Generic;
using System.Drawing.Text;

// ======================= набор A «Батарейка» =======================

namespace MarstekTray.ZnachkiA
{
    public enum IconStyle { Classic, Side, Column, Digits, Battery }
    public enum IconState { Charging, Discharging, Low, Offline }

    public static class IconsA
    {
        public static readonly string[] StyleKeys = { "classic", "side", "column", "digits", "battery" };

        // inside the battery the colors do not depend on the taskbar: the body is black glass, like the station
        static readonly Color Glass = Color.FromArgb(255, 18, 20, 24);
        static readonly Color Lcd = Color.FromArgb(255, 244, 244, 244);      // white digits on the glass
        static readonly Color OnFill = Color.FromArgb(255, 14, 15, 17);      // digits over the fill
        static readonly Color FillWhite = Color.FromArgb(255, 232, 232, 232);
        static readonly Color FillGreen = Color.FromArgb(255, 64, 206, 104);
        static readonly Color FillRed = Color.FromArgb(255, 240, 70, 58);
        static readonly Color LcdRed = Color.FromArgb(255, 255, 112, 100);   // low: digits on the empty glass
        static readonly Color LcdGrey = Color.FromArgb(255, 150, 154, 160);
        // behind white digits the fill is muted, so a digit is never cut in two by the fill edge (unreadable at 16 px)
        static readonly Color DimWhite = Color.FromArgb(255, 104, 108, 114);
        static readonly Color DimGreen = Color.FromArgb(255, 30, 140, 69);
        static readonly Color DimRed = Color.FromArgb(255, 179, 53, 43);

        // outside the battery (rim, digits next to it): depends on the taskbar
        static Color Ink(bool light) { return light ? Color.FromArgb(255, 24, 24, 24) : Color.FromArgb(255, 255, 255, 255); }
        static Color InkGreen(bool light) { return light ? Color.FromArgb(255, 22, 150, 62) : Color.FromArgb(255, 92, 224, 128); }
        static Color InkRed(bool light) { return light ? Color.FromArgb(255, 200, 40, 36) : Color.FromArgb(255, 255, 106, 94); }
        static Color InkGrey(bool light) { return light ? Color.FromArgb(255, 128, 132, 138) : Color.FromArgb(255, 132, 136, 142); }
        static Color Rim(bool light, IconState st)
        {
            if (st == IconState.Offline) return InkGrey(light);
            return light ? Color.FromArgb(255, 40, 40, 40) : Color.FromArgb(255, 214, 214, 214);
        }

        static Color FillOf(IconState st)
        {
            return st == IconState.Charging ? FillGreen : st == IconState.Low ? FillRed : FillWhite;
        }

        static Color DimOf(IconState st)
        {
            return st == IconState.Charging ? DimGreen : st == IconState.Low ? DimRed : DimWhite;
        }

        // white digits over a muted fill; low: red digits on the empty glass, white over the red fill
        static void LcdText(Canvas c, Mask m, Rectangle fill, IconState st)
        {
            Color off = st == IconState.Low ? LcdRed : st == IconState.Offline ? LcdGrey : Lcd;
            c.Paint(m, off, fill, Lcd);
        }

        public static bool LightTaskbar()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    object v = k == null ? null : k.GetValue("SystemUsesLightTheme");
                    return v is int && (int)v == 1;
                }
            }
            catch { return false; }
        }

        public static IconState StateOf(int? soc, bool charging, int low)
        {
            if (!soc.HasValue) return IconState.Offline;
            if (charging && soc.Value < 100) return IconState.Charging;
            return soc.Value <= low ? IconState.Low : IconState.Discharging;
        }

        public static IconStyle ParseStyle(string key)
        {
            int i = Array.IndexOf(StyleKeys, key);
            return i < 0 ? IconStyle.Classic : (IconStyle)i;
        }

        // ---------------- entry ----------------

        public static Bitmap Draw(IconStyle style, int? soc, IconState st, int size, bool light)
        {
            Canvas c = new Canvas(size);
            int pct = soc.HasValue ? Math.Max(0, Math.Min(100, soc.Value)) : 0;
            if (st == IconState.Offline) pct = 0;
            switch (style)
            {
                case IconStyle.Classic: DrawClassic(c, pct, st, light); break;
                case IconStyle.Side: DrawSide(c, pct, st, light); break;
                case IconStyle.Column: DrawColumn(c, pct, st, light); break;
                case IconStyle.Digits: DrawDigits(c, pct, st, light); break;
                default: DrawBattery(c, pct, st, light); break;
            }
            return c.ToBitmap();
        }

        static int R(int size, double v) { return (int)Math.Round(v * size / 16.0, MidpointRounding.AwayFromZero); }
        static int Part(int total, int pct) { return pct <= 0 ? 0 : Math.Max(1, (int)Math.Round(total * pct / 100.0, MidpointRounding.AwayFromZero)); }
        static string Text(int pct, IconState st) { return st == IconState.Offline ? "?" : pct.ToString(System.Globalization.CultureInfo.InvariantCulture); }

        // ---------------- 1. Classic: horizontal battery, digits inside ----------------

        static void DrawClassic(Canvas c, int pct, IconState st, bool light)
        {
            int n = c.N, t = n >= 30 ? 2 : 1;
            int nw = Math.Max(2, R(n, 2));
            int bw = n - nw, bh = R(n, 10);
            if (((n - bh) & 1) == 1) bh++;
            int y0 = (n - bh) / 2;
            int nh = R(n, 4);
            if (((bh - nh) & 1) == 1) nh++;
            Rectangle body = new Rectangle(0, y0, bw, bh);
            Rectangle inner = Rectangle.Inflate(body, -t, -t);
            Color rim = Rim(light, st);

            c.Fill(inner, Glass);
            Rectangle fill = new Rectangle(inner.X, inner.Y, Part(inner.Width, pct), inner.Height);
            if (st != IconState.Offline) c.Fill(fill, DimOf(st));
            c.Ring(body, t, rim);
            c.Fill(new Rectangle(bw, y0 + (bh - nh) / 2, nw, nh), rim);

            Rectangle box = inner;
            bool bolt = st == IconState.Charging;
            if (bolt) box = new Rectangle(inner.X, inner.Y, inner.Width - R(n, 3), inner.Height);
            Mask m = GapText(Text(pct, st), box, n, 0.14);
            LcdText(c, m, fill, st);

            if (bolt)
            {
                // bolt instead of the nub, cut out of the rim (taskbar shows through around it)
                int bwid = n <= 17 ? 4 : R(n, 6), bhgt = Math.Min(n, bwid * 2 + R(n, 1));
                Rectangle bb = new Rectangle(n - bwid, (n - bhgt) / 2, bwid, bhgt);
                Mask b = Mask.Bolt(n, bb, false);
                c.Knock(b.Dilate());
                c.Paint(b, InkGreen(light));
            }
        }

        // ---------------- 2. Side: slim vertical battery + digits next to it ----------------

        static void DrawSide(Canvas c, int pct, IconState st, bool light)
        {
            int n = c.N, t = n >= 30 ? 2 : 1;
            int bw = Math.Max(4, R(n, 4)), gap = Math.Max(1, R(n, 1));
            int nh = Math.Max(1, R(n, 1.4));
            Rectangle body = new Rectangle(0, nh, bw, n - nh);
            Color ink = st == IconState.Low ? InkRed(light) : st == IconState.Offline ? InkGrey(light) : Ink(light);

            if (st == IconState.Charging)
            {
                Rectangle bb = new Rectangle(0, R(n, 1.5), bw + gap - (n >= 24 ? 0 : 0), n - 2 * R(n, 1.5));
                c.Paint(Mask.Bolt(n, bb, true), InkGreen(light));
            }
            else
            {
                Color rim = Rim(light, st);
                Rectangle inner = Rectangle.Inflate(body, -t, -t);
                c.Fill(inner, Glass);
                if (st != IconState.Offline)
                {
                    int fh = Part(inner.Height, pct);
                    c.Fill(new Rectangle(inner.X, inner.Bottom - fh, inner.Width, fh), FillOf(st));
                }
                c.Ring(body, t, rim);
                int nwid = Math.Max(2, bw - 2 * t);
                c.Fill(new Rectangle((bw - nwid) / 2, 0, nwid, nh), rim);
            }
            Rectangle box = new Rectangle(bw + gap, 0, n - bw - gap, n);
            Mask m = Text(Text(pct, st), box, n, 0.14);
            c.Paint(m, ink);
        }

        // ---------------- 3. Column: big vertical battery, digits inside ----------------

        static void DrawColumn(Canvas c, int pct, IconState st, bool light)
        {
            int n = c.N, t = n >= 30 ? 2 : 1;
            int bw = R(n, 12);
            int x0 = (n - bw) / 2;
            int nh = Math.Max(2, R(n, 2));
            int nwid = R(n, 6);
            if (((bw - nwid) & 1) == 1) nwid++;
            Rectangle body = new Rectangle(x0, nh, bw, n - nh);
            Rectangle inner = Rectangle.Inflate(body, -t, -t);
            Color rim = Rim(light, st);

            c.Fill(inner, Glass);
            int fh = Part(inner.Height, pct);
            Rectangle fill = new Rectangle(inner.X, inner.Bottom - fh, inner.Width, fh);
            if (st != IconState.Offline) c.Fill(fill, DimOf(st));
            c.Ring(body, t, rim);
            c.Fill(new Rectangle(x0 + (bw - nwid) / 2, 0, nwid, nh), rim);

            Mask m = GapText(Text(pct, st), inner, n, 0.2);
            LcdText(c, m, fill, st);
        }

        // ---------------- 4. Digits: big number + charge bar (what the program shows now, done properly) ----------------

        static void DrawDigits(Canvas c, int pct, IconState st, bool light)
        {
            int n = c.N;
            int bar = Math.Max(2, R(n, 2)), gap = Math.Max(1, R(n, 1.2));
            Color ink = st == IconState.Charging ? InkGreen(light) : st == IconState.Low ? InkRed(light) : st == IconState.Offline ? InkGrey(light) : Ink(light);
            Rectangle box = new Rectangle(0, 0, n, n - bar - gap);
            Mask m = Mask.Vector(Text(pct, st), box, n);
            c.Paint(m, ink);
            Color track = Color.FromArgb(light ? 70 : 80, Ink(light));
            c.Fill(new Rectangle(0, n - bar, n, bar), track);
            int w = Part(n, pct);
            if (st != IconState.Offline) c.Fill(new Rectangle(0, n - bar, w, bar), ink);
        }

        // ---------------- 5. Battery: only the battery, like Windows (percent in the tooltip) ----------------

        static void DrawBattery(Canvas c, int pct, IconState st, bool light)
        {
            int n = c.N, t = n >= 30 ? 2 : 1;
            int bw = R(n, 10);
            int x0 = (n - bw) / 2;
            int nh = Math.Max(1, R(n, 1.5));
            int nwid = R(n, 4);
            if (((bw - nwid) & 1) == 1) nwid++;
            int gap = Math.Max(1, R(n, 1));
            Rectangle body = new Rectangle(x0, nh, bw, n - nh);
            Rectangle inner = Rectangle.Inflate(body, -t, -t);
            Rectangle area = Rectangle.Inflate(inner, -gap, -gap);
            Color rim = Rim(light, st);

            c.Fill(inner, Glass);
            int fh = Part(area.Height, pct);
            Rectangle fill = new Rectangle(area.X, area.Bottom - fh, area.Width, fh);
            if (st != IconState.Offline) c.Fill(fill, FillOf(st));
            c.Ring(body, t, rim);
            c.Fill(new Rectangle(x0 + (bw - nwid) / 2, 0, nwid, nh), rim);

            if (st == IconState.Charging)
            {
                int bwid = Math.Max(5, inner.Width - 2 * Math.Max(1, R(n, 1)));
                if ((bwid & 1) == 0 && bwid > 5) bwid--;
                int bhgt = Math.Min(inner.Height - 2, bwid * 2 + 1);
                Rectangle bb = new Rectangle(inner.X + (inner.Width - bwid) / 2, inner.Y + (inner.Height - bhgt) / 2, bwid, bhgt);
                Mask b = Mask.Bolt(n, bb, true);
                c.Paint(b.Dilate(), Glass);
                c.Paint(b, Lcd);
            }
            else if (st == IconState.Low || st == IconState.Offline)
            {
                Mask m = Text(st == IconState.Low ? "!" : "?", inner, n, 0.2);
                if (st == IconState.Low) c.Paint(m.Dilate(), Glass);
                c.Paint(m, st == IconState.Low ? Lcd : LcdGrey);
            }
        }

        // ---------------- text ----------------

        // digits over the fill turn dark, over the empty glass stay white (red when low, grey when offline)
        static void PaintText(Canvas c, Mask m, Rectangle fill, IconState st)
        {
            Color off = st == IconState.Low ? LcdRed : st == IconState.Offline ? LcdGrey : Lcd;
            PaintText(c, m, fill, st, off, OnFill);
        }

        static void PaintText(Canvas c, Mask m, Rectangle fill, IconState st, Color off, Color on)
        {
            c.Paint(m, off, fill, on);
        }

        // digits inside the body: a gap to the walls (1 px, 2 px from 30 px; Vanya 03.12 «пробел бы тут добавить»);
        // smaller digits rather than no gap, except "100" in a narrow body: no side gap when it would be under 5 px tall
        static Mask GapText(string s, Rectangle box, int n, double pad)
        {
            int g = n >= 30 ? 2 : 1;
            Rectangle b1 = Rectangle.Inflate(box, -g, -g);
            Mask m = Text(s, b1, n, pad).Clip(b1);
            if (s.StartsWith("100") && m.InkHeight() < 5)
            {
                Rectangle b2 = new Rectangle(box.X, box.Y + g, box.Width, box.Height - 2 * g);
                Mask m2 = Text(s, b2, n, pad).Clip(b2);
                if (m2.InkHeight() > m.InkHeight()) m = m2;
            }
            return m;
        }

        // 16-20 px icons: 1-bit pixel digits (crisp); 24 px and up: outline font, `pad` = share of the box height left free top and bottom
        static Mask Text(string s, Rectangle box, int n, double pad)
        {
            if (n <= 21)
            {
                Mask m = PixelFont.Render(s, box, n);
                if (m != null) return m;
            }
            int p = (int)Math.Round(box.Height * pad);
            return Mask.Vector(s, new Rectangle(box.X, box.Y + p, box.Width, Math.Max(4, box.Height - 2 * p)), n);
        }
    }

    // ---------------- 1-bit pixel font for 16-20 px ----------------

    static class PixelFont
    {
        // rows top to bottom, '#' = pixel
        static readonly string[] W5x9 = {
            ".###./#...#/#...#/#...#/#...#/#...#/#...#/#...#/.###.",
            "..#../.##../#.#../..#../..#../..#../..#../..#../#####",
            ".###./#...#/....#/....#/...#./..#../.#.../#..../#####",
            ".###./#...#/....#/....#/..##./....#/....#/#...#/.###.",
            "#...#/#...#/#...#/#...#/#####/....#/....#/....#/....#",
            "#####/#..../#..../####./....#/....#/....#/#...#/.###.",
            ".###./#..../#..../####./#...#/#...#/#...#/#...#/.###.",
            "#####/....#/....#/...#./...#./..#../..#../..#../..#..",
            ".###./#...#/#...#/#...#/.###./#...#/#...#/#...#/.###.",
            ".###./#...#/#...#/#...#/.####/....#/....#/....#/.###."
        };
        static readonly string[] W4x7 = {
            ".##./#..#/#..#/#..#/#..#/#..#/.##.",
            "..#./.##./..#./..#./..#./..#./..#.",
            ".##./#..#/...#/..#./.#../#.../####",
            ".##./#..#/...#/.##./...#/#..#/.##.",
            "#..#/#..#/#..#/####/...#/...#/...#",
            "####/#.../###./...#/...#/#..#/.##.",
            ".##./#.../#.../###./#..#/#..#/.##.",
            "####/...#/...#/..#./..#./.#../.#..",
            ".##./#..#/#..#/.##./#..#/#..#/.##.",
            ".##./#..#/#..#/.###/...#/...#/.##."
        };
        static readonly string[] N3x7 = {
            "###/#.#/#.#/#.#/#.#/#.#/###",
            ".#/##/.#/.#/.#/.#/.#",
            "###/..#/..#/###/#../#../###",
            "###/..#/..#/###/..#/..#/###",
            "#.#/#.#/#.#/###/..#/..#/..#",
            "###/#../#../###/..#/..#/###",
            "###/#../#../###/#.#/#.#/###",
            "###/..#/..#/..#/.#./.#./.#.",
            "###/#.#/#.#/###/#.#/#.#/###",
            "###/#.#/#.#/###/..#/..#/###"
        };
        // 3x5: when the gap leaves only 5-6 rows (16 px)
        static readonly string[] N3x5 = {
            "###/#.#/#.#/#.#/###", ".#/##/.#/.#/.#", "###/..#/###/#../###", "###/..#/###/..#/###", "#.#/#.#/###/..#/..#",
            "###/#../###/..#/###", "###/#../###/#.#/###", "###/..#/..#/.#./.#.", "###/#.#/###/#.#/###", "###/#.#/###/..#/###"
        };
        static readonly string Q3x5 = "###/..#/.##/.../.#.", E5 = "#/#/#/./#";
        static readonly string Q5x9 = ".###./#...#/....#/...#./..#../..#../...../..#../..#..";
        static readonly string Q4x7 = ".##./#..#/...#/..#./.#../..../.#..";
        static readonly string Q3x7 = "###/..#/..#/.##/.#./.../.#.";
        static readonly string E9 = "#/#/#/#/#/#/./#/#", E7 = "#/#/#/#/#/./#";

        static string Glyph(char ch, int font)
        {
            if (ch >= '0' && ch <= '9')
            {
                int d = ch - '0';
                return font == 9 ? W5x9[d] : font == 7 ? W4x7[d] : font == 5 ? N3x5[d] : N3x7[d];
            }
            if (ch == '?') return font == 9 ? Q5x9 : font == 7 ? Q4x7 : font == 5 ? Q3x5 : Q3x7;
            if (ch == '!') return font == 9 ? E9 : font == 5 ? E5 : E7;
            return null;
        }

        // largest pixel font that fits the box (null if none fits)
        public static Mask Render(string s, Rectangle box, int n)
        {
            int[] fonts = { 9, 7, 3, 5 };
            foreach (int f in fonts)
            {
                int h = f == 3 ? 7 : f;
                if (h > box.Height) continue;
                string[] g = new string[s.Length];
                int w = 0;
                bool ok = true;
                for (int i = 0; i < s.Length; i++)
                {
                    g[i] = Glyph(s[i], f);
                    if (g[i] == null) { ok = false; break; }
                    w += g[i].Split('/')[0].Length + (i > 0 ? 1 : 0);
                }
                if (!ok || w > box.Width) continue;
                Mask m = new Mask(n);
                int x = box.X + (box.Width - w) / 2;
                int y = box.Y + (box.Height - h + 1) / 2;
                foreach (string gl in g)
                {
                    string[] rows = gl.Split('/');
                    for (int r = 0; r < rows.Length; r++)
                        for (int k = 0; k < rows[r].Length; k++)
                            if (rows[r][k] == '#') m.Set(x + k, y + r, 1);
                    x += rows[0].Length + 1;
                }
                return m;
            }
            return null;
        }
    }

    // ---------------- coverage mask 0..1 ----------------

    sealed class Mask
    {
        public readonly int N;
        public readonly double[] V;
        public Mask(int n) { N = n; V = new double[n * n]; }
        public double Get(int x, int y) { return x < 0 || y < 0 || x >= N || y >= N ? 0 : V[y * N + x]; }
        public void Set(int x, int y, double v) { if (x >= 0 && y >= 0 && x < N && y < N) V[y * N + x] = v; }

        // coverage outside r -> 0 (anti-aliased edges never reach the gap)
        public Mask Clip(Rectangle r)
        {
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                    if (!r.Contains(x, y)) V[y * N + x] = 0;
            return this;
        }

        // rows with ink (coverage > 0.25)
        public int InkHeight()
        {
            int top = -1, bottom = -1;
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                    if (V[y * N + x] > 0.25) { if (top < 0) top = y; bottom = y; break; }
            return top < 0 ? 0 : bottom - top + 1;
        }

        public Mask Dilate()
        {
            Mask d = new Mask(N);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    double m = 0;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                            m = Math.Max(m, Get(x + dx, y + dy));
                    d.V[y * N + x] = m;
                }
            return d;
        }

        static Mask FromPath(GraphicsPath p, int n)
        {
            Mask m = new Mask(n);
            using (Bitmap b = new Bitmap(n, n, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(b))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.FillPath(Brushes.White, p);
                }
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                        m.V[y * n + x] = b.GetPixel(x, y).A / 255.0;
            }
            return m;
        }

        // pixel bolts for 16-20 px (an outline bolt turns to mush there)
        static readonly string[] PxBolts = {
            "....##/...##./..##../.##.../##..../######/...##./..##../.##.../##..../#.....",
            "...##/..##./.##../##.../#####/..##./.##../##.../#....",
            "..##/.##./##../####/.##./##../#..."
        };

        // lightning bolt in a box (about 1:2); 16-20 px: pixel bolt centered in the box, if one fits
        public static Mask Bolt(int n, Rectangle r, bool center)
        {
            if (n <= 21)
                foreach (string pb in PxBolts)
                {
                    string[] rows = pb.Split('/');
                    int w = rows[0].Length, h = rows.Length;
                    if (w > r.Width || h > r.Height) continue;
                    Mask m = new Mask(n);
                    int x = r.X + (center ? (r.Width - w) / 2 : r.Width - w), y = r.Y + (r.Height - h + 1) / 2;
                    for (int i = 0; i < h; i++)
                        for (int k = 0; k < w; k++)
                            if (rows[i][k] == '#') m.Set(x + k, y + i, 1);
                    return m;
                }
            return VectorBolt(n, r);
        }

        static Mask VectorBolt(int n, Rectangle r)
        {
            double[] px = { 0.62, 0.74, 0.62, 1.00, 0.38, 0.26, 0.38, 0.00 };
            double[] py = { 0.00, 0.00, 0.39, 0.39, 1.00, 1.00, 0.61, 0.61 };
            PointF[] pts = new PointF[px.Length];
            for (int i = 0; i < px.Length; i++)
                pts[i] = new PointF((float)(Math.Round((r.X + px[i] * r.Width) * 2) / 2), (float)(Math.Round((r.Y + py[i] * r.Height) * 2) / 2));
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddPolygon(pts);
                return FromPath(p, n);
            }
        }

        // outline font (Segoe UI Bold), ink box snapped to whole pixels: top and bottom edges land on pixel borders
        public static Mask Vector(string s, Rectangle box, int n)
        {
            FontFamily ff;
            try { ff = new FontFamily("Segoe UI"); } catch { ff = FontFamily.GenericSansSerif; }
            using (ff)
            using (GraphicsPath p = new GraphicsPath())
            using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
            {
                p.AddString(s, ff, (int)FontStyle.Bold, 100f, PointF.Empty, sf);
                RectangleF bb = p.GetBounds();
                double sy = box.Height / bb.Height, sx = sy;
                const double squeeze = 0.78;          // digits may get up to 22 % narrower before they get lower
                if (bb.Width * sx > box.Width)
                {
                    sx = box.Width / bb.Width;
                    if (sx < sy * squeeze) sy = sx / squeeze;
                }
                int h = Math.Max(1, (int)Math.Floor(bb.Height * sy));
                sy = h / bb.Height;
                double w = bb.Width * sx;
                double ox = Math.Round(box.X + (box.Width - w) / 2);
                int oy = box.Y + (box.Height - h + 1) / 2;
                using (Matrix m = new Matrix())
                {
                    m.Translate((float)ox, oy);
                    m.Scale((float)sx, (float)sy);
                    m.Translate(-bb.X, -bb.Y);
                    p.Transform(m);
                }
                return FromPath(p, n);
            }
        }
    }

    // ---------------- straight-alpha ARGB canvas ----------------

    sealed class Canvas
    {
        public readonly int N;
        readonly double[] a, r, g, b;
        public Canvas(int n) { N = n; a = new double[n * n]; r = new double[n * n]; g = new double[n * n]; b = new double[n * n]; }

        public void Over(int x, int y, Color c, double cov)
        {
            if (x < 0 || y < 0 || x >= N || y >= N) return;
            double sa = c.A / 255.0 * cov;
            if (sa <= 0) return;
            int i = y * N + x;
            double da = a[i] * (1 - sa), oa = sa + da;
            r[i] = (c.R / 255.0 * sa + r[i] * da) / oa;
            g[i] = (c.G / 255.0 * sa + g[i] * da) / oa;
            b[i] = (c.B / 255.0 * sa + b[i] * da) / oa;
            a[i] = oa;
        }

        public void Fill(Rectangle rc, Color c)
        {
            for (int y = rc.Top; y < rc.Bottom; y++)
                for (int x = rc.Left; x < rc.Right; x++)
                    Over(x, y, c, 1);
        }

        // rim t px thick, outer corner pixels left out (rounded look)
        public void Ring(Rectangle rc, int t, Color c)
        {
            for (int y = rc.Top; y < rc.Bottom; y++)
                for (int x = rc.Left; x < rc.Right; x++)
                {
                    bool edge = x < rc.Left + t || x >= rc.Right - t || y < rc.Top + t || y >= rc.Bottom - t;
                    bool corner = (x == rc.Left || x == rc.Right - 1) && (y == rc.Top || y == rc.Bottom - 1);
                    if (corner) { a[y * N + x] = 0; continue; }
                    if (edge) Over(x, y, c, 1);
                }
        }

        public void Paint(Mask m, Color c)
        {
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                    Over(x, y, c, m.V[y * N + x]);
        }

        // two colors: inside `zone` -> cIn, outside -> cOut (digits turn dark over the fill)
        public void Paint(Mask m, Color cOut, Rectangle zone, Color cIn)
        {
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                    Over(x, y, zone.Contains(x, y) ? cIn : cOut, m.V[y * N + x]);
        }

        // cut out: the taskbar shows through
        public void Knock(Mask m)
        {
            for (int i = 0; i < a.Length; i++) a[i] *= 1 - m.V[i];
        }

        public Bitmap ToBitmap()
        {
            Bitmap bm = new Bitmap(N, N, PixelFormat.Format32bppArgb);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    int i = y * N + x;
                    bm.SetPixel(x, y, Color.FromArgb(To255(a[i]), To255(r[i]), To255(g[i]), To255(b[i])));
                }
            return bm;
        }

        static int To255(double v) { return Math.Max(0, Math.Min(255, (int)Math.Round(v * 255))); }
    }
}

// ======================= набор B «Станция» =======================

namespace MarstekTray.ZnachkiB
{
    enum Flow { Idle, Charging, Discharging }

    class IconState
    {
        public int? Soc;          // null = no connection / no reading yet
        public Flow Flow;         // from the trend (charge going up / down in the last 30 min)
        public int Low = 20;      // settings: "low charge" threshold
        public bool LightTaskbar; // Windows "SystemUsesLightTheme"

        public bool IsLow { get { return Soc.HasValue && Flow != Flow.Charging && Soc.Value <= Low; } }
        public bool IsWarn { get { return Soc.HasValue && Flow != Flow.Charging && Soc.Value > Low && Soc.Value <= Low + 10; } }
    }

    static class IconsB
    {
        public static readonly string[] Styles = { "stack", "stacknum", "column", "ring", "glass" };

        // station materials (same on both taskbars: it is an object)
        static readonly Color Glass = Color.FromArgb(255, 11, 12, 15);
        static readonly Color LightOn = Color.FromArgb(255, 244, 245, 247);   // white light of the station
        static readonly Color GlassDim = Color.FromArgb(255, 50, 53, 58);     // unlit segment on the glass
        static readonly Color GreenGlow = Color.FromArgb(255, 58, 206, 96);   // on glass / dark taskbar
        static readonly Color GreenDeep = Color.FromArgb(255, 16, 132, 58);   // on a light taskbar
        static readonly Color RedGlow = Color.FromArgb(255, 255, 82, 70);
        static readonly Color RedDeep = Color.FromArgb(255, 200, 40, 30);
        static readonly Color YellowGlow = Color.FromArgb(255, 246, 186, 46);
        static readonly Color YellowDeep = Color.FromArgb(255, 168, 112, 0);
        static readonly Color GreyText = Color.FromArgb(255, 172, 176, 182);
        static readonly Color GreyDeep = Color.FromArgb(255, 118, 122, 128);

        public static bool LightTaskbar()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    object v = k == null ? null : k.GetValue("SystemUsesLightTheme");
                    return v is int && (int)v == 1;
                }
            }
            catch { return false; }
        }

        // ---------- palette helpers ----------

        static Color Ink(IconState s) { return s.LightTaskbar ? Color.FromArgb(255, 26, 26, 28) : Color.White; }
        static Color Track(IconState s) { return s.LightTaskbar ? Color.FromArgb(56, 0, 0, 0) : Color.FromArgb(70, 255, 255, 255); }
        static Color Rim(IconState s)
        {
            if (!s.Soc.HasValue) return s.LightTaskbar ? Color.FromArgb(255, 120, 124, 130) : Color.FromArgb(255, 108, 112, 118);
            return s.LightTaskbar ? Color.FromArgb(255, 40, 42, 46) : Color.FromArgb(255, 168, 172, 178);
        }

        // accent of the gauge. onGlass: drawn inside the black station glass (always bright colours)
        static Color Accent(IconState s, bool onGlass)
        {
            bool deep = s.LightTaskbar && !onGlass;
            if (!s.Soc.HasValue) return GreyText;
            if (s.Flow == Flow.Charging) return deep ? GreenDeep : GreenGlow;
            if (s.IsLow) return deep ? RedDeep : RedGlow;
            if (s.IsWarn) return deep ? YellowDeep : YellowGlow;
            return onGlass ? LightOn : Ink(s);
        }

        static Color NumberColor(IconState s, bool onGlass)
        {
            if (!s.Soc.HasValue) return (s.LightTaskbar && !onGlass) ? GreyDeep : GreyText;
            if (s.IsLow) return (s.LightTaskbar && !onGlass) ? RedDeep : RedGlow;
            return onGlass ? LightOn : Ink(s);
        }

        static string Text(IconState s)
        {
            return s.Soc.HasValue ? Math.Max(0, Math.Min(100, s.Soc.Value)).ToString(System.Globalization.CultureInfo.InvariantCulture) : "?";
        }

        static int R(float v) { return (int)Math.Floor(v + 0.5f); }

        // ---------- entry ----------

        public static Bitmap Draw(string style, IconState s, int size)
        {
            Bitmap b = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(b))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.None;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                switch (style)
                {
                    case "stacknum": StackNum(g, s, size); break;
                    case "column": Column(g, s, size); break;
                    case "ring": Ring(g, s, size); break;
                    case "glass": GlassTile(g, s, size); break;
                    default: Stack(g, s, size); break;
                }
            }
            return b;
        }

        // ---------- B1 stack: station of two modules on feet, charge fills from the bottom module up; sign inside ----------

        struct StackGeo { public Rectangle Top, Bottom, InTop, InBottom; public int FeetH, FeetW, T; }

        static StackGeo StackLayout(int S, bool feet)
        {
            float k = S / 16f;
            StackGeo q = new StackGeo();
            q.T = S >= 32 ? 2 : 1;
            int bodyW = S - 2 * Math.Max(1, R(1.5f * k)) + (S == 16 ? 0 : 0);
            if (bodyW % 2 != S % 2) bodyW--;
            int x0 = (S - bodyW) / 2;
            q.FeetH = feet ? Math.Max(1, R(k)) : 0;
            q.FeetW = Math.Max(1, R(2 * k));
            int gap = feet ? Math.Max(1, R(k)) : 0;
            int mh = (S - q.FeetH - gap) / 2;
            int y0 = S - q.FeetH - gap - 2 * mh;
            q.Top = new Rectangle(x0, y0, bodyW, mh);
            q.Bottom = new Rectangle(x0, y0 + mh + gap, bodyW, mh);
            q.InTop = Rectangle.Inflate(q.Top, -q.T, -q.T);
            q.InBottom = Rectangle.Inflate(q.Bottom, -q.T, -q.T);
            return q;
        }

        // module: rim with cut corners (1 px rounding), black glass inside
        static void Module(Graphics g, Rectangle r, int t, Color rim)
        {
            using (SolidBrush gl = new SolidBrush(Glass)) g.FillRectangle(gl, Rectangle.Inflate(r, -t, -t));
            using (SolidBrush rb = new SolidBrush(rim))
            {
                g.FillRectangle(rb, r.X + t, r.Y, r.Width - 2 * t, t);
                g.FillRectangle(rb, r.X + t, r.Bottom - t, r.Width - 2 * t, t);
                g.FillRectangle(rb, r.X, r.Y + t, t, r.Height - 2 * t);
                g.FillRectangle(rb, r.Right - t, r.Y + t, t, r.Height - 2 * t);
            }
        }

        // fill whole pixel rows from the bottom across the given interiors (bottom first)
        static Region FillRows(Graphics g, int soc, Color c, params Rectangle[] bottomFirst)
        {
            int rows = 0;
            foreach (Rectangle r in bottomFirst) rows += r.Height;
            int f = soc >= 100 ? rows : (int)Math.Round(soc * rows / 100.0);
            if (soc > 0 && f == 0) f = 1;
            Region reg = new Region(Rectangle.Empty);
            using (SolidBrush br = new SolidBrush(c))
                foreach (Rectangle r in bottomFirst)
                {
                    if (f <= 0) break;
                    int h = Math.Min(f, r.Height);
                    Rectangle fr = new Rectangle(r.X, r.Bottom - h, r.Width, h);
                    g.FillRectangle(br, fr);
                    reg.Union(fr);
                    f -= h;
                }
            return reg;
        }

        static void Stack(Graphics g, IconState s, int S)
        {
            StackGeo q = StackLayout(S, true);
            Color rim = Rim(s);
            Module(g, q.Top, q.T, rim);
            Module(g, q.Bottom, q.T, rim);
            using (SolidBrush fb = new SolidBrush(rim))
            {
                g.FillRectangle(fb, q.Bottom.X + q.T, S - q.FeetH, q.FeetW, q.FeetH);
                g.FillRectangle(fb, q.Bottom.Right - q.T - q.FeetW, S - q.FeetH, q.FeetW, q.FeetH);
            }
            if (s.Soc.HasValue && s.Soc.Value > 0)
            {
                // a 1 px dark gap between rim and charge from 24 px up, like the glass edge
                int pad = S >= 24 ? 1 : 0;
                using (Region r = FillRows(g, s.Soc.Value, Accent(s, true), Rectangle.Inflate(q.InBottom, -pad, -pad), Rectangle.Inflate(q.InTop, -pad, -pad))) { }
            }
            Rectangle body = Rectangle.FromLTRB(q.Top.X, q.Top.Y, q.Top.Right, q.Bottom.Bottom);
            if (!s.Soc.HasValue) Sign(g, "?", body, S, GreyText);
            else if (s.Flow == Flow.Charging) Sign(g, "bolt", body, S, Color.White);
            else if (s.IsLow) Sign(g, "!", body, S, Color.White);
        }

        // ---------- B2 stacknum: same station, the number sits on the glass (black over the light, white over the glass) ----------

        static void StackNum(Graphics g, IconState s, int S)
        {
            float k = S / 16f;
            int t = S >= 32 ? 2 : 1;
            int bodyW = S;
            int x0 = 0;
            int feetH = Math.Max(1, R(k));
            int bodyH = S - feetH;
            Rectangle body = new Rectangle(x0, 0, bodyW, bodyH);
            Color rim = Rim(s);
            Module(g, body, t, rim);
            Rectangle inner = Rectangle.Inflate(body, -t, -t);
            using (SolidBrush rb = new SolidBrush(rim))
            {
                // two modules: a notch on each side at the seam (no line across the digits)
                int seamY = body.Y + bodyH / 2 - t / 2, nl = Math.Max(1, R(k));
                g.FillRectangle(rb, body.X + t, seamY, nl, t);
                g.FillRectangle(rb, body.Right - t - nl, seamY, nl, t);
                int fw = Math.Max(1, R(2 * k));
                g.FillRectangle(rb, body.X + t, S - feetH, fw, feetH);
                g.FillRectangle(rb, body.Right - t - fw, S - feetH, fw, feetH);
            }
            Region lit = new Region(Rectangle.Empty);
            if (s.Soc.HasValue && s.Soc.Value > 0)
            {
                lit.Dispose();
                lit = FillRows(g, s.Soc.Value, Accent(s, true), inner);
            }
            string txt = Text(s);
            Rectangle box = GapBox(txt, Rectangle.FromLTRB(body.X + t, body.Y + t, body.Right - t, body.Bottom - t), S, true);
            Color over = s.Soc.HasValue ? (s.IsLow ? Color.White : LightOn) : GreyText;
            // white digits over the glass, black digits over the lit part
            using (Region glassPart = new Region(box))
            {
                glassPart.Exclude(lit);
                g.SetClip(glassPart, CombineMode.Replace);
                Num.Draw(g, txt, box, over);
                g.SetClip(lit, CombineMode.Replace);
                Num.Draw(g, txt, box, Glass);
                g.ResetClip();
            }
            lit.Dispose();
        }

        // ---------- B3 column: four stacked modules light up from the bottom, big number beside ----------

        static void Column(Graphics g, IconState s, int S)
        {
            float k = S / 16f;
            int colW = R(4 * k);
            int gapX = Math.Max(1, R(k));
            int n = 4, sg = S >= 32 ? 2 : 1;
            int mh = (S - (n - 1) * sg) / n;
            int y0 = S - (n * mh + (n - 1) * sg);
            Rectangle[] mods = new Rectangle[n];   // bottom first
            for (int i = 0; i < n; i++)
                mods[i] = new Rectangle(0, S - (i + 1) * mh - i * sg, colW, mh);
            using (SolidBrush tb = new SolidBrush(Track(s)))
                foreach (Rectangle m in mods) g.FillRectangle(tb, m);
            if (s.Soc.HasValue && s.Soc.Value > 0)
                using (Region r = FillRows(g, s.Soc.Value, Accent(s, false), mods)) { }
            Rectangle box = Rectangle.FromLTRB(colW + gapX, y0 > 0 ? 0 : 0, S, S);
            Num.Draw(g, Text(s), box, NumberColor(s, false));
        }

        // ---------- B4 ring: power-button ring, the arc is the charge, number inside ----------

        static void Ring(Graphics g, IconState s, int S)
        {
            float k = S / 16f;
            float w = Math.Max(2f, (float)Math.Floor(2 * k));
            if (S == 24) w = 2.5f;
            RectangleF rc = new RectangleF(w / 2f, w / 2f, S - w, S - w);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            using (Pen tp = new Pen(Track(s), w)) g.DrawEllipse(tp, rc);
            if (s.Soc.HasValue && s.Soc.Value > 0)
            {
                float sweep = s.Soc.Value >= 100 ? 360f : Math.Max(12f, 360f * s.Soc.Value / 100f);
                using (Pen ap = new Pen(Accent(s, false), w))
                {
                    ap.StartCap = LineCap.Flat; ap.EndCap = LineCap.Flat;
                    if (sweep >= 360f) g.DrawEllipse(ap, rc);
                    else g.DrawArc(ap, rc, -90f, sweep);
                }
            }
            g.SmoothingMode = SmoothingMode.None;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            float inner = S - 2 * w;
            int bw = R(inner * 0.86f), bh = R(inner * 0.66f);
            Rectangle box = new Rectangle((S - bw) / 2, (S - bh) / 2, bw, bh);
            Num.Draw(g, Text(s), box, NumberColor(s, false));
        }

        // ---------- B5 glass: black glass of the station, white number, light strip of four segments below ----------

        static void GlassTile(Graphics g, IconState s, int S)
        {
            float k = S / 16f;
            int t = S >= 32 ? 2 : 1;
            int rr = Math.Max(2, R(2 * k));
            Rectangle tile = new Rectangle(0, 0, S, S);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            Color rim = s.LightTaskbar ? Color.FromArgb(255, 28, 29, 32) : (s.Soc.HasValue ? Color.FromArgb(255, 98, 102, 109) : Color.FromArgb(255, 78, 81, 86));
            using (GraphicsPath outer = RoundRect(new RectangleF(0, 0, S, S), rr))
            using (SolidBrush rb = new SolidBrush(rim)) g.FillPath(rb, outer);
            using (GraphicsPath inner = RoundRect(new RectangleF(t, t, S - 2 * t, S - 2 * t), Math.Max(1, rr - t)))
            using (SolidBrush gb = new SolidBrush(Glass)) g.FillPath(gb, inner);
            g.SmoothingMode = SmoothingMode.None;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            if (S >= 24)
                using (SolidBrush gl = new SolidBrush(Color.FromArgb(34, 255, 255, 255))) g.FillRectangle(gl, t + rr - 1, t, S - 2 * (t + rr - 1), 1);
            // segments
            int dh = S >= 32 ? 3 : 2;
            int sx = t + 1, ex = S - t - 1;            // [sx, ex)
            int dy = S - t - 1 - dh;
            int n = 4, sg = S >= 32 ? 2 : 1;
            int W = ex - sx, segTotal = W - (n - 1) * sg;
            int lit = !s.Soc.HasValue ? 0 : s.Soc.Value >= 100 ? segTotal : (int)Math.Round(segTotal * s.Soc.Value / 100.0);
            if (s.Soc.HasValue && s.Soc.Value > 0 && lit == 0) lit = 1;
            int x = sx, acc = 0;
            using (SolidBrush dim = new SolidBrush(GlassDim))
            using (SolidBrush on = new SolidBrush(Accent(s, true)))
                for (int i = 0; i < n; i++)
                {
                    int w = (segTotal * (i + 1)) / n - (segTotal * i) / n;
                    g.FillRectangle(dim, x, dy, w, dh);
                    int l = Math.Max(0, Math.Min(w, lit - acc));
                    if (l > 0) g.FillRectangle(on, x, dy, l, dh);
                    acc += w; x += w + sg;
                }
            Rectangle box = GapBox(Text(s), Rectangle.FromLTRB(t, t, S - t, dy - 1), S, false);
            Num.Draw(g, Text(s), box, NumberColor(s, true));
        }

        // digits inside the station glass: a gap to the walls (1 px, 2 px from 30 px); "100" too low -> no side gap
        static Rectangle GapBox(string txt, Rectangle box, int S, bool bottom)
        {
            int g = S >= 30 ? 2 : 1;
            Rectangle b1 = Rectangle.FromLTRB(box.Left + g, box.Top + g, box.Right - g, box.Bottom - (bottom ? g : 0));
            if (txt.StartsWith("100") && Num.Height(txt, b1) < 5)
            {
                Rectangle b2 = Rectangle.FromLTRB(box.Left, b1.Top, box.Right, b1.Bottom);
                if (Num.Height(txt, b2) > Num.Height(txt, b1)) return b2;
            }
            return b1;
        }

        static GraphicsPath RoundRect(RectangleF r, float rad)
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

        // ---------- signs: bolt (charging), ! (low), ? (no connection) with a dark outline ----------

        static void Sign(Graphics g, string kind, Rectangle body, int S, Color c)
        {
            if (kind == "?")
            {
                Rectangle box = Rectangle.Inflate(body, -Math.Max(1, S / 10), -Math.Max(1, S / 16));
                Num.Draw(g, "?", box, c);
                return;
            }
            float k = S / 16f;
            float h = body.Height * (kind == "!" ? 0.62f : 0.80f);
            float w = kind == "!" ? Math.Max(2f, (float)Math.Round(2 * k)) : h * 0.72f;
            float cx = body.X + body.Width / 2f, cy = body.Y + body.Height / 2f;
            RectangleF r = new RectangleF((float)Math.Round(cx - w / 2f), (float)Math.Round(cy - h / 2f), w, (float)Math.Round(h));
            using (GraphicsPath p = new GraphicsPath())
            {
                if (kind == "bolt")
                {
                    PointF[] u = { new PointF(.52f, 0f), new PointF(.06f, .57f), new PointF(.44f, .57f), new PointF(.30f, 1f), new PointF(.94f, .40f), new PointF(.56f, .40f), new PointF(.76f, 0f) };
                    PointF[] pts = new PointF[u.Length];
                    for (int i = 0; i < u.Length; i++) pts[i] = new PointF(r.X + u[i].X * r.Width, r.Y + u[i].Y * r.Height);
                    p.AddPolygon(pts);
                }
                else
                {
                    float dot = (float)Math.Max(2, Math.Round(2 * k));
                    float gap = Math.Max(1f, (float)Math.Round(k));
                    p.AddRectangle(new RectangleF(r.X, r.Y, r.Width, r.Height - dot - gap));
                    p.AddRectangle(new RectangleF(r.X, r.Bottom - dot, r.Width, dot));
                }
                g.SmoothingMode = kind == "bolt" ? SmoothingMode.AntiAlias : SmoothingMode.None;
                g.PixelOffsetMode = kind == "bolt" ? PixelOffsetMode.HighQuality : PixelOffsetMode.Half;
                using (Pen o = new Pen(Color.FromArgb(220, 8, 9, 11), 2f * Math.Max(1f, (float)Math.Floor(k))))
                {
                    o.LineJoin = LineJoin.Miter;
                    g.DrawPath(o, p);
                }
                using (SolidBrush b = new SolidBrush(c)) g.FillPath(b, p);
                g.SmoothingMode = SmoothingMode.None;
                g.PixelOffsetMode = PixelOffsetMode.Half;
            }
        }
    }

    // Digits for 16-32 px: hinted (GridFit) Segoe UI Bold, Bahnschrift condensed when "100" does not fit.
    // Fitted by real pixel bounds, placed on whole pixels -> crisp at 100 %.
    static class Num
    {
        static readonly string[] Fams = { "Segoe UI", "Bahnschrift SemiBold SemiConden", "Bahnschrift SemiBold Condensed" };
        static readonly FontStyle[] Sty = { FontStyle.Bold, FontStyle.Regular, FontStyle.Regular };
        static readonly Dictionary<string, Pick> cache = new Dictionary<string, Pick>();

        class Pick { public int Fam; public float Em; public Rectangle Bounds; }

        static bool Has(int fam)
        {
            try { using (FontFamily f = new FontFamily(Fams[fam])) return true; } catch { return false; }
        }

        static void Render(Graphics g, string t, int fam, float em, Color c, float x, float y)
        {
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            FontFamily ff;
            try { ff = new FontFamily(Fams[fam]); } catch { ff = FontFamily.GenericSansSerif; }
            using (ff)
            using (Font f = new Font(ff, em, Sty[fam], GraphicsUnit.Pixel))
            using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
            using (SolidBrush b = new SolidBrush(c))
                g.DrawString(t, f, b, x, y, sf);
        }

        static Bitmap Canvas(string t, float em) { return new Bitmap((int)(em * (t.Length + 2)) + 8, (int)(em * 2) + 8, PixelFormat.Format32bppArgb); }

        static Rectangle Measure(string t, int fam, float em)
        {
            using (Bitmap b = Canvas(t, em))
            {
                using (Graphics g = Graphics.FromImage(b)) Render(g, t, fam, em, Color.White, em * 0.5f, em * 0.25f);
                return AlphaBounds(b);
            }
        }

        static Rectangle AlphaBounds(Bitmap b)
        {
            BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
            try
            {
                byte[] row = new byte[b.Width * 4];
                for (int y = 0; y < b.Height; y++)
                {
                    System.Runtime.InteropServices.Marshal.Copy(new IntPtr(d.Scan0.ToInt64() + (long)y * d.Stride), row, 0, row.Length);
                    for (int x = 0; x < b.Width; x++)
                        if (row[x * 4 + 3] > 10)
                        {
                            if (x < minX) minX = x; if (x > maxX) maxX = x;
                            if (y < minY) minY = y; if (y > maxY) maxY = y;
                        }
                }
            }
            finally { b.UnlockBits(d); }
            return maxX < 0 ? Rectangle.Empty : Rectangle.FromLTRB(minX, minY, maxX + 1, maxY + 1);
        }

        // largest em of family `fam` with text inside maxW x maxH
        static Pick Largest(string t, int fam, int maxW, int maxH)
        {
            Pick best = null;
            for (float em = maxH * 1.6f; em >= 4f; em -= 0.25f)
            {
                Rectangle r = Measure(t, fam, em);
                if (r.Width <= maxW && r.Height <= maxH) { best = new Pick { Fam = fam, Em = em, Bounds = r }; break; }
            }
            return best;
        }

        static Pick Fit(string t, int maxW, int maxH)
        {
            string key = t + "|" + maxW + "|" + maxH;
            Pick p;
            if (cache.TryGetValue(key, out p)) return p;
            // cap height is set by "88" in Segoe UI Bold: "7" and "66" are the same height, "100" goes condensed
            Pick refp = Largest("88", 0, maxW, maxH) ?? new Pick { Fam = 0, Em = maxH, Bounds = new Rectangle(0, 0, maxW, maxH) };
            int capH = refp.Bounds.Height;
            Rectangle r0 = Measure(t, 0, refp.Em);
            if (r0.Width <= maxW) p = new Pick { Fam = 0, Em = refp.Em, Bounds = r0 };
            else
            {
                p = null;
                for (int fam = 1; fam < Fams.Length; fam++)
                {
                    if (!Has(fam)) continue;
                    Pick c = Largest(t, fam, maxW, capH);
                    if (c != null && (p == null || c.Bounds.Height > p.Bounds.Height)) p = c;
                }
                if (p == null) p = Largest(t, 0, maxW, maxH);
            }
            cache[key] = p;
            return p;
        }

        public static int Height(string t, Rectangle box)
        {
            if (box.Width < 3 || box.Height < 3) return 0;
            Pick p = Fit(t, box.Width, box.Height);
            return p == null ? 0 : p.Bounds.Height;
        }

        public static void Draw(Graphics g, string t, Rectangle box, Color c)
        {
            if (box.Width < 3 || box.Height < 3) return;
            Pick p = Fit(t, box.Width, box.Height);
            if (p == null) return;
            using (Bitmap b = Canvas(t, p.Em))
            {
                using (Graphics bg = Graphics.FromImage(b)) Render(bg, t, p.Fam, p.Em, c, p.Em * 0.5f, p.Em * 0.25f);
                Rectangle src = p.Bounds;
                int x = box.X + (box.Width - src.Width) / 2;
                int y = box.Y + (box.Height - src.Height + 1) / 2;
                InterpolationMode im = g.InterpolationMode; PixelOffsetMode pm = g.PixelOffsetMode;
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(b, new Rectangle(x, y, src.Width, src.Height), src, GraphicsUnit.Pixel);
                g.InterpolationMode = im; g.PixelOffsetMode = pm;
            }
        }
    }
}

// ======================= общая точка входа =======================

namespace MarstekTray
{
    static class Znachki
    {
        // 5 значков набора A, затем 5 набора B. «column» был в обоих наборах: у B он здесь «modules».
        public static readonly string[] Keys = { "classic", "side", "column", "digits", "battery",
                                                 "glass", "modules", "stack", "stacknum", "ring" };

        // en, uk, pl, de — в порядке Keys
        static readonly string[][] Names = {
            new[] { "Classic",             "Класика",           "Klasyczna",       "Klassisch" },
            new[] { "Battery and number",  "Батарейка і цифра", "Bateria i liczba", "Batterie und Zahl" },
            new[] { "Column",              "Стовпчик",          "Słupek",          "Säule" },
            new[] { "Big number",          "Велика цифра",      "Duża liczba",     "Große Zahl" },
            new[] { "Battery only",        "Лише батарейка",    "Sama bateria",    "Nur Batterie" },
            new[] { "Black glass",         "Чорне скло",        "Czarne szkło",    "Schwarzes Glas" },
            new[] { "Modules and number",  "Модулі і цифра",    "Moduły i liczba", "Module und Zahl" },
            new[] { "Station",             "Станція",           "Stacja",          "Station" },
            new[] { "Station with number", "Станція з цифрою",  "Stacja z liczbą", "Station mit Zahl" },
            new[] { "Ring",                "Кільце",            "Pierścień",       "Ring" },
        };

        static readonly string[] Langs = { "en", "uk", "pl", "de" };

        // неизвестный язык -> en; неизвестный ключ -> сам ключ
        public static string Name(string key, string lang)
        {
            int i = Array.IndexOf(Keys, key);
            if (i < 0) return key;
            return Names[i][Math.Max(0, Array.IndexOf(Langs, lang))];
        }

        // свои значки из конструктора: "my:<id>" -> spec (MoiZnachki, znachki.json); Phase — «по черзі з цифрою» (0 / 1, меняет таймер 2 с)
        public static int Phase;
        public static bool Exists(string key) { return Array.IndexOf(Keys, key) >= 0 || MoiZnachki.Spec(key) != null; }

        // неизвестный ключ -> первый значок; offline или soc == null -> «нет связи».
        // Bitmap освобождает вызывающий.
        public static Bitmap Draw(string key, int? soc, bool charging, bool discharging, int low, bool offline, int size, bool lightTaskbar)
        {
            Dictionary<string, object> my = MoiZnachki.Spec(key);
            if (my != null) return Sborka.Draw(my, offline ? null : soc, charging, discharging, low, offline, size, lightTaskbar, Phase);
            if (Array.IndexOf(Keys, key) < 0) key = Keys[0];
            if (offline) soc = null;
            if (Array.IndexOf(ZnachkiA.IconsA.StyleKeys, key) >= 0)
                return ZnachkiA.IconsA.Draw(ZnachkiA.IconsA.ParseStyle(key), soc,
                    ZnachkiA.IconsA.StateOf(soc, charging, low), size, lightTaskbar);
            ZnachkiB.IconState s = new ZnachkiB.IconState
            {
                Soc = soc,
                Flow = !soc.HasValue ? ZnachkiB.Flow.Idle
                     : charging ? ZnachkiB.Flow.Charging
                     : discharging ? ZnachkiB.Flow.Discharging : ZnachkiB.Flow.Idle,
                Low = low,
                LightTaskbar = lightTaskbar
            };
            return ZnachkiB.IconsB.Draw(key == "modules" ? "column" : key, s, size);
        }

        // Windows «SystemUsesLightTheme»
        public static bool LightTaskbar() { return ZnachkiA.IconsA.LightTaskbar(); }
    }
}
