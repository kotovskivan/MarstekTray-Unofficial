// Marstek Tray (unofficial) — свой значок из частей (конструктор в «Налаштуваннях»). Рисует spec (JSON из окна) так же,
// как konstruktor/render.js рисует превью: сетка 16 px масштабируется (R), пиксельные цифры до 21 px, контур без угловых пикселей,
// заливка целыми рядами, цифра с зазором от стенок, знак не выбивает цифру. Готовые 10 значков рисует прежний код (Znachki.cs).
// C# 5 (csc из .NET Framework 4.x).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;

namespace MarstekTray
{
    static class Sborka
    {
        // ---------------- small geometry ----------------
        struct Rc
        {
            public int X, Y, W, H;
            public Rc(int x, int y, int w, int h) { X = x; Y = y; W = w; H = h; }
            public Rc Inset(int d) { return new Rc(X + d, Y + d, W - 2 * d, H - 2 * d); }
            public int R { get { return X + W; } }
            public int B { get { return Y + H; } }
        }

        static int R(int n, double v) { return (int)Math.Floor(v * n / 16.0 + 0.5 + 1e-9); }
        static int Part(int total, int pct) { return pct <= 0 ? 0 : Math.Max(1, (int)Math.Floor(total * pct / 100.0 + 0.5)); }

        // ---------------- spec access (Dictionary from JavaScriptSerializer) ----------------
        static Dictionary<string, object> Sec(Dictionary<string, object> s, string k)
        {
            object o; return s != null && s.TryGetValue(k, out o) ? o as Dictionary<string, object> ?? new Dictionary<string, object>() : new Dictionary<string, object>();
        }
        static object Val(Dictionary<string, object> d, string k) { object o; return d.TryGetValue(k, out o) ? o : null; }
        static string Str(Dictionary<string, object> d, string k, string def)
        {
            object o = Val(d, k);
            if (o == null) return def;
            if (o is string) return (string)o;
            if (o is bool) return (bool)o ? "true" : "false";
            return Convert.ToString(o, CultureInfo.InvariantCulture);
        }
        static double Num(Dictionary<string, object> d, string k, double def)
        {
            object o = Val(d, k);
            if (o == null || o is bool) return def;
            double v;
            return double.TryParse(Convert.ToString(o, CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : def;
        }
        static bool Bool(Dictionary<string, object> d, string k, bool def)
        {
            object o = Val(d, k);
            if (o is bool) return (bool)o;
            if (o == null) return def;
            string s = Convert.ToString(o, CultureInfo.InvariantCulture);
            return s == "1" || s == "true";
        }

        // ---------------- colors ----------------
        // "#rrggbb", "#rrggbbaa", "dark/light", "auto" (taskbar ink), "none"; a field may be {c, r: [{w, v, c}]}
        static Color? Hex(string s)
        {
            s = (s ?? "").Trim();
            if (s.Length == 4 && s[0] == '#') s = "#" + s[1] + s[1] + s[2] + s[2] + s[3] + s[3];
            if (s.Length != 7 && s.Length != 9 || s[0] != '#') return null;
            int v;
            if (!int.TryParse(s.Substring(1, 6), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v)) return null;
            int a = 255;
            if (s.Length == 9 && !int.TryParse(s.Substring(7, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out a)) return null;
            return Color.FromArgb(a, (v >> 16) & 255, (v >> 8) & 255, v & 255);
        }
        static Color? One(string s, bool light)
        {
            if (string.IsNullOrEmpty(s) || s == "none") return null;
            if (s == "auto") s = "#ffffff/#181818";
            string[] p = s.Split('/');
            return Hex(light && p.Length > 1 && p[1].Length > 0 ? p[1] : p[0]);
        }

        class St { public string State; public int Soc, Low; public bool Light; }

        static bool RuleOk(Dictionary<string, object> r, St x)
        {
            string w = Str(r, "w", "");
            if (w == "chg") return x.State == "chg";
            if (w == "dis") return x.State == "dis";
            if (w == "off") return x.State == "off";
            if (x.State == "off") return false;
            string vs = Str(r, "v", "low");
            double v = vs == "low" ? x.Low : vs == "low10" ? x.Low + 10 : Num(r, "v", x.Low);
            return w == "le" ? x.Soc <= v : x.Soc >= v;
        }
        static Color? Res(object f, St x)
        {
            if (f == null) return null;
            string s = f as string;
            if (s != null) return One(s, x.Light);
            Dictionary<string, object> d = f as Dictionary<string, object>;
            if (d == null) return null;
            IEnumerable rules = Val(d, "r") as IEnumerable;
            if (rules != null)
                foreach (object o in rules)
                {
                    Dictionary<string, object> r = o as Dictionary<string, object>;
                    if (r != null && RuleOk(r, x)) return One(Str(r, "c", ""), x.Light);
                }
            return One(Str(d, "c", ""), x.Light);
        }

        static double Lum(Color c)
        {
            Func<double, double> f = delegate(double v) { v /= 255; return v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4); };
            return 0.2126 * f(c.R) + 0.7152 * f(c.G) + 0.0722 * f(c.B);
        }
        static double Contrast(Color a, Color b) { double x = Lum(a), y = Lum(b); return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05); }
        static Color Over(Color c, Color bg)
        {
            double a = c.A / 255.0;
            return Color.FromArgb(255, (int)Math.Round(c.R * a + bg.R * (1 - a)), (int)Math.Round(c.G * a + bg.G * (1 - a)), (int)Math.Round(c.B * a + bg.B * (1 - a)));
        }
        static readonly Color Under = Color.FromArgb(255, 20, 20, 22);
        static readonly Color DarkInk = Color.FromArgb(255, 11, 12, 15), WhiteInk = Color.FromArgb(255, 244, 244, 244);

        // ---------------- masks ----------------
        class Mask
        {
            public readonly int N; public readonly double[] V;
            public Mask(int n) { N = n; V = new double[n * n]; }
            public void Set(int x, int y, double v) { if (x >= 0 && y >= 0 && x < N && y < N) V[y * N + x] = v; }
        }
        static Mask RectMask(int n, Rc r) { Mask m = new Mask(n); for (int y = r.Y; y < r.B; y++) for (int x = r.X; x < r.R; x++) m.Set(x, y, 1); return m; }
        static Mask Dil(Mask m)
        {
            int n = m.N; Mask d = new Mask(n);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    double v = 0;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int xx = x + dx, yy = y + dy;
                            if (xx >= 0 && yy >= 0 && xx < n && yy < n) v = Math.Max(v, m.V[yy * n + xx]);
                        }
                    d.V[y * n + x] = v;
                }
            return d;
        }
        static Mask Shift(Mask m, int dx, int dy)
        {
            if (dx == 0 && dy == 0) return m;
            int n = m.N; Mask o = new Mask(n);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { double v = m.V[y * n + x]; if (v > 0) o.Set(x + dx, y + dy, v); }
            return o;
        }
        static bool InkBox(Mask m, out Rc r)
        {
            int n = m.N, x0 = int.MaxValue, y0 = int.MaxValue, x1 = -1, y1 = -1;
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) if (m.V[y * n + x] > 0.25) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
            r = x1 < 0 ? new Rc() : new Rc(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
            return x1 >= 0;
        }
        static Mask FromBitmap(Bitmap b, int n)
        {
            Mask m = new Mask(n);
            BitmapData d = b.LockBits(new Rectangle(0, 0, n, n), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                byte[] row = new byte[n * 4];
                for (int y = 0; y < n; y++)
                {
                    System.Runtime.InteropServices.Marshal.Copy(new IntPtr(d.Scan0.ToInt64() + (long)y * d.Stride), row, 0, row.Length);
                    for (int x = 0; x < n; x++) m.V[y * n + x] = row[x * 4 + 3] / 255.0;
                }
            }
            finally { b.UnlockBits(d); }
            return m;
        }
        delegate void PathDraw(Graphics g);
        static Mask PathMask(int n, PathDraw fn)
        {
            using (Bitmap b = new Bitmap(n, n, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(b))
                {
                    g.Clear(Color.Transparent);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    fn(g);
                }
                return FromBitmap(b, n);
            }
        }
        static GraphicsPath RoundRect(float x, float y, float w, float h, float r)
        {
            GraphicsPath p = new GraphicsPath();
            r = Math.Max(0, Math.Min(r, Math.Min(w, h) / 2));
            if (r <= 0) { p.AddRectangle(new RectangleF(x, y, w, h)); return p; }
            float d = 2 * r;
            p.AddArc(x, y, d, d, 180, 90); p.AddArc(x + w - d, y, d, d, 270, 90);
            p.AddArc(x + w - d, y + h - d, d, d, 0, 90); p.AddArc(x, y + h - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        // ---------------- canvas (straight alpha, as Canvas in Znachki.cs) ----------------
        class Cv
        {
            public readonly int N; readonly double[] a, r, g, b;
            public Cv(int n) { N = n; a = new double[n * n]; r = new double[n * n]; g = new double[n * n]; b = new double[n * n]; }
            public void OverPx(int i, Color c, double cov)
            {
                double sa = c.A / 255.0 * cov; if (sa <= 0) return;
                double da = a[i] * (1 - sa), oa = sa + da;
                r[i] = (c.R / 255.0 * sa + r[i] * da) / oa; g[i] = (c.G / 255.0 * sa + g[i] * da) / oa; b[i] = (c.B / 255.0 * sa + b[i] * da) / oa; a[i] = oa;
            }
            public void Fill(Rc rc, Color? c)
            {
                if (!c.HasValue) return;
                for (int y = Math.Max(0, rc.Y); y < Math.Min(N, rc.B); y++) for (int x = Math.Max(0, rc.X); x < Math.Min(N, rc.R); x++) OverPx(y * N + x, c.Value, 1);
            }
            public void Ring(Rc rc, int t, Color? c)
            {
                if (!c.HasValue) return;
                for (int y = rc.Y; y < rc.B; y++)
                    for (int x = rc.X; x < rc.R; x++)
                    {
                        if (x < 0 || y < 0 || x >= N || y >= N) continue;
                        bool edge = x < rc.X + t || x >= rc.R - t || y < rc.Y + t || y >= rc.B - t;
                        bool corner = (x == rc.X || x == rc.R - 1) && (y == rc.Y || y == rc.B - 1);
                        if (corner) { a[y * N + x] = 0; continue; }
                        if (edge) OverPx(y * N + x, c.Value, 1);
                    }
            }
            public void Paint(Mask m, Color? c) { if (!c.HasValue) return; for (int i = 0; i < m.V.Length; i++) if (m.V[i] > 0) OverPx(i, c.Value, m.V[i]); }
            public void Paint2(Mask m, Color? cOut, bool[] zone, Color? cIn)
            {
                for (int i = 0; i < m.V.Length; i++)
                    if (m.V[i] > 0) { Color? c = zone != null && zone[i] ? cIn : cOut; if (c.HasValue) OverPx(i, c.Value, m.V[i]); }
            }
            public void Knock(Mask m) { for (int i = 0; i < a.Length; i++) a[i] *= 1 - m.V[i]; }
            public Bitmap ToBitmap()
            {
                Bitmap bm = new Bitmap(N, N, PixelFormat.Format32bppArgb);
                BitmapData d = bm.LockBits(new Rectangle(0, 0, N, N), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                try
                {
                    byte[] row = new byte[N * 4];
                    for (int y = 0; y < N; y++)
                    {
                        for (int x = 0; x < N; x++)
                        {
                            int i = y * N + x;
                            row[x * 4] = B255(b[i]); row[x * 4 + 1] = B255(g[i]); row[x * 4 + 2] = B255(r[i]); row[x * 4 + 3] = B255(a[i]);
                        }
                        System.Runtime.InteropServices.Marshal.Copy(row, 0, new IntPtr(d.Scan0.ToInt64() + (long)y * d.Stride), row.Length);
                    }
                }
                finally { bm.UnlockBits(d); }
                return bm;
            }
            static byte B255(double v) { return (byte)Math.Max(0, Math.Min(255, (int)Math.Round(v * 255))); }
        }

        // ---------------- pixel font (as Znachki.cs) + 3x5 + percent ----------------
        static readonly string[] W5x9 = { ".###./#...#/#...#/#...#/#...#/#...#/#...#/#...#/.###.", "..#../.##../#.#../..#../..#../..#../..#../..#../#####", ".###./#...#/....#/....#/...#./..#../.#.../#..../#####", ".###./#...#/....#/....#/..##./....#/....#/#...#/.###.", "#...#/#...#/#...#/#...#/#####/....#/....#/....#/....#", "#####/#..../#..../####./....#/....#/....#/#...#/.###.", ".###./#..../#..../####./#...#/#...#/#...#/#...#/.###.", "#####/....#/....#/...#./...#./..#../..#../..#../..#..", ".###./#...#/#...#/#...#/.###./#...#/#...#/#...#/.###.", ".###./#...#/#...#/#...#/.####/....#/....#/....#/.###." };
        static readonly string[] W4x7 = { ".##./#..#/#..#/#..#/#..#/#..#/.##.", "..#./.##./..#./..#./..#./..#./..#.", ".##./#..#/...#/..#./.#../#.../####", ".##./#..#/...#/.##./...#/#..#/.##.", "#..#/#..#/#..#/####/...#/...#/...#", "####/#.../###./...#/...#/#..#/.##.", ".##./#.../#.../###./#..#/#..#/.##.", "####/...#/...#/..#./..#./.#../.#..", ".##./#..#/#..#/.##./#..#/#..#/.##.", ".##./#..#/#..#/.###/...#/...#/.##." };
        static readonly string[] N3x7 = { "###/#.#/#.#/#.#/#.#/#.#/###", ".#/##/.#/.#/.#/.#/.#", "###/..#/..#/###/#../#../###", "###/..#/..#/###/..#/..#/###", "#.#/#.#/#.#/###/..#/..#/..#", "###/#../#../###/..#/..#/###", "###/#../#../###/#.#/#.#/###", "###/..#/..#/..#/.#./.#./.#.", "###/#.#/#.#/###/#.#/#.#/###", "###/#.#/#.#/###/..#/..#/###" };
        static readonly string[] N3x5 = { "###/#.#/#.#/#.#/###", ".#/##/.#/.#/.#", "###/..#/###/#../###", "###/..#/###/..#/###", "#.#/#.#/###/..#/..#", "###/#../###/..#/###", "###/#../###/#.#/###", "###/..#/..#/.#./.#.", "###/#.#/###/#.#/###", "###/#.#/###/..#/###" };
        static readonly Dictionary<int, string> Q = new Dictionary<int, string> { { 5, "###/..#/.##/.../.#." }, { 9, ".###./#...#/....#/...#./..#../..#../...../..#../..#.." }, { 7, ".##./#..#/...#/..#./.#../..../.#.." }, { 3, "###/..#/..#/.##/.#./.../.#." } };
        static readonly Dictionary<int, string> E = new Dictionary<int, string> { { 5, "#/#/#/./#" }, { 9, "#/#/#/#/#/#/./#/#" }, { 7, "#/#/#/#/#/./#" }, { 3, "#/#/#/#/#/./#" } };
        static readonly Dictionary<int, string> P = new Dictionary<int, string> { { 5, "#.#/..#/.#./#../#.#" }, { 9, "##..#/##..#/...#./...#./..#../.#.../.#.../#..##/#..##" }, { 7, "##.#/##.#/..#./.#../.#../#.##/#.##" }, { 3, "#.#/..#/.#./.#./.#./#../#.#" } };
        static string Glyph(char ch, int f)
        {
            if (ch >= '0' && ch <= '9') { int d = ch - '0'; return f == 9 ? W5x9[d] : f == 7 ? W4x7[d] : f == 5 ? N3x5[d] : N3x7[d]; }
            string s;
            if (ch == '?') return Q.TryGetValue(f, out s) ? s : null;
            if (ch == '!') return E.TryGetValue(f, out s) ? s : null;
            if (ch == '%') return P.TryGetValue(f, out s) ? s : null;
            return null;
        }

        class Txt { public Mask M; public int H; public bool Vec; }

        static Txt PixelText(string s, Rc box, int n, int[] fonts, int maxK)
        {
            int bk = 0, bh = 0, bw = 0; List<string[]> bg = null;
            for (int k = maxK; k >= 1; k--)
                foreach (int f in fonts)
                {
                    int h = (f == 3 ? 7 : f) * k;
                    if (h > box.H) continue;
                    List<string[]> g = new List<string[]>(); int w = 0; bool ok = true;
                    for (int i = 0; i < s.Length; i++)
                    {
                        string gl = Glyph(s[i], f);
                        if (gl == null) { ok = false; break; }
                        g.Add(gl.Split('/'));
                        w += g[i][0].Length * k + (i > 0 ? k : 0);
                    }
                    if (!ok || w > box.W) continue;
                    if (bg == null || h > bh) { bk = k; bh = h; bw = w; bg = g; }
                    break;
                }
            if (bg == null) return null;
            Mask m = new Mask(n);
            int x = box.X + FloorDiv(box.W - bw, 2), y0 = box.Y + FloorDiv(box.H - bh + 1, 2);
            foreach (string[] rows in bg)
            {
                for (int r = 0; r < rows.Length; r++)
                    for (int c = 0; c < rows[r].Length; c++)
                        if (rows[r][c] == '#') for (int dy = 0; dy < bk; dy++) for (int dx = 0; dx < bk; dx++) m.Set(x + c * bk + dx, y0 + r * bk + dy, 1);
                x += rows[0].Length * bk + bk;
            }
            return new Txt { M = m, H = bh };
        }
        static int FloorDiv(int a, int b) { return (int)Math.Floor(a / (double)b); }

        // ---------------- fonts ----------------
        static readonly Dictionary<string, bool> famOk = new Dictionary<string, bool>();
        static bool Has(string name)
        {
            bool ok;
            lock (famOk)
            {
                if (famOk.TryGetValue(name, out ok)) return ok;
                try { using (FontFamily f = new FontFamily(name)) ok = f.Name.Equals(name, StringComparison.OrdinalIgnoreCase); } catch { ok = false; }
                famOk[name] = ok;
            }
            return ok;
        }
        // family name + style for the window's font / weight choice
        static void PickFont(string fam, int weight, out string name, out FontStyle style)
        {
            style = FontStyle.Regular;
            if (fam == "black") { name = Has("Arial Black") ? "Arial Black" : "Segoe UI Black"; if (!Has(name)) { name = "Segoe UI"; style = FontStyle.Bold; } return; }
            if (fam == "mono") { name = Has("Consolas") ? "Consolas" : "Courier New"; style = weight >= 600 ? FontStyle.Bold : FontStyle.Regular; return; }
            if (fam == "bahn")
            {
                string[] c = weight >= 600 ? new[] { "Bahnschrift SemiBold SemiConden", "Bahnschrift SemiBold", "Bahnschrift" } : new[] { "Bahnschrift SemiCondensed", "Bahnschrift" };
                foreach (string x in c) if (Has(x)) { name = x; if (x == "Bahnschrift" && weight >= 600) style = FontStyle.Bold; return; }
            }
            if (weight >= 700) { name = "Segoe UI"; style = FontStyle.Bold; return; }
            if (weight >= 600 && Has("Segoe UI Semibold")) { name = "Segoe UI Semibold"; return; }
            name = "Segoe UI";
        }

        // outline at the 100 px reference: exact path bounds
        static GraphicsPath TextPath(string s, string fam, int weight)
        {
            string name; FontStyle st; PickFont(fam, weight, out name, out st);
            FontFamily ff;
            try { ff = new FontFamily(name); } catch { ff = FontFamily.GenericSansSerif; }
            GraphicsPath p = new GraphicsPath();
            using (ff)
            using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
                p.AddString(s, ff, (int)st, 100f, PointF.Empty, sf);
            return p;
        }

        // under 10 px: the scaled outline (as Mask.Vector / render.js vecText1); "even" = as tall as "88" fitting the box
        static Txt VecText1(string s, Rc box, int n, string fam, int weight, bool even)
        {
            using (GraphicsPath p = TextPath(s, fam, weight))
            {
                RectangleF bb = p.GetBounds();
                if (bb.Height <= 0 || bb.Width <= 0) return new Txt { M = new Mask(n), H = 0, Vec = true };
                double sy = box.H / bb.Height, sx = sy;
                const double squeeze = 0.78;
                if (even)
                {
                    RectangleF r;
                    using (GraphicsPath p88 = TextPath("88", fam, weight)) r = p88.GetBounds();
                    double k88 = Math.Min(box.H / r.Height, box.W / r.Width);
                    sy = sx = Math.Floor(r.Height * k88) / bb.Height;
                    if (bb.Width * sx > box.W) sx = box.W / bb.Width;
                }
                else if (bb.Width * sx > box.W) { sx = box.W / bb.Width; if (sx < sy * squeeze) sy = sx / squeeze; }
                int h = Math.Max(1, (int)Math.Floor(bb.Height * sy)); sy = h / bb.Height;
                double w = bb.Width * sx;
                double ox = Math.Round(box.X + (box.W - w) / 2); int oy = box.Y + FloorDiv(box.H - h + 1, 2);
                using (Matrix m = new Matrix())
                {
                    m.Translate((float)ox, oy); m.Scale((float)sx, (float)sy); m.Translate(-bb.X, -bb.Y);
                    p.Transform(m);
                }
                Mask mk = PathMask(n, delegate(Graphics g) { g.FillPath(Brushes.White, p); });
                return new Txt { M = mk, H = h, Vec = true };
            }
        }
        static Txt VecTextOld(string s, Rc box, int n, string fam, int weight, bool even, bool strict)
        {
            if (!strict) return VecText1(s, box, n, fam, weight, even);
            Rc b = box; Txt t = null;
            for (int i = 0; i < 4; i++)
            {
                t = VecText1(s, b, n, fam, weight, even);
                int x0 = int.MaxValue, y0 = int.MaxValue, x1 = -1, y1 = -1;
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) if (t.M.V[y * n + x] > 0.2) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
                int ox = Math.Max(0, Math.Max(box.X - x0, x1 - (box.R - 1))), oy = Math.Max(0, Math.Max(box.Y - y0, y1 - (box.B - 1)));
                if (x1 < 0 || (ox == 0 && oy == 0)) break;
                b = new Rc(b.X + (ox > 0 ? 1 : 0), b.Y + (oy > 0 ? 1 : 0), Math.Max(2, b.W - (ox > 0 ? 2 : 0)), Math.Max(2, b.H - (oy > 0 ? 2 : 0)));
            }
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) if (x < box.X || x >= box.R || y < box.Y || y >= box.B) t.M.V[y * n + x] = 0;
            return t;
        }

        // 10 px and up: drawn at a real font size, hinted (GridFit), never stretched in height (as Num in Znachki.cs);
        // up to 22 % narrower before it gets lower. Cached per text / box.
        class Ink { public int W, H; public double[] A; }
        static Ink InkAt(string s, string fam, int weight, float em, float sx)
        {
            string name; FontStyle st; PickFont(fam, weight, out name, out st);
            int W = (int)Math.Ceiling(em * (s.Length + 1)) + 8, H = (int)Math.Ceiling(em * 1.6) + 8;
            using (Bitmap b = new Bitmap(W, H, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(b))
                {
                    g.Clear(Color.Transparent);
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    FontFamily ff;
                    try { ff = new FontFamily(name); } catch { ff = FontFamily.GenericSansSerif; }
                    using (ff)
                    using (Font f = new Font(ff, em, st, GraphicsUnit.Pixel))
                    using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
                    {
                        g.TranslateTransform(4, 4);
                        g.ScaleTransform(sx, 1);
                        g.DrawString(s, f, Brushes.White, 0, em * 0.1f, sf);
                    }
                }
                BitmapData d = b.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                byte[] px = new byte[d.Stride * H];
                try { System.Runtime.InteropServices.Marshal.Copy(d.Scan0, px, 0, px.Length); }
                finally { b.UnlockBits(d); }
                int st2 = d.Stride, x0 = int.MaxValue, y0 = int.MaxValue, x1 = -1, y1 = -1;
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) if (px[y * st2 + x * 4 + 3] > 10) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
                if (x1 < 0) return null;
                Ink k = new Ink { W = x1 - x0 + 1, H = y1 - y0 + 1 };
                k.A = new double[k.W * k.H];
                for (int y = 0; y < k.H; y++) for (int x = 0; x < k.W; x++) { int v = px[(y + y0) * st2 + (x + x0) * 4 + 3]; k.A[y * k.W + x] = v > 10 ? v / 255.0 : 0; }
                return k;
            }
        }
        static Ink Largest(string s, string fam, int weight, int maxW, int maxH)
        {
            Func<Ink, bool> ok = delegate(Ink r) { return r != null && r.H <= maxH && r.W * 0.78 <= maxW; };
            double lo = 3, hi = Math.Max(4, maxH * 1.7); float em0 = -1;
            for (int i = 0; i < 9; i++) { double em = (lo + hi) / 2; if (ok(InkAt(s, fam, weight, (float)em, 1))) { em0 = (float)em; lo = em; } else hi = em; }
            for (double em = Math.Floor(lo * 4) / 4 + 0.25; em <= hi; em += 0.25) { if (ok(InkAt(s, fam, weight, (float)em, 1))) em0 = (float)em; else break; }
            if (em0 < 0) return null;
            Ink k = InkAt(s, fam, weight, em0, 1);
            if (k.W > maxW)
            {
                float sx = maxW / (float)k.W;
                k = InkAt(s, fam, weight, em0, sx);
                if (k != null && k.W > maxW) k = InkAt(s, fam, weight, em0, sx * maxW / k.W);
            }
            return k != null && k.W <= maxW && k.H <= maxH ? k : null;
        }
        static readonly Dictionary<string, Ink> inkCache = new Dictionary<string, Ink>();
        static Txt VecText(string s, Rc box, int n, string fam, int weight, bool even, bool strict)
        {
            if (box.H < 10) return VecTextOld(s, box, n, fam, weight, even, strict);
            string key = s + "|" + fam + "|" + weight + "|" + box.W + "|" + box.H + "|" + (even ? 1 : 0);
            Ink p;
            lock (inkCache)
                if (!inkCache.TryGetValue(key, out p))
                {
                    int mh = box.H;
                    if (even) { Ink r = Largest("88", fam, weight, box.W, box.H); if (r != null) mh = r.H; }
                    p = Largest(s, fam, weight, box.W, mh) ?? Largest(s, fam, weight, box.W, box.H);
                    if (inkCache.Count > 2000) inkCache.Clear();
                    inkCache[key] = p;
                }
            if (p == null) return VecTextOld(s, box, n, fam, weight, even, strict);
            Mask m = new Mask(n);
            int x0 = box.X + FloorDiv(box.W - p.W, 2), y0 = box.Y + FloorDiv(box.H - p.H + 1, 2);
            for (int y = 0; y < p.H; y++) for (int x = 0; x < p.W; x++) { double v = p.A[y * p.W + x]; if (v > 0) m.Set(x0 + x, y0 + y, v); }
            return new Txt { M = m, H = p.H, Vec = true };
        }

        // ---------------- signs ----------------
        static readonly string[] PXB = { "....##/...##./..##../.##.../##..../######/...##./..##../.##.../##..../#.....", "...##/..##./.##../##.../#####/..##./.##../##.../#....", "..##/.##./##../####/.##./##../#..." };
        static readonly string[] PXA = { "..#../.###./#####/..#../..#../..#../..#..", ".#./###/.#./.#./.#." };
        static readonly Dictionary<string, string[]> PXSETS = new Dictionary<string, string[]> {
            { "bolt", new[] { PXB[0], PXB[1], PXB[2], "..#/.#./###/.#./#.." } },
            { "arrow", new[] { PXA[0], PXA[1], ".#./###/.#./.#." } },
            { "excl", new[] { "##/##/##/##/##/../##", "#/#/#/#/#/./#", "#/#/#/./#" } },
            { "q", new[] { Q[9], Q[7], Q[5] } }
        };
        static readonly double[,] BOLT = { { 0.62, 0 }, { 0.74, 0 }, { 0.62, 0.39 }, { 1, 0.39 }, { 0.38, 1 }, { 0.26, 1 }, { 0.38, 0.61 }, { 0, 0.61 } };
        static readonly double[,] ARROW = { { 0.5, 0 }, { 1, 0.5 }, { 0.68, 0.5 }, { 0.68, 1 }, { 0.32, 1 }, { 0.32, 0.5 }, { 0, 0.5 } };

        static Mask PxGlyph(int n, string[] rows, Rc bb, bool center, bool flip)
        {
            int w = rows[0].Length, h = rows.Length;
            if (w > bb.W || h > bb.H) return null;
            Mask m = new Mask(n);
            int x = bb.X + (center ? FloorDiv(bb.W - w, 2) : bb.W - w), y = bb.Y + FloorDiv(bb.H - h + 1, 2);
            for (int i = 0; i < h; i++) for (int k = 0; k < w; k++) if (rows[flip ? h - 1 - i : i][k] == '#') m.Set(x + k, y + i, 1);
            return m;
        }
        static Mask Poly(int n, Rc r, double[,] u, bool flip)
        {
            PointF[] pts = new PointF[u.GetLength(0)];
            for (int i = 0; i < pts.Length; i++)
                pts[i] = new PointF((float)(Math.Round((r.X + u[i, 0] * r.W) * 2) / 2), (float)(Math.Round((r.Y + (flip ? 1 - u[i, 1] : u[i, 1]) * r.H) * 2) / 2));
            return PathMask(n, delegate(Graphics g) { using (GraphicsPath p = new GraphicsPath()) { p.AddPolygon(pts); g.FillPath(Brushes.White, p); } });
        }
        static bool SignSize(string kind, int n, int maxW, int maxH, out int w, out int h)
        {
            w = h = 0;
            if (maxW < 1 || maxH < 3) return false;
            if (n <= 21 || maxH <= 11)
            {
                string[] set;
                if (!PXSETS.TryGetValue(kind, out set)) return false;
                foreach (string g in set) { string[] r = g.Split('/'); if (r[0].Length <= maxW && r.Length <= maxH) { w = r[0].Length; h = r.Length; return true; } }
                return false;
            }
            double ratio = kind == "arrow" ? 0.72 : kind == "excl" ? 0.3 : kind == "q" ? 0.62 : 0.6;
            w = Math.Min(maxW, Math.Max(2, (int)Math.Round(maxH * ratio))); h = maxH;
            return true;
        }
        static Mask SignMask(string kind, int n, Rc bb, bool center, bool down)
        {
            double k = n / 16.0;
            string[] set;
            if ((n <= 21 || bb.H <= 11) && PXSETS.TryGetValue(kind, out set))
                foreach (string g in set) { Mask m = PxGlyph(n, g.Split('/'), bb, center, kind == "arrow" && down); if (m != null) return m; }
            if (kind == "bolt")
            {
                Rc r = bb;
                if (center) { int w = Math.Min(bb.W, (int)Math.Round(bb.H * 0.6)); r = new Rc(bb.X + FloorDiv(bb.W - w, 2), bb.Y, w, bb.H); }
                return Poly(n, r, BOLT, false);
            }
            if (kind == "arrow")
            {
                int h = bb.H, w = Math.Min(bb.W, (int)Math.Round(h * 0.72));
                return Poly(n, new Rc(bb.X + FloorDiv(bb.W - w, 2), bb.Y, w, h), ARROW, down);
            }
            if (kind == "excl")
            {
                int w = Math.Max(2, (int)Math.Round(2 * k)), dot = w, gap = Math.Max(1, (int)Math.Round(k));
                int h = Math.Max(dot + gap + 2, (int)Math.Round(bb.H * 0.78));
                int x = bb.X + FloorDiv(bb.W - w, 2), y = bb.Y + FloorDiv(bb.H - h, 2);
                Mask m = RectMask(n, new Rc(x, y, w, h - dot - gap)), d = RectMask(n, new Rc(x, y + h - dot, w, dot));
                for (int i = 0; i < m.V.Length; i++) m.V[i] = Math.Max(m.V[i], d.V[i]);
                return m;
            }
            if (kind == "q")
            {
                Txt t = n <= 21 ? PixelText("?", bb, n, new[] { 9, 7, 3 }, 1) : null;
                return (t ?? VecText("?", bb, n, "segoe", 700, false, false)).M;
            }
            return new Mask(n);
        }

        // ---------------- fill along rects (bottom-up or left-right), partial cells ----------------
        static List<Rc> Cells(Rc area, string dir, int segs, int sg)
        {
            List<Rc> o = new List<Rc>();
            if (segs <= 1) { o.Add(area); return o; }
            int len = dir == "bt" ? area.H : area.W, tot = len - (segs - 1) * sg, p = 0;
            for (int i = 0; i < segs; i++)
            {
                int l = FloorDiv(tot * (i + 1), segs) - FloorDiv(tot * i, segs);
                o.Add(dir == "bt" ? new Rc(area.X, area.Y + area.H - p - l, area.W, l) : new Rc(area.X + p, area.Y, l, area.H));
                p += l + sg;
            }
            return o;
        }
        static void PaintCells(Cv C, List<Rc> rects, string dir, int pct, Color? color, Color? empty, bool[] zone)
        {
            int n = C.N, total = 0;
            foreach (Rc r in rects) total += dir == "bt" ? r.H : r.W;
            foreach (Rc r in rects) C.Fill(r, empty);
            int f = pct >= 100 ? total : Part(total, pct);
            foreach (Rc r in rects)
            {
                if (f <= 0) break;
                int len = dir == "bt" ? r.H : r.W, l = Math.Min(f, len);
                Rc fr = dir == "bt" ? new Rc(r.X, r.Y + r.H - l, r.W, l) : new Rc(r.X, r.Y, l, r.H);
                C.Fill(fr, color);
                if (zone != null) for (int y = Math.Max(0, fr.Y); y < Math.Min(n, fr.B); y++) for (int x = Math.Max(0, fr.X); x < Math.Min(n, fr.R); x++) zone[y * n + x] = true;
                f -= l;
            }
        }
        static bool In(string v, params string[] set) { return Array.IndexOf(set, v) >= 0; }

        // ---------------- the icon ----------------
        // phase: 0 / 1 — "by turns with the number" (every 2 s the tray swaps number and sign)
        public static Bitmap Draw(Dictionary<string, object> S, int? socIn, bool charging, bool discharging, int low, bool offline, int n, bool light, int phase)
        {
            Cv C = new Cv(n);
            bool off = offline || !socIn.HasValue;
            int pct = off ? 0 : Math.Max(0, Math.Min(100, socIn.Value));
            bool chg = !off && charging && pct < 100;
            string state = off ? "off" : chg ? "chg" : discharging ? "dis" : "idle";
            St x = new St { State = state, Soc = pct, Low = low, Light = light };
            bool isLow = !off && !chg && pct <= low;

            Dictionary<string, object> body = Sec(S, "body"), fill = Sec(S, "fill"), num = Sec(S, "num"), bars = Sec(S, "bar"), sign = Sec(S, "sign"), bg = Sec(S, "bg");
            Rc A = new Rc(0, 0, n, n);

            // background plate
            Color? plate = null;
            if (Bool(bg, "on", false))
            {
                plate = Res(Val(bg, "color"), x);
                float rr = R(n, Num(bg, "round", 3));
                if (plate.HasValue) C.Paint(PathMask(n, delegate(Graphics g) { using (GraphicsPath p = RoundRect(0, 0, n, n, rr)) g.FillPath(Brushes.White, p); }), plate);
                A = A.Inset(R(n, Num(bg, "pad", 1)));
            }

            string kind = Bool(body, "on", true) ? Str(body, "kind", "hbat") : "none";
            string sk = "none";
            if (off) sk = Str(sign, "off", "none"); else if (chg) sk = Str(sign, "chg", "none"); else if (isLow) sk = Str(sign, "low", "none"); else if (state == "dis") sk = Str(sign, "dis", "none");
            if (!Bool(sign, "on", true)) sk = "none";
            string ssz = Str(sign, "size", "m");
            double sizeK = ssz == "s" ? 0.7 : ssz == "l" ? 1 : 0.85;
            bool numOn = Bool(num, "on", true);
            string numPos = Str(num, "pos", "in");
            string spos = Str(sign, "pos", "center");
            if (spos == "nub" && !(kind == "hbat" && Bool(body, "nub", true))) spos = "corner";
            if (spos == "replace" && In(kind, "none", "ring", "tile")) spos = "center";
            bool signWant = sk != "none" && !(off && numOn && sk == "q");
            bool numInBody = numPos == "in" || kind == "none";
            if (numOn && spos == "center" && numInBody) spos = "beside";
            if (!numOn && (spos == "beside" || spos == "alt")) spos = "center";
            if (spos == "replace" && numOn && numPos == "in") spos = "beside";
            bool altSign = signWant && spos == "alt" && phase == 1;
            bool signOn = signWant && (spos != "alt" || altSign);
            if (altSign) spos = "center";

            // bar outside the body
            bool barOn = Bool(bars, "on", false), barIn = false, barV = false;
            Rc bar = new Rc();
            if (barOn)
            {
                string pos = Str(bars, "pos", "below");
                if (pos == "inside" && !In(kind, "hbat", "vbat", "station", "tile")) pos = "below";
                double th = Num(bars, "thick", 2);
                if (pos == "below" || pos == "above")
                {
                    int bt = Math.Max(1, R(n, th)), gap = Math.Max(1, R(n, 1.2));
                    bar = pos == "below" ? new Rc(A.X, A.B - bt, A.W, bt) : new Rc(A.X, A.Y, A.W, bt);
                    A = pos == "above" ? new Rc(A.X, A.Y + bt + gap, A.W, A.H - bt - gap) : new Rc(A.X, A.Y, A.W, A.H - bt - gap);
                }
                else if (pos == "left")
                {
                    int bw = Math.Max(1, R(n, th)), gap = Math.Max(1, R(n, 1));
                    bar = new Rc(A.X, A.Y, bw, A.H); barV = true;
                    A = new Rc(A.X + bw + gap, A.Y, A.W - bw - gap, A.H);
                }
                else barIn = true;
            }

            // number next to / under the body
            bool hasOut = false; Rc numOut = new Rc();
            string npos = numOn ? numPos : "in";
            if (kind != "none" && npos == "side" && kind != "vbat")
            {
                int wb = (int)Math.Round(A.W * 0.42), gp = Math.Max(1, R(n, 1));
                numOut = new Rc(A.X + wb + gp, A.Y, A.W - wb - gp, A.H); hasOut = true;
                A = new Rc(A.X, A.Y, wb, A.H);
            }
            else if (kind != "none" && npos == "below")
            {
                int nh2 = (int)Math.Round(A.H * 0.45), gp = Math.Max(1, R(n, 1));
                numOut = new Rc(A.X, A.B - nh2, A.W, nh2); hasOut = true;
                A = new Rc(A.X, A.Y, A.W, A.H - nh2 - gp);
            }

            double bpad = Num(body, "pad", 0);
            if (kind != "none" && bpad > 0) A = A.Inset(R(n, bpad));
            string thick = Str(body, "thick", "auto");
            int t = thick == "auto" ? (n >= 30 ? 2 : 1) : Math.Max(1, (int)Num(body, "thick", 1));
            Color? rim = Bool(body, "rimOn", true) ? Res(Val(body, "rim"), x) : null;
            Color? glass = Bool(body, "glassOn", true) ? Res(Val(body, "glass"), x) : null;
            Color? fillC = Res(Val(fill, "color"), x), empty = Res(Val(fill, "empty"), x);
            bool fillOn = Bool(fill, "on", true);
            string fgap = Str(fill, "gap", "0");
            int gapPx = fgap == "auto" ? (n >= 24 ? 1 : 0) : fgap == "1" ? Math.Max(1, R(n, 1)) : 0;
            bool[] zone = new bool[n * n];
            int sg = n >= 32 ? 2 : 1;
            int segs = Str(fill, "style", "solid") == "seg" ? Math.Max(1, (int)Num(fill, "segs", 4)) : 1;
            string fdir = Str(fill, "dir", "bt");
            bool hideBody = signOn && spos == "replace";
            Rc numBox = A, centerBox = A, replaceBox = A, inner = A; bool hasInner = false;

            if (kind == "hbat")
            {
                int nw = Bool(body, "nub", true) ? Math.Max(2, R(n, 2)) : 0, bw = A.W - nw;
                string hk = Str(body, "h", "mid");
                int bh = Math.Min(A.H, R(n, hk == "low" ? 8 : hk == "tall" ? 12 : 10));
                if (((A.H - bh) & 1) == 1) bh = bh < A.H ? bh + 1 : bh - 1;
                int y0 = A.Y + FloorDiv(A.H - bh, 2);
                int nh = R(n, 4); if (((bh - nh) & 1) == 1) nh++;
                Rc bd = new Rc(A.X, y0, bw, bh); inner = bd.Inset(t); hasInner = true;
                numBox = inner; centerBox = inner; replaceBox = A;
                if (!hideBody)
                {
                    C.Fill(inner, glass);
                    string dir = fdir == "bt" ? "bt" : "lr";
                    if (fillOn && !off) PaintCells(C, Cells(inner.Inset(gapPx), dir, segs, sg), dir, pct, fillC, empty, zone);
                    else if (fillOn) C.Fill(inner.Inset(gapPx), empty);
                    C.Ring(bd, t, rim);
                    if (nw > 0) C.Fill(new Rc(A.X + bw, y0 + FloorDiv(bh - nh, 2), nw, nh), rim);
                }
            }
            else if (kind == "vbat")
            {
                string wk = Str(body, "w", "mid");
                int bw = R(n, wk == "slim" ? 4 : wk == "wide" ? 12 : 10); if (wk == "slim") bw = Math.Max(4, bw);
                bool side = numOn && numPos == "side" && !hasOut;
                int x0 = side ? A.X : A.X + FloorDiv(A.W - bw, 2);
                int nh = !Bool(body, "nub", true) ? 0 : wk == "slim" ? Math.Max(1, R(n, 1.4)) : wk == "mid" ? Math.Max(1, R(n, 1.5)) : Math.Max(2, R(n, 2));
                int nwid = wk == "slim" ? Math.Max(2, bw - 2 * t) : R(n, wk == "mid" ? 4 : 6);
                if (wk != "slim" && ((bw - nwid) & 1) == 1) nwid++;
                Rc bd = new Rc(x0, A.Y + nh, bw, A.H - nh); inner = bd.Inset(t); hasInner = true;
                int gap = Math.Max(1, R(n, 1));
                numBox = side ? new Rc(x0 + bw + gap, A.Y, A.R - (x0 + bw + gap), A.H) : inner;
                centerBox = inner;
                replaceBox = side ? new Rc(A.X, A.Y + R(n, 1.5), bw + gap, A.H - 2 * R(n, 1.5)) : new Rc(x0, A.Y, bw, A.H);
                if (!hideBody)
                {
                    C.Fill(inner, glass);
                    string dir = fdir == "lr" ? "lr" : "bt";
                    if (fillOn && !off) PaintCells(C, Cells(inner.Inset(gapPx), dir, segs, sg), dir, pct, fillC, empty, zone);
                    else if (fillOn) C.Fill(inner.Inset(gapPx), empty);
                    C.Ring(bd, t, rim);
                    if (nh > 0) C.Fill(new Rc(x0 + FloorDiv(bw - nwid, 2), A.Y, nwid, nh), rim);
                }
            }
            else if (kind == "station")
            {
                bool feet = Bool(body, "feet", true);
                int feetH = feet ? Math.Max(1, R(n, 1)) : 0, feetW = Math.Max(1, R(n, 2));
                Action<Rc> module = delegate(Rc r)
                {
                    C.Fill(r.Inset(t), glass);
                    C.Fill(new Rc(r.X + t, r.Y, r.W - 2 * t, t), rim); C.Fill(new Rc(r.X + t, r.B - t, r.W - 2 * t, t), rim);
                    C.Fill(new Rc(r.X, r.Y + t, t, r.H - 2 * t), rim); C.Fill(new Rc(r.R - t, r.Y + t, t, r.H - 2 * t), rim);
                };
                if ((int)Num(body, "mods", 2) == 2)
                {
                    int bodyW = A.W - 2 * Math.Max(1, R(n, 1.5)); if (bodyW % 2 != A.W % 2) bodyW--;
                    int x0 = A.X + FloorDiv(A.W - bodyW, 2), gap = Math.Max(1, R(n, 1));
                    int mh = FloorDiv(A.H - feetH - gap, 2), y0 = A.Y + A.H - feetH - gap - 2 * mh;
                    Rc top = new Rc(x0, y0, bodyW, mh), bot = new Rc(x0, y0 + mh + gap, bodyW, mh), outer = new Rc(x0, y0, bodyW, 2 * mh + gap);
                    numBox = new Rc(x0 + t, y0 + t, bodyW - 2 * t, 2 * mh + gap - 2 * t); centerBox = outer; replaceBox = outer; inner = bot.Inset(t); hasInner = true;
                    if (!hideBody)
                    {
                        module(top); module(bot);
                        if (feetH > 0) { C.Fill(new Rc(bot.X + t, A.B - feetH, feetW, feetH), rim); C.Fill(new Rc(bot.R - t - feetW, A.B - feetH, feetW, feetH), rim); }
                        List<Rc> two = new List<Rc> { bot.Inset(t).Inset(gapPx), top.Inset(t).Inset(gapPx) };
                        if (fillOn && !off) PaintCells(C, two, "bt", pct, fillC, empty, zone);
                        else if (fillOn) { C.Fill(two[0], empty); C.Fill(two[1], empty); }
                    }
                }
                else
                {
                    int bodyH = A.H - feetH; Rc bd = new Rc(A.X, A.Y, A.W, bodyH); inner = bd.Inset(t); hasInner = true;
                    numBox = inner; centerBox = bd; replaceBox = bd;
                    if (!hideBody)
                    {
                        module(bd);
                        int seamY = bd.Y + FloorDiv(bodyH, 2) - t / 2, nl = Math.Max(1, R(n, 1));
                        C.Fill(new Rc(bd.X + t, seamY, nl, t), rim); C.Fill(new Rc(bd.R - t - nl, seamY, nl, t), rim);
                        if (feetH > 0) { C.Fill(new Rc(bd.X + t, A.B - feetH, feetW, feetH), rim); C.Fill(new Rc(bd.R - t - feetW, A.B - feetH, feetW, feetH), rim); }
                        string dir = fdir == "lr" ? "lr" : "bt";
                        if (fillOn && !off) PaintCells(C, Cells(inner.Inset(gapPx), dir, segs, sg), dir, pct, fillC, empty, zone);
                        else if (fillOn) C.Fill(inner.Inset(gapPx), empty);
                    }
                }
            }
            else if (kind == "tile")
            {
                int rr = Math.Max(t + 1, R(n, Num(body, "round", 2))); inner = A.Inset(t); hasInner = true;
                numBox = inner; centerBox = inner; replaceBox = A;
                Rc a2 = A;
                if (rim.HasValue) C.Paint(PathMask(n, delegate(Graphics g) { using (GraphicsPath p = RoundRect(a2.X, a2.Y, a2.W, a2.H, rr)) g.FillPath(Brushes.White, p); }), rim);
                if (glass.HasValue) C.Paint(PathMask(n, delegate(Graphics g) { using (GraphicsPath p = RoundRect(a2.X + t, a2.Y + t, a2.W - 2 * t, a2.H - 2 * t, Math.Max(1, rr - t))) g.FillPath(Brushes.White, p); }), glass);
                if (n >= 24 && glass.HasValue) C.Fill(new Rc(A.X + t + rr - 1, A.Y + t, A.W - 2 * (t + rr - 1), 1), Color.FromArgb(34, 255, 255, 255));
                string dir = fdir == "lr" ? "lr" : "bt";
                if (fillOn && !off) PaintCells(C, Cells(inner.Inset(Math.Max(1, gapPx)), dir, segs, sg), dir, pct, fillC, empty, zone);
            }
            else if (kind == "ring")
            {
                int Sz = Math.Min(A.W, A.H), ox = A.X + FloorDiv(A.W - Sz, 2), oy = A.Y + FloorDiv(A.H - Sz, 2);
                double kk = Sz / 16.0;
                string rw = Str(body, "ringW", "auto");
                float w = rw == "auto" ? (Sz == 24 ? 2.5f : (float)Math.Max(2, Math.Floor(2 * kk))) : Math.Max(1, R(n, rw == "thin" ? 1.5 : rw == "thick" ? 3 : 2));
                float cx = ox + Sz / 2f, cy = oy + Sz / 2f, rad = (Sz - w) / 2f;
                double gapDeg = segs > 1 ? Math.Max(10, 30 / Math.Sqrt(kk)) : 0;
                List<double[]> arcs = new List<double[]>();
                for (int i = 0; i < segs; i++) { double span = 360.0 / segs; arcs.Add(new[] { -90 + i * span + gapDeg / 2, -90 + (i + 1) * span - gapDeg / 2 }); }
                Func<List<double[]>, Mask> stroke = delegate(List<double[]> list)
                {
                    return PathMask(n, delegate(Graphics g)
                    {
                        using (Pen pen = new Pen(Color.White, w))
                        {
                            pen.StartCap = LineCap.Flat; pen.EndCap = LineCap.Flat;
                            RectangleF rc = new RectangleF(cx - rad, cy - rad, 2 * rad, 2 * rad);
                            foreach (double[] a in list)
                            {
                                if (a[1] - a[0] >= 359.9) g.DrawEllipse(pen, rc);
                                else if (a[1] > a[0]) g.DrawArc(pen, rc, (float)a[0], (float)(a[1] - a[0]));
                            }
                        }
                    });
                };
                if (rim.HasValue) C.Paint(stroke(arcs), rim);
                if (fillOn && pct > 0 && fillC.HasValue)
                {
                    double total = 0; foreach (double[] a in arcs) total += a[1] - a[0];
                    double left = pct >= 100 ? total : Math.Max(segs > 1 ? 4 : 12, total * pct / 100.0);
                    List<double[]> lit = new List<double[]>();
                    foreach (double[] a in arcs) { if (left <= 0) break; double l = Math.Min(left, a[1] - a[0]); lit.Add(new[] { a[0], a[0] + l }); left -= l; }
                    C.Paint(stroke(lit), fillC);
                }
                double inn = Sz - 2 * w;
                int bw2 = (int)Math.Round(inn * 0.86), bh2 = (int)Math.Round(inn * 0.66), cw = (int)Math.Ceiling(w);
                numBox = new Rc(ox + FloorDiv(Sz - bw2, 2), oy + FloorDiv(Sz - bh2, 2), bw2, bh2);
                centerBox = new Rc(ox + cw, oy + cw, Sz - 2 * cw, Sz - 2 * cw); replaceBox = centerBox;
            }

            bool numBoxIsInner = hasInner && numBox.X == inner.X && numBox.Y == inner.Y && numBox.W == inner.W && numBox.H == inner.H;
            if (hasOut) numBox = numOut;
            bool barInBody = false;
            if (barOn && barIn)
            {
                Rc inn = hasInner ? inner : A;
                int dh = Math.Max(1, R(n, Num(bars, "thick", 2))), dy = inn.B - 1 - dh;
                bar = new Rc(inn.X + 1, dy, inn.W - 2, dh); barInBody = true;
                if (!hasOut && (numBoxIsInner || kind == "station")) numBox = new Rc(numBox.X, numBox.Y, numBox.W, Math.Max(3, dy - 1 - numBox.Y));
            }
            if (barOn)
            {
                Color? bc = Res(Val(bars, "color"), x), tc = Res(Val(bars, "track"), x);
                string dir = barV ? "bt" : "lr";
                int bsegs = Str(bars, "style", "solid") == "seg" ? Math.Max(1, (int)Num(bars, "segs", 4)) : 1;
                if (off) { foreach (Rc r in Cells(bar, dir, bsegs, sg)) C.Fill(r, tc); }
                else PaintCells(C, Cells(bar, dir, bsegs, sg), dir, pct, bc, tc, null);
            }

            // number (hides only for the sign's turn or a centered sign over it in the body)
            bool numShown = numOn && !altSign && !(signOn && spos == "center" && numInBody);
            bool hasSignBox = false; Rc signBox = new Rc();
            if (numShown)
            {
                Rc box = numBox;
                if (signOn && spos == "nub") box = new Rc(box.X, box.Y, box.W - R(n, 3), box.H);
                bool inBody = !hasOut && (In(kind, "hbat", "station", "tile") || (kind == "vbat" && numPos != "side"));
                int g = inBody && Bool(num, "gap", true) ? (n >= 30 ? 2 : 1) : 0;
                string text = off ? "?" : pct.ToString(CultureInfo.InvariantCulture) + (Bool(num, "pct", false) ? "%" : "");
                string size = Str(num, "size", "l");
                double pad = size == "l" ? 0.14 : size == "m" ? 0.2 : size == "s" ? 0.28 : 0;
                string fnt = Str(num, "font", "auto");
                bool auto = fnt == "auto";
                string font = auto ? (n <= 21 ? "pixel" : "segoe") : fnt;
                int weight = (int)Num(num, "weight", 700);
                int[] pfonts = size == "m" ? new[] { 7, 3, 5 } : size == "s" ? new[] { 3, 5 } : new[] { 9, 7, 3, 5 };
                Func<Rc, Txt> fit0 = delegate(Rc b)
                {
                    Txt T0 = null;
                    if (font == "pixel") T0 = PixelText(text, b, n, pfonts, auto ? 1 : 4);
                    if (T0 == null)
                    {
                        int p = (int)Math.Round(b.H * pad);
                        int hh = Math.Max(Math.Min(4, b.H), b.H - 2 * p);
                        T0 = VecText(text, new Rc(b.X, b.Y + FloorDiv(b.H - hh, 2), b.W, hh), n, font == "pixel" ? "segoe" : font, weight, size == "fit", inBody);
                    }
                    return T0;
                };
                Func<Rc, Txt> fit = delegate(Rc b)
                {
                    Txt T1 = fit0(b);
                    if (T1.Vec && T1.H < 10 && font != "pixel")
                    {
                        Txt P2 = PixelText(text, b, n, new[] { 9, 7, 3, 5 }, Math.Max(1, n / 16));
                        if (P2 != null && T1.H < 5 && P2.H > T1.H) return P2;
                    }
                    return T1;
                };
                int bottom = barInBody ? 0 : g;
                Rc b1 = new Rc(box.X + g, box.Y + g, box.W - 2 * g, box.H - g - bottom), full = b1;
                Txt T = null; int sw = 0, sh = 0; bool hasSs = false, vert = false;
                if (signOn && (spos == "beside" || spos == "corner"))
                {
                    vert = b1.H > b1.W * 1.15;
                    Rc ib0;
                    int H = InkBox(fit(b1).M, out ib0) ? ib0.H : b1.H;
                    for (int pass = 0; pass < 2; pass++)
                    {
                        int mh = Math.Max(3, (int)Math.Round(H * sizeK * (spos == "corner" ? 0.75 : 1)));
                        hasSs = vert ? SignSize(sk, n, b1.W, Math.Min(mh, (int)Math.Floor(b1.H * 0.45)), out sw, out sh)
                                     : SignSize(sk, n, Math.Max(1, (int)Math.Floor(full.W * 0.34)), mh, out sw, out sh);
                        if (!hasSs) hasSs = vert ? SignSize(sk, n, b1.W, (int)Math.Floor(b1.H * 0.45), out sw, out sh) : SignSize(sk, n, Math.Max(1, (int)Math.Floor(full.W * 0.34)), Math.Max(3, H), out sw, out sh);
                        if (!hasSs) break;
                        Rc nb = vert ? new Rc(full.X, full.Y + sh + 1, full.W, full.H - sh - 1) : new Rc(full.X, full.Y, full.W - sw - 1, full.H);
                        T = fit(nb);
                        Rc ib1;
                        if (!InkBox(T.M, out ib1) || sh <= ib1.H) break;
                        H = ib1.H;
                    }
                }
                if (T == null) T = fit(b1);
                if (hasSs)
                {
                    Rc ib;
                    if (InkBox(T.M, out ib) && !vert)
                    {
                        int gw = ib.W + 1 + sw, x0 = full.X + FloorDiv(full.W - gw, 2);
                        T = new Txt { M = Shift(T.M, x0 - ib.X, 0), H = T.H };
                        signBox = new Rc(x0 + ib.W + 1, spos == "corner" ? ib.Y : ib.Y + FloorDiv(ib.H - sh, 2), sw, sh); hasSignBox = true;
                    }
                    else if (InkBox(T.M, out ib))
                    {
                        int gh = sh + 1 + ib.H, y0 = full.Y + FloorDiv(full.H - gh, 2);
                        T = new Txt { M = Shift(T.M, 0, y0 + sh + 1 - ib.Y), H = T.H };
                        signBox = new Rc(spos == "corner" ? ib.R - sw : full.X + FloorDiv(full.W - sw, 2), y0, sw, sh); hasSignBox = true;
                    }
                }
                // «100» in a narrow body: no side gap (top and bottom stay) when the gap makes it lower than 5 px
                if (!hasSs && g > 0 && text.StartsWith("100") && T.H < 5)
                {
                    Txt T2 = fit(new Rc(box.X, box.Y + g, box.W, box.H - g - bottom));
                    if (T2.H > T.H) T = T2;
                }
                Color? cOut = Res(Val(num, "color"), x);
                string onFill = Str(num, "onFill", "");
                Color? cIn = onFill.Length > 0 ? One(onFill, light) : cOut;
                if (onFill.Length == 0 && fillC.HasValue && cOut.HasValue && Contrast(cOut.Value, Over(fillC.Value, Under)) < 3)
                    cIn = Lum(Over(fillC.Value, Under)) > 0.25 ? DarkInk : WhiteInk;
                if (Bool(num, "outline", false)) C.Paint(Dil(T.M), Color.FromArgb(225, 11, 12, 15));
                C.Paint2(T.M, cOut, zone, cIn);
            }

            // sign
            if (signOn)
            {
                bool down = state == "dis";
                Mask mask = null;
                if (hasSignBox) mask = SignMask(sk, n, signBox, true, down);
                else if ((spos == "beside" || spos == "corner") && numShown) mask = null;
                else if (spos == "corner")
                {
                    Rc b = centerBox.Inset(Math.Max(1, R(n, 1)));
                    int zw, zh;
                    if (SignSize(sk, n, Math.Max(2, (int)Math.Floor(b.W * 0.5)), Math.Max(5, (int)Math.Ceiling(b.H * 0.6)), out zw, out zh))
                        mask = SignMask(sk, n, new Rc(b.R - zw, b.Y, zw, zh), true, down);
                }
                else if (spos == "nub")
                {
                    int bwid = n <= 17 ? 4 : R(n, 6), bhgt = Math.Min(A.H, bwid * 2 + R(n, 1));
                    mask = SignMask(sk, n, new Rc(A.R - bwid, A.Y + FloorDiv(A.H - bhgt, 2), bwid, bhgt), false, down);
                }
                else if (spos == "replace") mask = SignMask(sk, n, replaceBox, true, down);
                else
                {
                    Rc b = centerBox;
                    if (sk == "bolt" || sk == "arrow")
                    {
                        double f = ssz == "s" ? 0.55 : ssz == "l" ? 0.95 : 0.8;
                        int h = Math.Min(b.H, (int)Math.Round(b.H * f)), w = Math.Min(b.W, (int)Math.Round(h * 0.72));
                        mask = SignMask(sk, n, new Rc(b.X + FloorDiv(b.W - w, 2), b.Y + FloorDiv(b.H - h, 2), w, h), true, down);
                        if (n <= 21 && sk == "bolt")
                        {
                            Rc bb = ssz == "s" ? new Rc(b.X, b.Y + FloorDiv(b.H - h, 2), b.W, h) : b;
                            Mask pm = SignMask(sk, n, bb, true, down); if (pm != null) mask = pm;
                        }
                    }
                    else mask = SignMask(sk, n, sk == "q" ? b.Inset(Math.Max(1, n / 16)) : b, true, down);
                }
                if (mask != null)
                {
                    Mask dm = Dil(mask);
                    bool small = spos == "beside" || spos == "corner";
                    string edge = Str(sign, "edge", "dark");
                    if (edge == "cut" && !small) C.Knock(dm);
                    else if (edge == "dark" && !small) C.Paint(dm, glass.HasValue && kind != "ring" ? glass.Value : Color.FromArgb(220, 8, 9, 11));
                    Color? cs = Res(Val(sign, "color"), x), csIn = cs;
                    if (cs.HasValue && fillC.HasValue && !(edge == "dark" && !small) && Contrast(cs.Value, Over(fillC.Value, Under)) < 3)
                        csIn = Lum(Over(fillC.Value, Under)) > 0.25 ? DarkInk : WhiteInk;
                    C.Paint2(mask, cs, zone, csIn);
                }
            }
            return C.ToBitmap();
        }

        // does this icon swap number and sign every 2 s in this state (the tray needs a timer then)?
        public static bool Alternates(Dictionary<string, object> S, int? soc, bool charging, bool discharging, int low, bool offline)
        {
            if (S == null) return false;
            Dictionary<string, object> sign = Sec(S, "sign"), num = Sec(S, "num");
            if (Str(sign, "pos", "") != "alt" || !Bool(sign, "on", true) || !Bool(num, "on", true)) return false;
            bool off = offline || !soc.HasValue;
            int pct = off ? 0 : Math.Max(0, Math.Min(100, soc.Value));
            bool chg = !off && charging && pct < 100;
            bool isLow = !off && !chg && pct <= low;
            string sk = off ? Str(sign, "off", "none") : chg ? Str(sign, "chg", "none") : isLow ? Str(sign, "low", "none") : discharging ? Str(sign, "dis", "none") : "none";
            return sk != "none" && !(off && sk == "q");
        }
    }
}

namespace MarstekTray
{
    // свои значки из конструктора: %APPDATA%\MarstekTray\znachki.json = {"mine":[{id, name, base, spec}]}
    static class MoiZnachki
    {
        static List<Dictionary<string, object>> list;
        public static string LastBase = "";
        static string FilePath { get { return System.IO.Path.Combine(Config.Dir, "znachki.json"); } }

        static List<Dictionary<string, object>> All()
        {
            if (list != null) return list;
            list = new List<Dictionary<string, object>>();
            try
            {
                if (System.IO.File.Exists(FilePath))
                {
                    Dictionary<string, object> d = new System.Web.Script.Serialization.JavaScriptSerializer { MaxJsonLength = 4 * 1024 * 1024 }
                        .Deserialize<Dictionary<string, object>>(System.IO.File.ReadAllText(FilePath, System.Text.Encoding.UTF8));
                    object m;
                    if (d != null && d.TryGetValue("mine", out m) && m is IEnumerable)
                        foreach (object o in (IEnumerable)m)
                        {
                            Dictionary<string, object> e = o as Dictionary<string, object>;
                            if (e != null && e.ContainsKey("id") && e.ContainsKey("spec") && e["spec"] is Dictionary<string, object>) list.Add(e);
                        }
                }
            }
            catch (Exception ex) { Log.Write("icon builder: znachki.json not read: " + ex.Message); }
            return list;
        }

        static void Write()
        {
            System.IO.Directory.CreateDirectory(Config.Dir);
            Dictionary<string, object> d = new Dictionary<string, object>();
            d["mine"] = All();
            string tmp = FilePath + ".tmp";
            System.IO.File.WriteAllText(tmp, new System.Web.Script.Serialization.JavaScriptSerializer { MaxJsonLength = 4 * 1024 * 1024 }.Serialize(d), new System.Text.UTF8Encoding(false));
            if (System.IO.File.Exists(FilePath)) System.IO.File.Delete(FilePath);
            System.IO.File.Move(tmp, FilePath);
        }

        static Dictionary<string, object> Find(string id)
        {
            foreach (Dictionary<string, object> e in All()) if (Convert.ToString(e["id"]) == id) return e;
            return null;
        }

        // "my:<id>" -> spec, else null
        public static Dictionary<string, object> Spec(string key)
        {
            if (key == null || !key.StartsWith("my:")) return null;
            Dictionary<string, object> e = Find(key.Substring(3));
            return e == null ? null : e["spec"] as Dictionary<string, object>;
        }

        public static List<object> ForUi()
        {
            List<object> o = new List<object>();
            foreach (Dictionary<string, object> e in All())
            {
                Dictionary<string, object> x = new Dictionary<string, object>(e);
                x["key"] = "my:" + Convert.ToString(e["id"]);
                o.Add(x);
            }
            return o;
        }

        // new (id empty) or overwrite; returns "my:<id>" or null
        public static string Save(string id, string name, string bas, Dictionary<string, object> spec)
        {
            if (new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(spec).Length > 64 * 1024) return null;
            name = (name ?? "").Trim();
            if (name.Length > 40) name = name.Substring(0, 40);
            Dictionary<string, object> e = string.IsNullOrEmpty(id) ? null : Find(id);
            if (e == null)
            {
                id = string.IsNullOrEmpty(id) || !System.Text.RegularExpressions.Regex.IsMatch(id, "^[a-z0-9]{1,16}$") ? DateTime.UtcNow.Ticks.ToString("x").Substring(4) : id;
                e = new Dictionary<string, object>();
                e["id"] = id;
                All().Add(e);
            }
            e["name"] = name.Length > 0 ? name : "★";
            e["base"] = bas ?? "";
            e["spec"] = spec;
            try { Write(); } catch (Exception ex) { Log.Write("icon builder: znachki.json not written: " + ex.Message); return null; }
            return "my:" + Convert.ToString(e["id"]);
        }

        public static bool Delete(string id)
        {
            Dictionary<string, object> e = Find(id);
            if (e == null) return false;
            object b; LastBase = e.TryGetValue("base", out b) ? Convert.ToString(b) : "";
            All().Remove(e);
            try { Write(); } catch (Exception ex) { Log.Write("icon builder: znachki.json not written: " + ex.Message); return false; }
            return true;
        }
    }
}
