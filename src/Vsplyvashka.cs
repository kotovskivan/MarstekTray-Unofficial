// Marstek Tray (unofficial) — the clock popups in the Windows 11 style (variant A): left click = the flyout, right click = the menu.
// Own borderless WPF windows (rounded, shadow, dark / light like the taskbar), the station drawn in code (the same shape as the window's SVG:
// redizajn/A/stanciya.js) with the BATTERY animation from the charge percent. WPF ships with .NET Framework 4.x: still one exe, nothing to install.
// --vsplyvashka-png <dir> renders both to PNG without showing anything (checks, site pictures).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Microsoft.Win32;
using WF = System.Windows.Forms;

namespace MarstekTray
{
    // what the popups show (TrayApp.View() fills it; texts already in the current language)
    class TrayView
    {
        public bool HasStation, Online, CanRefresh, StatusErr;
        public string Title = "Marstek Tray", Status = "", State = "", Mark = "", Trend = "", ModelKey = "venus-a", Eta = "";
        public int? Soc;
        public double Grid, Backup, Solar;
        public string TRefresh = "Refresh", TAll = "All data", TSettings = "Settings", TOpen = "Open", TRefreshNow = "Refresh now", TFind = "Find station", TExit = "Exit";
        public string TEco = "";   // the brother's laptop / PC: "Eco mode…" (Noutbuk.cs)
    }

    static class Vsplyvashka
    {
        static Window fly, menu;
        static DateTime closedAt = DateTime.MinValue;
        static string closedWhat = "";
        static Action aRefresh, aAll, aSettings, aOpen, aFind, aExit;
        public static Action EcoAction;

        // ---------- theme (like the taskbar: SystemUsesLightTheme) ----------
        class Th
        {
            public bool Light;
            public Color Card, Bar, Line, T1, T2, Ok, Warn, Crit, Track, Ctl, CtlHover, CtlBorder, Accent, Hover, Sep;
        }

        static Th Theme()
        {
            Th t = new Th();
            try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")) { object v = k == null ? null : k.GetValue("SystemUsesLightTheme"); t.Light = v is int && (int)v == 1; } } catch { }
            if (t.Light)
            {
                t.Card = C("#F9F9F9"); t.Bar = C("#EEEEEE"); t.Line = Color.FromArgb(20, 0, 0, 0); t.T1 = C("#1B1B1B"); t.T2 = C("#5C5C5C");
                t.Ok = C("#0F7B0F"); t.Warn = C("#9D5D00"); t.Crit = C("#C42B1C"); t.Track = C("#C8C8C8");
                t.Ctl = C("#FEFEFE"); t.CtlHover = C("#F3F3F3"); t.CtlBorder = Color.FromArgb(30, 0, 0, 0); t.Hover = Color.FromArgb(14, 0, 0, 0); t.Sep = Color.FromArgb(22, 0, 0, 0);
            }
            else
            {
                t.Card = C("#2C2C2C"); t.Bar = C("#1C1C1C"); t.Line = Color.FromArgb(18, 255, 255, 255); t.T1 = Colors.White; t.T2 = C("#C5C5C5");
                t.Ok = C("#6CCB5F"); t.Warn = C("#FCE100"); t.Crit = C("#FF99A4"); t.Track = C("#484848");
                t.Ctl = C("#2D2D2D"); t.CtlHover = C("#353535"); t.CtlBorder = Color.FromArgb(20, 255, 255, 255); t.Hover = Color.FromArgb(16, 255, 255, 255); t.Sep = Color.FromArgb(22, 255, 255, 255);
            }
            t.Accent = AccentColor();
            return t;
        }

        // the accent of the window (web/index.html --accent) and of Vanya's sample: #315a80
        static Color AccentColor()
        {
            return C("#315A80");
        }

        static Color AccentFromWindows()
        {
            Color c = C("#315A80");
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM"))
                {
                    object v = k == null ? null : k.GetValue("AccentColor");
                    if (v is int) { uint u = unchecked((uint)(int)v); c = Color.FromRgb((byte)(u & 0xFF), (byte)((u >> 8) & 0xFF), (byte)((u >> 16) & 0xFF)); }
                }
            }
            catch { }
            double lum = 0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B;
            if (lum > 120) { double f = 110.0 / lum; c = Color.FromRgb((byte)(c.R * f), (byte)(c.G * f), (byte)(c.B * f)); }
            return c;
        }

        static Color C(string hex) { return (Color)ColorConverter.ConvertFromString(hex); }
        static SolidColorBrush B(Color c) { SolidColorBrush b = new SolidColorBrush(c); b.Freeze(); return b; }
        static readonly FontFamily Ui = new FontFamily("Segoe UI Variable Text, Segoe UI");
        static readonly FontFamily Disp = new FontFamily("Segoe UI Variable Display, Segoe UI");
        static readonly FontFamily Icons = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");

        // ---------- the station (variant A: Venus A front, 520 x 270 units; the box is cut to the body: 8,16 .. 512,260) ----------
        static readonly double[][] Bars = { new double[] { 68, 22 }, new double[] { 111, 22 }, new double[] { 154, 210 }, new double[] { 385, 22 }, new double[] { 428, 22 } };
        static readonly string[] BarNames = { "GRID", "BACKUP", "BATTERY", "PV", "WIFI" };

        static LinearGradientBrush Grad(bool vertical, params object[] stops)
        {
            LinearGradientBrush g = new LinearGradientBrush();
            g.StartPoint = new Point(0, 0); g.EndPoint = vertical ? new Point(0, 1) : new Point(1, 0);
            for (int i = 0; i < stops.Length; i += 2) g.GradientStops.Add(new GradientStop(C((string)stops[i + 1]), (double)stops[i]));
            g.Freeze();
            return g;
        }

        static void Put(Canvas cv, UIElement e, double x, double y) { Canvas.SetLeft(e, x); Canvas.SetTop(e, y); cv.Children.Add(e); }
        static Rectangle R(double w, double h, Brush fill, double rx) { Rectangle r = new Rectangle(); r.Width = w; r.Height = h; r.Fill = fill; r.RadiusX = r.RadiusY = rx; return r; }

        public static FrameworkElement Station(TrayView v, bool labels, double width)
        {
            Canvas cv = new Canvas(); cv.Width = 520; cv.Height = 270;
            const double L = 8, Rr = 512, T = 18, S = 92, Bt = 228, pw = 30;
            // shadow on the floor
            Ellipse sh = new Ellipse(); sh.Width = 516; sh.Height = 14; sh.Fill = Brushes.Black; sh.Opacity = .5; sh.Effect = new BlurEffect { Radius = 14 };
            Put(cv, sh, 2, Bt + 27);
            // feet under the pillars
            foreach (double fx in new double[] { L + 4, Rr - pw + 2 })
            {
                System.Windows.Shapes.Path p = new System.Windows.Shapes.Path(); p.Data = Geometry.Parse("M0 0h24l-1.6 28a3.2 3.2 0 0 1-3.2 3h-14.4a3.2 3.2 0 0 1-3.2-3z");
                p.Fill = Grad(false, 0.0, "#17181A", .35, "#3C3E42", 1.0, "#141517"); Put(cv, p, fx, Bt);
            }
            double gx = L + pw - 6, gw = Rr - L - 2 * pw + 12;
            Put(cv, R(gw, S - T, Grad(true, 0.0, "#1B1C1F", .12, "#0C0C0E", 1.0, "#060607"), 0), gx, T);
            Put(cv, R(gw, Bt - S - 5, Grad(true, 0.0, "#111214", .5, "#08080A", 1.0, "#0B0B0D"), 0), gx, S + 5);
            Put(cv, R(gw, 1.6, B(C("#55575C")), 0), gx, T);
            Put(cv, R(gw, 5, B(C("#2E2F33")), 0), gx, S);
            Put(cv, R(gw, 1.2, B(C("#56585D")), 0), gx, S);
            Put(cv, R(gw, 1.4, B(C("#26272A")), 0), gx, Bt - 1.4);
            Polygon refl = new Polygon(); refl.Points = PointCollection.Parse("128,97 248,97 208,228 88,228"); refl.Fill = Brushes.White; refl.Opacity = .025; cv.Children.Add(refl);
            foreach (double px in new double[] { L, Rr - pw })
            {
                Put(cv, R(pw, Bt - T + 4, Grad(false, 0.0, "#1C1D20", .28, "#4B4D52", .5, "#3A3C40", 1.0, "#1A1B1E"), 9), px, T - 2);
                Put(cv, R(pw, 2, B(C("#141517")), 0), px, S);
                Rectangle hl = R(2, Bt - T - 12, Brushes.White, 1); hl.Opacity = .06; Put(cv, hl, px + 6, T + 6);
            }
            const double by = 54;
            Put(cv, R(16, 1.8, B(C("#2C2D31")), .9), 252, by - 11);
            bool[] lit = { v.Online && Math.Abs(v.Grid) >= 1, v.Online && v.Backup >= 1, true, v.Online && v.Solar >= 1, v.Online };
            Brush on = B(C("#F4F6FA")), off = B(C("#2A2B2F"));
            int soc = v.Soc.HasValue ? Math.Max(0, Math.Min(100, v.Soc.Value)) : 0;
            for (int i = 0; i < 5; i++)
            {
                double x = Bars[i][0], w = Bars[i][1];
                Put(cv, R(w, 2.6, off, 1.3), x, by);
                if (labels)
                {
                    TextBlock tb = new TextBlock(); tb.Text = BarNames[i]; tb.FontFamily = Ui; tb.FontSize = 4.6; tb.Foreground = B(C("#6E6D71"));
                    tb.Width = 60; tb.TextAlignment = TextAlignment.Center; Put(cv, tb, x + w / 2 - 30, by + 5.2);
                }
                if (i == 2)
                {
                    if (!v.Online || !v.Soc.HasValue) continue;
                    double p = w * soc / 100, rest = w - p;
                    if (p > 0) Put(cv, Glow(R(Math.Max(2.6, p), 2.6, on, 1.3)), x, by);
                    if (rest > 1 && (v.Trend == "discharging" || v.Trend == "charging"))
                    {
                        // charge percent .. 100 %: discharging — lit to 100 % and goes out from the right edge back to the percent; charging — runs from the percent to 100 %. 1.7 s.
                        double r = rest + 1.3;
                        bool dis = v.Trend == "discharging";
                        Rectangle wave = R(dis ? r : 0, 2.6, on, 1.3);
                        DoubleAnimationUsingKeyFrames an = new DoubleAnimationUsingKeyFrames(); an.RepeatBehavior = RepeatBehavior.Forever; an.Duration = TimeSpan.FromSeconds(1.7);
                        if (dis) { K(an, 0, r); K(an, .085, r); K(an, 1.547, 0); K(an, 1.7, 0); }
                        else { K(an, 0, 0); K(an, .153, 0); K(an, 1.615, r); K(an, 1.7, r); }
                        Put(cv, Glow(wave), x + p - 1.3, by);
                        wave.BeginAnimation(Rectangle.WidthProperty, an);
                    }
                }
                else if (lit[i]) Put(cv, Glow(R(w, 2.6, on, 1.3)), x, by);
            }
            // MARSTEK on the lower glass, letter-spaced like the real station
            Canvas word = Spaced("MARSTEK", 15, 4.2, B(C("#7C7B80")));
            Put(cv, word, 260 - word.Width / 2, Bt - 32 - 14);
            // cut to the body and scale
            Canvas box = new Canvas(); box.Width = 504; box.Height = 244; box.ClipToBounds = false;
            cv.RenderTransform = new TranslateTransform(-8, -16); box.Children.Add(cv);
            Viewbox vb = new Viewbox(); vb.Width = width; vb.Child = box; vb.Stretch = Stretch.Uniform;
            return vb;
        }

        static void K(DoubleAnimationUsingKeyFrames an, double t, double val) { an.KeyFrames.Add(new LinearDoubleKeyFrame(val, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(t)))); }

        static UIElement Glow(Rectangle r)
        {
            r.Effect = new DropShadowEffect { Color = Colors.White, ShadowDepth = 0, BlurRadius = 5, Opacity = .9 };
            return r;
        }

        static Canvas Spaced(string s, double size, double spacing, Brush fill)
        {
            Canvas c = new Canvas(); double x = 0;
            Typeface tf = new Typeface(Ui, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
            foreach (char ch in s)
            {
                FormattedText ft = new FormattedText(ch.ToString(), CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tf, size, fill);
                TextBlock tb = new TextBlock(); tb.Text = ch.ToString(); tb.FontFamily = Ui; tb.FontWeight = FontWeights.Bold; tb.FontSize = size; tb.Foreground = fill;
                Canvas.SetLeft(tb, x); c.Children.Add(tb);
                x += ft.WidthIncludingTrailingWhitespace + spacing;
            }
            c.Width = x - spacing; c.Height = size * 1.4;
            return c;
        }

        // ---------- small controls ----------
        static TextBlock Txt(string s, double size, Color c, FontWeight w, FontFamily f)
        {
            TextBlock t = new TextBlock(); t.Text = s; t.FontSize = size; t.Foreground = B(c); t.FontWeight = w; t.FontFamily = f ?? Ui;
            t.TextWrapping = TextWrapping.Wrap; return t;
        }

        static Border Btn(Th t, string text, bool accent, bool enabled, Action click)
        {
            Border b = new Border(); b.CornerRadius = new CornerRadius(4); b.Height = 32; b.Padding = new Thickness(14, 0, 14, 0); b.BorderThickness = new Thickness(1);
            Color bg = accent ? t.Accent : t.Ctl, hv = accent ? Mix(t.Accent, Colors.White, .12) : t.CtlHover;
            b.Background = B(bg); b.BorderBrush = B(accent ? Color.FromArgb(30, 255, 255, 255) : t.CtlBorder);
            TextBlock tb = Txt(text, 14, accent ? Colors.White : t.T1, FontWeights.Normal, Ui); tb.VerticalAlignment = VerticalAlignment.Center; tb.TextWrapping = TextWrapping.NoWrap;
            b.Child = tb; b.Cursor = Cursors.Arrow;
            if (!enabled) { b.Opacity = .45; return b; }
            b.MouseEnter += delegate { b.Background = B(hv); };
            b.MouseLeave += delegate { b.Background = B(bg); };
            b.MouseLeftButtonUp += delegate { click(); };
            return b;
        }

        static Border IconBtn(Th t, string glyph, string tip, Action click)
        {
            Border b = new Border(); b.CornerRadius = new CornerRadius(4); b.Width = 36; b.Height = 32; b.Background = Brushes.Transparent; b.ToolTip = tip;
            TextBlock g = Txt(glyph, 16, t.T1, FontWeights.Normal, Icons); g.HorizontalAlignment = HorizontalAlignment.Center; g.VerticalAlignment = VerticalAlignment.Center;
            b.Child = g;
            b.MouseEnter += delegate { b.Background = B(t.Ctl); };
            b.MouseLeave += delegate { b.Background = Brushes.Transparent; };
            b.MouseLeftButtonUp += delegate { click(); };
            return b;
        }

        static Color Mix(Color a, Color b, double f) { return Color.FromRgb((byte)(a.R + (b.R - a.R) * f), (byte)(a.G + (b.G - a.G) * f), (byte)(a.B + (b.B - a.B) * f)); }

        // the big percent with the box cut to the digits (cap height .. baseline), like CSS text-box: trim-both cap alphabetic
        static FrameworkElement Pct(Th t, int? soc, double size)
        {
            TextBlock tb = new TextBlock(); tb.FontFamily = Disp; tb.FontWeight = FontWeights.SemiBold; tb.Foreground = B(t.T1);
            if (soc.HasValue) { tb.Inlines.Add(new System.Windows.Documents.Run(soc.Value.ToString(CultureInfo.InvariantCulture)) { FontSize = size }); tb.Inlines.Add(new System.Windows.Documents.Run("%") { FontSize = size * .62 }); }
            else { tb.Inlines.Add(new System.Windows.Documents.Run("—") { FontSize = size * .5, Foreground = B(t.T2) }); }
            double baseline = .92, cap = .70, line = 1.33;   // Segoe UI fallback values
            GlyphTypeface gt;
            if (new Typeface(Disp, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal).TryGetGlyphTypeface(out gt)) { baseline = gt.Baseline; cap = gt.CapsHeight; }
            line = Disp.LineSpacing;
            tb.LineStackingStrategy = LineStackingStrategy.BlockLineHeight; tb.LineHeight = size * line;
            tb.Margin = new Thickness(-size * .05, -(size * baseline - size * cap), 0, -(size * line - size * baseline));
            return tb;
        }

        static FrameworkElement StateLine(Th t, TrayView v, double size)
        {
            StackPanel sp = new StackPanel(); sp.Orientation = Orientation.Horizontal;
            if (!string.IsNullOrEmpty(v.Mark)) { TextBlock m = Txt(v.Mark, size, t.Warn, FontWeights.Bold, Ui); m.Margin = new Thickness(0, 0, 8, 0); sp.Children.Add(m); }
            TextBlock s = Txt(v.State, size, t.T1, FontWeights.Normal, Ui); s.TextWrapping = TextWrapping.Wrap; s.MaxWidth = 210; sp.Children.Add(s);
            return sp;
        }

        static FrameworkElement Prog(Th t, int? soc)
        {
            Grid g = new Grid(); g.Height = 4;
            int v = soc.HasValue ? Math.Max(0, Math.Min(100, soc.Value)) : 0;
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(v, 0.001), GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(100 - v, 0.001), GridUnitType.Star) });
            Border track = new Border(); track.CornerRadius = new CornerRadius(2); track.Background = B(t.Track); Grid.SetColumnSpan(track, 2); g.Children.Add(track);
            Border fill = new Border(); fill.CornerRadius = new CornerRadius(2); fill.Background = B(v < 20 ? t.Crit : v < 50 ? t.Warn : t.Ok);
            if (soc.HasValue && v > 0) g.Children.Add(fill);
            return g;
        }

        static Border Card(Th t, double width)
        {
            Border card = new Border(); card.Width = width; card.CornerRadius = new CornerRadius(8); card.Background = B(t.Card);
            card.BorderBrush = B(t.Line); card.BorderThickness = new Thickness(1); card.Margin = new Thickness(16);
            card.Effect = new DropShadowEffect { BlurRadius = 28, ShadowDepth = 8, Direction = 270, Opacity = t.Light ? .18 : .45, Color = Colors.Black };
            return card;
        }

        // ---------- the flyout (left click) ----------
        static FrameworkElement FlyoutContent(Th t, TrayView v)
        {
            Border card = Card(t, 472);
            StackPanel all = new StackPanel();
            StackPanel inner = new StackPanel(); inner.Margin = new Thickness(24, 20, 24, 24);
            inner.Children.Add(Txt(v.Title, 24, t.T1, FontWeights.SemiBold, Disp));
            StackPanel st = new StackPanel(); st.Orientation = Orientation.Horizontal; st.Margin = new Thickness(0, 4, 0, 0);
            Ellipse dot = new Ellipse(); dot.Width = dot.Height = 8; dot.Fill = B(v.Online ? t.Ok : t.T2); dot.Margin = new Thickness(0, 0, 8, 0); dot.VerticalAlignment = VerticalAlignment.Center;
            TextBlock stt = Txt(v.Status, 13, v.StatusErr ? t.Crit : t.T2, FontWeights.Normal, Ui); stt.MaxWidth = 400;
            st.Children.Add(dot); st.Children.Add(stt);
            inner.Children.Add(st);
            Grid row = new Grid(); row.Margin = new Thickness(0, 24, 0, 0);
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            FrameworkElement pic = Stancii.Picture(v, 200, 120) ?? Station(v, true, 200); pic.HorizontalAlignment = HorizontalAlignment.Left; pic.VerticalAlignment = VerticalAlignment.Top; row.Children.Add(pic);
            DockPanel rt = new DockPanel(); rt.LastChildFill = false; Grid.SetColumn(rt, 2);
            FrameworkElement pct = Pct(t, v.HasStation ? v.Soc : null, 56); DockPanel.SetDock(pct, Dock.Top); rt.Children.Add(pct);
            FrameworkElement pr = Prog(t, v.Soc); DockPanel.SetDock(pr, Dock.Bottom); rt.Children.Add(pr);
            StackPanel mid = new StackPanel(); mid.VerticalAlignment = VerticalAlignment.Center; mid.Margin = new Thickness(0, 8, 0, 8);
            mid.Children.Add(StateLine(t, v, 15));
            if (!string.IsNullOrEmpty(v.Eta)) { TextBlock eta = Txt(v.Eta, 12.5, t.T2, FontWeights.Normal, Ui); eta.Margin = new Thickness(0, 2, 0, 0); mid.Children.Add(eta); }
            rt.Children.Add(mid);
            row.Children.Add(rt);
            inner.Children.Add(row);
            all.Children.Add(inner);
            DockPanel bar = new DockPanel(); bar.Background = B(t.Bar); bar.Height = 64; bar.LastChildFill = false;
            Border gear = IconBtn(t, "", v.TSettings, delegate { CloseAll(); if (aSettings != null) aSettings(); }); gear.Margin = new Thickness(16, 0, 0, 0); DockPanel.SetDock(gear, Dock.Left); bar.Children.Add(gear);
            Border allBtn = Btn(t, v.TAll, true, true, delegate { CloseAll(); if (aAll != null) aAll(); }); allBtn.Margin = new Thickness(8, 0, 24, 0); DockPanel.SetDock(allBtn, Dock.Right); bar.Children.Add(allBtn);
            Border rf = Btn(t, v.TRefresh, false, v.CanRefresh, delegate { if (aRefresh != null) aRefresh(); }); DockPanel.SetDock(rf, Dock.Right); bar.Children.Add(rf);
            all.Children.Add(bar);
            // the bottom corners of the bar follow the card
            card.Child = all; card.ClipToBounds = false;
            all.SizeChanged += delegate(object o, SizeChangedEventArgs e) { all.Clip = new RectangleGeometry(new Rect(0, 0, e.NewSize.Width, e.NewSize.Height), 7, 7); };
            return card;
        }

        // ---------- the menu (right click) ----------
        static FrameworkElement MenuContent(Th t, TrayView v)
        {
            Border card = Card(t, 292); card.Padding = new Thickness(4);
            StackPanel sp = new StackPanel();
            Grid head = new Grid(); head.Margin = new Thickness(4, 6, 10, 8);
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(72) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            FrameworkElement mini = Stancii.Picture(v, 64, 44) ?? Station(v, false, 64); mini.VerticalAlignment = VerticalAlignment.Center; mini.HorizontalAlignment = HorizontalAlignment.Left; head.Children.Add(mini);
            StackPanel txt = new StackPanel(); Grid.SetColumn(txt, 1); txt.VerticalAlignment = VerticalAlignment.Center;
            txt.Children.Add(Txt(v.HasStation && v.Soc.HasValue ? v.Soc.Value + " %" : v.Title, 22, t.T1, FontWeights.SemiBold, Disp));
            if (v.HasStation && v.Soc.HasValue)
            {
                StackPanel sl = new StackPanel(); sl.Orientation = Orientation.Horizontal;
                if (!string.IsNullOrEmpty(v.Mark)) { TextBlock m = Txt(v.Mark, 12, t.Warn, FontWeights.Bold, Ui); m.Margin = new Thickness(0, 0, 6, 0); sl.Children.Add(m); }
                sl.Children.Add(Txt(v.State, 12, t.T2, FontWeights.Normal, Ui));
                txt.Children.Add(sl);
            }
            else txt.Children.Add(Txt(v.Status, 12, t.T2, FontWeights.Normal, Ui));
            head.Children.Add(txt);
            sp.Children.Add(head);
            sp.Children.Add(Sep(t));
            sp.Children.Add(Item(t, "", v.TOpen, true, delegate { CloseAll(); if (aOpen != null) aOpen(); }));
            if (v.HasStation) sp.Children.Add(Item(t, "", v.TRefreshNow, v.CanRefresh, delegate { CloseAll(); if (aRefresh != null) aRefresh(); }));
            else sp.Children.Add(Item(t, "", v.TFind, true, delegate { CloseAll(); if (aFind != null) aFind(); }));
            sp.Children.Add(Item(t, "", v.TSettings, true, delegate { CloseAll(); if (aSettings != null) aSettings(); }));
            if (v.TEco.Length > 0) sp.Children.Add(Item(t, "", v.TEco, true, delegate { CloseAll(); if (EcoAction != null) EcoAction(); }));
            sp.Children.Add(Sep(t));
            sp.Children.Add(Item(t, "", v.TExit, true, delegate { CloseAll(); if (aExit != null) aExit(); }));
            card.Child = sp;
            return card;
        }

        static FrameworkElement Sep(Th t) { Border s = new Border(); s.Height = 1; s.Background = B(t.Sep); s.Margin = new Thickness(-4, 4, -4, 4); return s; }

        static Border Item(Th t, string glyph, string text, bool enabled, Action click)
        {
            Border b = new Border(); b.Height = 34; b.CornerRadius = new CornerRadius(4); b.Background = Brushes.Transparent; b.Padding = new Thickness(12, 0, 12, 0);
            StackPanel sp = new StackPanel(); sp.Orientation = Orientation.Horizontal; sp.VerticalAlignment = VerticalAlignment.Center;
            TextBlock g = Txt(glyph, 16, t.T1, FontWeights.Normal, Icons); g.Width = 16; g.Margin = new Thickness(0, 0, 12, 0); g.VerticalAlignment = VerticalAlignment.Center;
            TextBlock s = Txt(text, 14, t.T1, FontWeights.Normal, Ui); s.TextWrapping = TextWrapping.NoWrap; s.VerticalAlignment = VerticalAlignment.Center;
            sp.Children.Add(g); sp.Children.Add(s); b.Child = sp;
            if (!enabled) { b.Opacity = .45; return b; }
            b.MouseEnter += delegate { b.Background = B(t.Hover); };
            b.MouseLeave += delegate { b.Background = Brushes.Transparent; };
            b.MouseLeftButtonUp += delegate { click(); };
            return b;
        }

        // ---------- windows ----------
        public static bool IsOpen { get { return fly != null || menu != null; } }

        public static void Flyout(TrayView v, Action refresh, Action all, Action settings)
        {
            aRefresh = refresh; aAll = all; aSettings = settings;
            if (Toggle("fly")) return;
            CloseAll();
            fly = Show(FlyoutContent(Theme(), v), false, "fly");
        }

        public static void Menu(TrayView v, Action open, Action refresh, Action find, Action settings, Action exit)
        {
            aOpen = open; aRefresh = refresh; aFind = find; aSettings = settings; aExit = exit;
            if (Toggle("menu")) return;
            CloseAll();
            menu = Show(MenuContent(Theme(), v), true, "menu");
        }

        // a click on the icon while the popup was open: the popup closed itself on that click (deactivated) -> do not open it again
        static bool Toggle(string what) { return closedWhat == what && (DateTime.Now - closedAt).TotalMilliseconds < 350; }

        // new data while a popup is open
        public static void Update(TrayView v)
        {
            try
            {
                Th t = Theme();
                if (fly != null) fly.Content = FlyoutContent(t, v);
                if (menu != null) menu.Content = MenuContent(t, v);
            }
            catch { }
        }

        public static void CloseAll()
        {
            Window a = fly, b = menu; fly = null; menu = null;
            try { if (a != null) a.Close(); } catch { }
            try { if (b != null) b.Close(); } catch { }
        }

        static Window Show(FrameworkElement content, bool atCursor, string what)
        {
            Window w = new Window();
            w.WindowStyle = WindowStyle.None; w.AllowsTransparency = true; w.Background = Brushes.Transparent; w.ResizeMode = ResizeMode.NoResize;
            w.ShowInTaskbar = false; w.Topmost = true; w.SizeToContent = SizeToContent.WidthAndHeight; w.ShowActivated = true;
            w.Title = "Marstek Tray"; w.Content = content;
            System.Windows.Forms.Integration.ElementHost.EnableModelessKeyboardInterop(w);
            content.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            Size sz = content.DesiredSize;
            // place next to the tray icon (taskbar at the bottom / right / top / left), inside the work area, 12 px from its edges
            System.Drawing.Point cur = WF.Cursor.Position;
            System.Drawing.Rectangle wa = WF.Screen.FromPoint(cur).WorkingArea;
            double k = 1;
            using (System.Drawing.Graphics g = System.Drawing.Graphics.FromHwnd(IntPtr.Zero)) k = g.DpiX / 96.0;
            double cx = cur.X / k, cy = cur.Y / k, l = wa.Left / k, tp = wa.Top / k, r = wa.Right / k, bt = wa.Bottom / k;
            double cw = sz.Width - 32, ch = sz.Height - 32, m = 12;
            double x = atCursor ? cx - cw : cx - cw / 2, y = atCursor ? cy - ch : cy - ch / 2;
            x = Math.Max(l + m, Math.Min(x, r - cw - m)); y = Math.Max(tp + m, Math.Min(y, bt - ch - m));
            w.Left = x - 16; w.Top = y - 16;
            w.Deactivated += delegate { if (fly == w) fly = null; if (menu == w) menu = null; closedWhat = what; closedAt = DateTime.Now; try { w.Close(); } catch { } };
            w.KeyDown += delegate(object s, KeyEventArgs e) { if (e.Key == Key.Escape) CloseAll(); };
            w.Show(); w.Activate();
            return w;
        }

        // ---------- PNG without showing (checks, site pictures): flyout + menu, dark and light, 2x ----------
        public static void Png(string dir, TrayView v)
        {
            Directory.CreateDirectory(dir);
            foreach (bool light in new bool[] { false, true })
            {
                Th t = Theme(); t.Light = light;
                Th tt = light ? LightTh(t.Accent) : DarkTh(t.Accent);
                Save(FlyoutContent(tt, v), System.IO.Path.Combine(dir, "vsplyvashka-" + (light ? "svitla" : "temna") + ".png"));
                Save(MenuContent(tt, v), System.IO.Path.Combine(dir, "menyu-" + (light ? "svitla" : "temna") + ".png"));
            }
        }

        public static void PngModels(string dir, TrayView v)
        {
            Directory.CreateDirectory(dir);
            Th tt = DarkTh(AccentColor());
            foreach (string key in Stancii.Keys)
            {
                v.ModelKey = key; v.Title = Stancii.Name(key);
                Save(FlyoutContent(tt, v), System.IO.Path.Combine(dir, "vsplyvashka-" + key + ".png"));
            }
        }

        static Th LightTh(Color acc) { Th t = new Th(); t.Light = true; t.Card = C("#F9F9F9"); t.Bar = C("#EEEEEE"); t.Line = Color.FromArgb(20, 0, 0, 0); t.T1 = C("#1B1B1B"); t.T2 = C("#5C5C5C"); t.Ok = C("#0F7B0F"); t.Warn = C("#9D5D00"); t.Crit = C("#C42B1C"); t.Track = C("#C8C8C8"); t.Ctl = C("#FEFEFE"); t.CtlHover = C("#F3F3F3"); t.CtlBorder = Color.FromArgb(30, 0, 0, 0); t.Hover = Color.FromArgb(14, 0, 0, 0); t.Sep = Color.FromArgb(22, 0, 0, 0); t.Accent = acc; return t; }
        static Th DarkTh(Color acc) { Th t = new Th(); t.Card = C("#2C2C2C"); t.Bar = C("#1C1C1C"); t.Line = Color.FromArgb(18, 255, 255, 255); t.T1 = Colors.White; t.T2 = C("#C5C5C5"); t.Ok = C("#6CCB5F"); t.Warn = C("#FCE100"); t.Crit = C("#FF99A4"); t.Track = C("#484848"); t.Ctl = C("#2D2D2D"); t.CtlHover = C("#353535"); t.CtlBorder = Color.FromArgb(20, 255, 255, 255); t.Hover = Color.FromArgb(16, 255, 255, 255); t.Sep = Color.FromArgb(22, 255, 255, 255); t.Accent = acc; return t; }

        static void Save(FrameworkElement e, string file)
        {
            e.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            e.Arrange(new Rect(e.DesiredSize));
            e.UpdateLayout();
            RenderTargetBitmap bmp = new RenderTargetBitmap((int)Math.Ceiling(e.DesiredSize.Width * 2), (int)Math.Ceiling(e.DesiredSize.Height * 2), 192, 192, PixelFormats.Pbgra32);
            bmp.Render(e);
            PngBitmapEncoder enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(bmp));
            using (FileStream fs = File.Create(file)) enc.Save(fs);
        }
    }
}
