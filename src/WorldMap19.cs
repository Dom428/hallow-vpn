// Hallow VPN 1.9 - drawing the world as solid countries (MapWorld.cs): land with thin borders, your country and the server's country
// lit up. The finished land is kept as a picture for the current view and size, so the pulse (20 frames a
// second) only redraws the dots and the line; while the view eases, a lighter version of the shapes is drawn directly.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace HallowVPN
{
    public partial class MapView
    {
        public string HomeCode;   // your country (Windows' region setting), to light it up; null = unknown

        class Shape19 { public string Code; public Geometry Fine, Light; }
        static List<Shape19> shapes19; static bool shapesRead;
        static List<Shape19> Shapes19()
        {
            if (shapesRead) return shapes19;
            shapesRead = true;
            var w = Places.World; if (w == null) return null;
            shapes19 = w.Countries.Select(c => new Shape19 { Code = c.Code, Fine = Geo19(c.Rings, 0), Light = Geo19(c.Rings, 0.25) }).ToList();
            return shapes19;
        }
        // map units: x = lon, y = -lat. The cut along the 180th meridian (eastern Russia, Fiji) is filled but gets no border line
        static Geometry Geo19(List<double[][]> rings, double tol)
        {
            var g = new StreamGeometry { FillRule = FillRule.EvenOdd };
            using (var ctx = g.Open())
                foreach (var r0 in rings)
                {
                    var r = tol > 0 ? WorldShapes.Simplify(r0, tol) : r0; if (r.Length < 3) continue;
                    ctx.BeginFigure(new Point(r[0][0], -r[0][1]), true, false);
                    for (int i = 1; i <= r.Length; i++) { var a = r[i - 1]; var b = r[i % r.Length]; ctx.LineTo(new Point(b[0], -b[1]), !(Math.Abs(a[0]) > 179.9 && Math.Abs(b[0]) > 179.9), true); }
                }
            g.Freeze(); return g;
        }
        public static bool HasWorld { get { return Shapes19() != null; } }

        static bool Same(string a, string b) { return a != null && b != null && string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }
        static Brush Tint(Brush b, double opacity) { var c = b.Clone(); c.Opacity = opacity; c.Freeze(); return c; }

        void DrawLand19(DrawingContext dc, MapViewBox v, double w, double h, bool light)
        {
            var bg = Ui.R("MapBg"); dc.DrawRectangle(bg, null, new Rect(0, 0, w, h));
            double s = Scale(v); var o = Project(v, 0, 0); double sy = s * (1 + v.Tall);
            var land = Ui.R("MapLand"); var line = new Pen(Tint(bg, 0.75), (s >= 4 ? 1.0 : 0.7) / s) { LineJoin = PenLineJoin.Round }; line.Freeze();
            string server = State != "off" ? ServerCode : null; var hot = Ui.R(State == "on" ? "Green" : "Amber");
            var mine = Tint(Ui.R("TextSoft"), 0.2); var theirs = Tint(hot, 0.34); var picked = Tint(Ui.R("AccentBrush"), 0.3);
            // the world is centred on 12 E, so the strip past 180 E (the tip of Russia, western Alaska) is drawn once more on the right
            foreach (var shift in new[] { 0, 360 })
            {
                if (shift > 0 && Project(v, 180, 0).X > w) break;
                var m = new MatrixTransform(s, 0, 0, sy, o.X + shift * s, o.Y); m.Freeze();
                dc.PushTransform(m);
                foreach (var c in Shapes19())
                {
                    var g = light ? c.Light : c.Fine; if (g.IsEmpty()) continue;
                    if (shift > 0 && g.Bounds.Left > -120) continue;
                    dc.DrawGeometry(land, line, g);
                    if (Same(c.Code, server)) dc.DrawGeometry(theirs, null, g);
                    else if (Same(c.Code, Selected)) dc.DrawGeometry(picked, null, g);
                    else if (Same(c.Code, HomeCode)) dc.DrawGeometry(mine, null, g);
                }
                dc.Pop();
            }
        }

        BitmapSource landPic; string landKey;
        public int LandDrawn;   // tests: how often the picture was made
        void Land19(DrawingContext dc, MapViewBox v, double w, double h)
        {
            if (Ease > 0.0001 && Ease < 0.9999) { DrawLand19(dc, v, w, h, true); return; }
            double dpi = 1; try { dpi = Math.Max(1, VisualTreeHelper.GetDpi(this).DpiScaleX); } catch { }
            int pw = (int)Math.Ceiling(w * dpi), ph = (int)Math.Ceiling(h * dpi);
            if ((long)pw * ph > 16000000) { DrawLand19(dc, v, w, h, true); return; }   // an enormous window: no 64 MB picture
            var key = string.Join("|", new object[] { pw, ph, dpi, v.Lon, v.Lat, v.Zoom, v.Tall, v.Off, HomeCode, Selected, State, State == "off" ? null : ServerCode, Ui.R("MapBg"), Ui.R("MapLand"), Ui.R("Green"), Ui.R("AccentBrush") }.Select(x => Convert.ToString(x, CultureInfo.InvariantCulture)));
            if (landPic == null || landKey != key)
            {
                var dv = new DrawingVisual(); using (var c = dv.RenderOpen()) DrawLand19(c, v, w, h, false);
                var r = new RenderTargetBitmap(pw, ph, 96 * dpi, 96 * dpi, PixelFormats.Pbgra32); r.Render(dv); r.Freeze();
                landPic = r; landKey = key; LandDrawn++;
            }
            dc.DrawImage(landPic, new Rect(0, 0, pw / dpi, ph / dpi));
        }

        // you -> the server: a wide soft line under a thin one that brightens toward the server
        void Arc19(DrawingContext dc, Point a, Point b, Brush hot)
        {
            double dist = (b - a).Length; if (dist <= 6) return;
            var mid = new Point((a.X + b.X) / 2, (a.Y + b.Y) / 2 - Math.Min(90, dist * 0.32));
            var arc = new StreamGeometry(); using (var ctx = arc.Open()) { ctx.BeginFigure(a, false, false); ctx.QuadraticBezierTo(mid, b, true, false); } arc.Freeze();
            var hc = ((SolidColorBrush)hot).Color; var hs = ((SolidColorBrush)Ui.R("TextSoft")).Color;
            var soft = new Pen(Tint(hot, 0.16), 7) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }; soft.Freeze(); dc.DrawGeometry(null, soft, arc);
            var fade = new LinearGradientBrush { MappingMode = BrushMappingMode.Absolute, StartPoint = a, EndPoint = b };
            fade.GradientStops.Add(new GradientStop(Color.FromArgb(190, hs.R, hs.G, hs.B), 0)); fade.GradientStops.Add(new GradientStop(hc, 0.55)); fade.Freeze();
            var pen = new Pen(fade, 2) { DashStyle = State == "connecting" ? new DashStyle(new double[] { 3, 3 }, 0) : DashStyles.Solid, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }; pen.Freeze();
            dc.DrawGeometry(null, pen, arc);
        }
    }
}
