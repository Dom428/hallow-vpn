// Hallow VPN 1.7 - the Connection page's world map (1.9: solid countries instead of dots - WorldMap19.cs): drawn in WPF (vector, scales with the window) from the embedded land dots
// (src\map\land.txt, made with Natural Earth - see MapLand.cs), or a plain latitude / longitude grid when that file isn't built in.
// On it: a dot for every country Hallow VPN knows servers in, the connected (or connecting) server's dot with a soft pulse, and an
// arc from "you" - only your COUNTRY, from Windows' own region setting (no lookup, never a precise place) - to the server. When
// connected the view eases toward the two. Calm: the pulse only runs while nothing else needs the PC (never during a game) at
// 20 frames a second, and the easing is one short animation.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace HallowVPN
{
    public static class Places
    {
        // approximate places for Nord's countries (the capital or the main server city) - lat, lon. Only for drawing dots.
        const string Table =
            "ad 42.5 1.5|ae 24.5 54.4|af 34.5 69.2|ag 17.1 -61.8|al 41.3 19.8|am 40.2 44.5|ao -8.8 13.2|ar -34.6 -58.4|at 48.2 16.4|au -33.9 151.2|" +
            "az 40.4 49.9|ba 43.9 18.4|bb 13.1 -59.6|bd 23.8 90.4|be 50.8 4.4|bf 12.4 -1.5|bg 42.7 23.3|bh 26.2 50.6|bj 6.4 2.4|bm 32.3 -64.8|" +
            "bn 4.9 114.9|bo -16.5 -68.1|br -23.5 -46.6|bs 25.0 -77.4|bt 27.5 89.6|bw -24.6 25.9|bz 17.3 -88.8|ca 43.7 -79.4|ch 47.4 8.5|cl -33.4 -70.7|" +
            "co 4.7 -74.1|cr 9.9 -84.1|cv 14.9 -23.5|cy 35.2 33.4|cz 50.1 14.4|de 50.1 8.7|dk 55.7 12.6|do 18.5 -69.9|dz 36.8 3.1|ec -0.2 -78.5|" +
            "ee 59.4 24.8|eg 30.0 31.2|es 40.4 -3.7|et 9.0 38.7|fi 60.2 24.9|fj -18.1 178.4|fr 48.9 2.4|gb 51.5 -0.1|ge 41.7 44.8|gh 5.6 -0.2|" +
            "gl 64.2 -51.7|gm 13.5 -16.6|gr 38.0 23.7|gt 14.6 -90.5|gu 13.4 144.8|gy 6.8 -58.2|hk 22.3 114.2|hn 14.1 -87.2|hr 45.8 16.0|hu 47.5 19.0|" +
            "id -6.2 106.8|ie 53.3 -6.3|il 32.1 34.8|im 54.2 -4.5|in 19.1 72.9|iq 33.3 44.4|is 64.1 -21.9|it 45.5 9.2|je 49.2 -2.1|jm 18.0 -76.8|" +
            "jo 31.9 35.9|jp 35.7 139.7|ke -1.3 36.8|kg 42.9 74.6|kh 11.6 104.9|km -11.7 43.3|kr 37.6 127.0|kw 29.4 48.0|ky 19.3 -81.4|kz 43.2 76.9|" +
            "la 18.0 102.6|lb 33.9 35.5|lc 14.0 -61.0|li 47.1 9.5|lk 6.9 79.9|lr 6.3 -10.8|lt 54.7 25.3|lu 49.6 6.1|lv 56.9 24.1|ly 32.9 13.2|" +
            "ma 33.6 -7.6|mc 43.7 7.4|md 47.0 28.9|me 42.4 19.3|mg -18.9 47.5|mk 42.0 21.4|mm 16.9 96.2|mn 47.9 106.9|mr 18.1 -16.0|mt 35.9 14.5|" +
            "mu -20.2 57.5|mv 4.2 73.5|mw -14.0 33.8|mx 19.4 -99.1|my 3.1 101.7|mz -25.9 32.6|nl 52.4 4.9|no 59.9 10.8|np 27.7 85.3|nz -36.8 174.8|" +
            "pa 9.0 -79.5|pe -12.0 -77.0|pg -9.4 147.2|ph 14.6 121.0|pk 24.9 67.0|pl 52.2 21.0|pr 18.5 -66.1|pt 38.7 -9.1|py -25.3 -57.6|qa 25.3 51.5|" +
            "ro 44.4 26.1|rs 44.8 20.5|sc -4.6 55.5|se 59.3 18.1|sg 1.35 103.8|si 46.1 14.5|sk 48.1 17.1|sl 8.5 -13.2|sn 14.7 -17.5|so 2.0 45.3|" +
            "sr 5.9 -55.2|sv 13.7 -89.2|td 12.1 15.0|th 13.8 100.5|tj 38.6 68.8|tn 36.8 10.2|tr 41.0 29.0|tt 10.7 -61.5|tw 25.0 121.6|tz -6.8 39.3|" +
            "ua 50.5 30.5|us 39.8 -98.6|uy -34.9 -56.2|uz 41.3 69.3|ve 10.5 -66.9|vn 10.8 106.7|ye 15.4 44.2|za -26.2 28.0|zm -15.4 28.3";
        static Dictionary<string, Point> table;
        // lat, lon as (X = lon, Y = lat); null for an unknown code
        public static Point? Of(string code)
        {
            if (table == null)
            {
                var t = new Dictionary<string, Point>(StringComparer.OrdinalIgnoreCase);
                foreach (var e in Table.Split('|')) { var p = e.Split(' '); t[p[0]] = new Point(double.Parse(p[2], CultureInfo.InvariantCulture), double.Parse(p[1], CultureInfo.InvariantCulture)); }
                table = t;
            }
            if (string.IsNullOrEmpty(code)) return null;
            var c = code.Trim(); if (c.Equals("uk", StringComparison.OrdinalIgnoreCase)) c = "gb";
            Point pt; return table.TryGetValue(c, out pt) ? pt : (Point?)null;
        }
        public static int Count { get { Of("us"); return table.Count; } }
        // "you": the country of Windows' own region setting (Settings > Time & language > Region) - a setting on this PC, not a
        // lookup. Null when it isn't a country the map knows. Tests and --snap set it.
        public static Func<string> HomeCountry = () => { try { return RegionInfo.CurrentRegion.TwoLetterISORegionName; } catch { return null; } };

        // 1.9: the country shapes (null when that file is missing or damaged - then the 1.7 dots)
        static WorldShapes world; static bool worldRead;
        public static WorldShapes World
        {
            get
            {
                if (worldRead) return world;
                worldRead = true;
                try { using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("HallowVPN.World.txt")) if (s != null) using (var r = new StreamReader(s)) world = WorldShapes.Parse(r.ReadToEnd()); } catch { world = null; }
                return world;
            }
        }
        static LandGrid land; static bool landRead;
        public static LandGrid Land
        {
            get
            {
                if (landRead) return land;
                landRead = true;
                try { using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("HallowVPN.Land.txt")) if (s != null) using (var r = new StreamReader(s)) land = LandGrid.Parse(r.ReadToEnd()); } catch { land = null; }
                return land;
            }
        }
    }

    // a view of the map: the centre (lon, lat) and a zoom (1 = the whole world fills the width)
    public struct MapViewBox
    {
        public double Lon, Lat, Zoom, Off;   // Off: where the centre sits across the card (0.5 = the middle)
        public double Tall;   // 1.9: close up, north-south is stretched a little (0 = not), so countries far from the equator keep their shape
        // 1.7.1: the whole world is 360 x 144 degrees (86 N to 58 S) - the map keeps that 2.5 : 1 shape at every window size
        public const double Span = 144;
        public static readonly MapViewBox World = new MapViewBox { Lon = 12, Lat = 14, Zoom = 1, Off = 0.5 };
        // eases toward the server's region: both ends of the arc in view (and a little room), never closer than 2x
        public static MapViewBox Around(Point? from, Point to)
        {
            var a = from ?? to;
            double lon0 = Math.Min(a.X, to.X), lon1 = Math.Max(a.X, to.X), lat0 = Math.Min(a.Y, to.Y), lat1 = Math.Max(a.Y, to.Y);
            double tall = Math.Min(0.4, 1 / Math.Cos(Math.Min(70, Math.Abs((lat0 + lat1) / 2)) * Math.PI / 180) - 1);
            double w = Math.Max(lon1 - lon0, 1) + 70, h = (Math.Max(lat1 - lat0, 1) + 40) * (1 + tall);
            double z = Math.Max(1, Math.Min(2.0, Math.Min(360 / w, 140 / h)));
            if (z < 1.25) return World;   // far apart: the whole world shows both best
            return new MapViewBox { Lon = (lon0 + lon1) / 2, Lat = (lat0 + lat1) / 2, Zoom = z, Off = 0.5, Tall = tall };   // 1.7.1: the status has its own panel - centred
        }
        public static MapViewBox Lerp(MapViewBox a, MapViewBox b, double t) { return new MapViewBox { Lon = a.Lon + (b.Lon - a.Lon) * t, Lat = a.Lat + (b.Lat - a.Lat) * t, Zoom = a.Zoom + (b.Zoom - a.Zoom) * t, Off = a.Off + (b.Off - a.Off) * t, Tall = a.Tall + (b.Tall - a.Tall) * t }; }
    }

    // 1.7.1: a dot on the map - a country Hallow VPN knows servers in
    public class MapSpot
    {
        public string Code, Name; public double Lon, Lat;
    }

    public partial class MapView : FrameworkElement
    {
        public static readonly DependencyProperty PulseProperty = DependencyProperty.Register("Pulse", typeof(double), typeof(MapView), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
        public double Pulse { get { return (double)GetValue(PulseProperty); } set { SetValue(PulseProperty, value); } }
        public static readonly DependencyProperty EaseProperty = DependencyProperty.Register("Ease", typeof(double), typeof(MapView), new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsRender));
        public double Ease { get { return (double)GetValue(EaseProperty); } set { SetValue(EaseProperty, value); } }

        public List<MapSpot> Spots = new List<MapSpot>();   // server countries (X = lon, Y = lat)
        public string Selected;                              // 1.7.1: the country picked on the map or in the list
        public string ServerCode;                            // the country of the connected / connecting server
        public Action<string> OnPick, OnOpen;                // 1.7.1: a click / tap on a dot picks it, a double-click connects
        public Point? Home;                                  // you: a country, approximately
        public Point? Server;                                // the connected / connecting server
        public string State = "off";                         // off / connecting / on
        public bool Still;                                   // --snap: no animations
        MapViewBox from = MapViewBox.World, to = MapViewBox.World;
        bool pulsing;

        public MapView() { ClipToBounds = true; SnapsToDevicePixels = false; Unloaded += (s, e) => StopPulse(); }

        // what the map shows; animates (eases) to a new view only when the view really changes
        public void Set(List<MapSpot> spots, Point? home, Point? server, string state, bool animate)
        {
            Spots = spots ?? new List<MapSpot>(); Home = home; Server = server; State = state;
            var target = server != null && state == "on" ? MapViewBox.Around(home, server.Value) : MapViewBox.World;
            if (Math.Abs(target.Lon - to.Lon) > 0.01 || Math.Abs(target.Lat - to.Lat) > 0.01 || Math.Abs(target.Zoom - to.Zoom) > 0.001)
            {
                from = MapViewBox.Lerp(from, to, Ease); to = target;
                if (animate && !Still)
                {
                    var a = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(1100)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut } };
                    Timeline.SetDesiredFrameRate(a, 40);
                    BeginAnimation(EaseProperty, a);
                }
                else { BeginAnimation(EaseProperty, null); Ease = 1; from = to; }
            }
            InvalidateVisual();
        }
        public MapViewBox View { get { return MapViewBox.Lerp(from, to, Ease); } }
        // the soft pulse on the server's dot: a slow ring, 20 frames a second; off during games and in --snap
        public void PulseOn(bool on)
        {
            if (Still) { Pulse = on ? 0.45 : 0; return; }
            if (on == pulsing) return;
            pulsing = on;
            if (!on) { StopPulse(); return; }
            var a = new DoubleAnimation(0, 1, TimeSpan.FromSeconds(2.2)) { RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } };
            Timeline.SetDesiredFrameRate(a, 20);
            BeginAnimation(PulseProperty, a);
        }
        void StopPulse() { pulsing = false; BeginAnimation(PulseProperty, null); Pulse = 0; }

        // 1.7.1: equirectangular, FITTED into the box (never cropped): at zoom 1 the whole world shows, keeping its shape, centred
        // zoomed in (connected), a big map stops at MaxPxPerDegree - a maximized window shows more of the region, not giant dots
        public const double MaxPxPerDegree = 8;   // 1.9: 8 (was 6) - solid land can be shown closer than dots
        public static double ScaleFor(MapViewBox v, double w, double h)
        {
            double fit = Math.Min(Math.Max(1, w) / 360, Math.Max(1, h) / MapViewBox.Span);
            double z = v.Zoom <= 1 ? v.Zoom : Math.Min(v.Zoom, Math.Max(1, MaxPxPerDegree / fit));
            return fit * z;
        }
        public static Point ProjectFor(MapViewBox v, double w, double h, double lon, double lat)
        {
            double s = ScaleFor(v, w, h);
            return new Point(w * v.Off + (lon - v.Lon) * s, h / 2 - (lat - v.Lat) * s * (1 + v.Tall));
        }
        public double Scale(MapViewBox v) { return ScaleFor(v, ActualWidth, ActualHeight); }
        public Point Project(MapViewBox v, double lon, double lat) { return ProjectFor(v, ActualWidth, ActualHeight, lon, lat); }

        // ---- 1.7.1: picking a dot with the mouse or a finger (keyboard users have the Locations list)
        public const double HitRadius = 13;   // pixels around a dot that count - roomy enough for a fingertip
        // the country whose dot is nearest to p (within the radius), or null
        public static string HitCode(IList<MapSpot> spots, MapViewBox v, double w, double h, Point p, double radius = HitRadius)
        {
            if (spots == null || spots.Count == 0 || w < 2 || h < 2) return null;
            var pts = spots.Select(x => ProjectFor(v, w, h, x.Lon, x.Lat)).ToList();
            int i = Nearest(pts, p, radius);
            return i < 0 ? null : spots[i].Code;
        }
        public static int Nearest(IList<Point> pts, Point p, double radius)
        {
            int best = -1; double bd = radius * radius;
            for (int i = 0; i < pts.Count; i++) { double dx = pts[i].X - p.X, dy = pts[i].Y - p.Y, d = dx * dx + dy * dy; if (d <= bd) { bd = d; best = i; } }
            return best;
        }
        public string CodeAt(Point p)
        {
            var spots = Spots.ToList();
            if (Server != null && State != "off" && ServerCode != null) spots.Add(new MapSpot { Code = ServerCode, Lon = Server.Value.X, Lat = Server.Value.Y });
            return HitCode(spots, View, ActualWidth, ActualHeight, p);
        }
        string hover; System.Windows.Controls.ToolTip tip;
        public string Hover { get { return hover; } }
        string NameOf(string code) { var s = Spots.FirstOrDefault(x => string.Equals(x.Code, code, StringComparison.OrdinalIgnoreCase)); return s != null && s.Name != null ? s.Name : code; }
        protected override void OnMouseMove(System.Windows.Input.MouseEventArgs e)
        {
            base.OnMouseMove(e);
            var p = e.GetPosition(this); var code = CodeAt(p);
            Cursor = code != null ? System.Windows.Input.Cursors.Hand : null;
            if (code != hover) { hover = code; InvalidateVisual(); }
            if (code == null) { if (tip != null) tip.IsOpen = false; return; }
            if (tip == null) tip = new System.Windows.Controls.ToolTip { Placement = System.Windows.Controls.Primitives.PlacementMode.Relative, PlacementTarget = this };
            tip.Content = NameOf(code); tip.HorizontalOffset = p.X + 14; tip.VerticalOffset = p.Y + 16; tip.IsOpen = true;
        }
        protected override void OnMouseLeave(System.Windows.Input.MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            if (tip != null) tip.IsOpen = false;
            if (hover != null) { hover = null; InvalidateVisual(); }
        }
        protected override void OnMouseLeftButtonDown(System.Windows.Input.MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            if (Click(e.GetPosition(this), e.ClickCount)) e.Handled = true;
        }
        // a click / tap at p: once picks the dot there, twice connects to it; false when p isn't on a dot
        public bool Click(Point p, int count)
        {
            var code = CodeAt(p); if (code == null) return false;
            if (count >= 2) { if (OnOpen != null) OnOpen(code); }
            else { Selected = code; InvalidateVisual(); if (OnPick != null) OnPick(code); }
            return true;
        }

        static Geometry landGeo, gridGeo;
        static Geometry LandGeometry()
        {
            if (landGeo != null) return landGeo;
            var land = Places.Land; if (land == null) return null;
            var g = new StreamGeometry(); double r = land.Step * 0.27;
            using (var ctx = g.Open())
                foreach (var d in land.Dots)
                {   // a small circle in map units (x = lon, y = -lat)
                    double x = d.Value, y = -d.Key;
                    ctx.BeginFigure(new Point(x - r, y), true, true);
                    ctx.ArcTo(new Point(x + r, y), new Size(r, r), 0, false, SweepDirection.Clockwise, false, false);
                    ctx.ArcTo(new Point(x - r, y), new Size(r, r), 0, false, SweepDirection.Clockwise, false, false);
                }
            g.Freeze(); landGeo = g; return g;
        }
        static Geometry GridGeometry()
        {
            if (gridGeo != null) return gridGeo;
            var g = new StreamGeometry();
            using (var ctx = g.Open())
            {
                for (int lon = -180; lon <= 180; lon += 20) { ctx.BeginFigure(new Point(lon, -80), false, false); ctx.LineTo(new Point(lon, 60), true, false); }
                for (int lat = -60; lat <= 80; lat += 20) { ctx.BeginFigure(new Point(-180, -lat), false, false); ctx.LineTo(new Point(180, -lat), true, false); }
            }
            g.Freeze(); gridGeo = g; return g;
        }
        public static bool HasLand { get { return Places.Land != null; } }

        // 1.7: the land as dots (or a plain grid) - only when the country shapes aren't built in
        void Dots17(DrawingContext dc, MapViewBox v, double s, double w, double h)
        {
            dc.DrawRectangle(Ui.R("MapBg"), null, new Rect(0, 0, w, h));
            // map units -> pixels
            var o = Project(v, 0, 0);
            var m = new MatrixTransform(s, 0, 0, s * (1 + v.Tall), o.X, o.Y); m.Freeze();
            dc.PushTransform(m);
            var land = LandGeometry();
            if (land != null) dc.DrawGeometry(Ui.R("MapLand"), null, land);
            else { var pen = new Pen(Ui.R("MapGrid"), 1 / s); pen.Freeze(); dc.DrawGeometry(null, pen, GridGeometry()); }
            dc.Pop();
            if (land == null)
            {   // the fallback grid: the equator a step brighter
                var eq = new Pen(Ui.R("MapLand"), 1); eq.Freeze();
                dc.DrawLine(eq, Project(v, -180, 0), Project(v, 180, 0));
            }
        }

        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth, h = ActualHeight; if (w < 2 || h < 2) return;
            var v = View; double s = Scale(v);
            if (HasWorld) Land19(dc, v, w, h); else Dots17(dc, v, s, w, h);
            // the server countries
            var dot = Ui.R("MapDot"); double dr = Math.Min(3.4, 2.1 + v.Zoom * 0.5); var halo = new Pen(Ui.R("MapBg"), 1); halo.Freeze();   // 1.9: smaller, with a thin edge against the land
            foreach (var c in Spots)
            {
                var p = Project(v, c.Lon, c.Lat);
                bool on = string.Equals(c.Code, hover, StringComparison.OrdinalIgnoreCase);
                dc.DrawEllipse(on ? Ui.R("Text") : dot, halo, p, on ? dr + 1.5 : dr, on ? dr + 1.5 : dr);
            }
            // 1.7.1: the picked country: an accent ring
            var sel = Selected == null ? null : Spots.FirstOrDefault(x => string.Equals(x.Code, Selected, StringComparison.OrdinalIgnoreCase));
            if (sel != null)
            {
                var p = Project(v, sel.Lon, sel.Lat);
                var pen = new Pen(Ui.R("AccentBrush"), 2); pen.Freeze();
                dc.DrawEllipse(null, pen, p, 7.5, 7.5); dc.DrawEllipse(Ui.R("AccentBrush"), null, p, 3, 3);
            }
            var key = State == "on" ? "Green" : State == "connecting" ? "Amber" : "AccentBrush";
            var hot = Ui.R(key);
            // the arc: you -> the server
            if (Home != null && Server != null && State != "off")
            {
                Point a = Project(v, Home.Value.X, Home.Value.Y), b = Project(v, Server.Value.X, Server.Value.Y);
                Arc19(dc, a, b, hot);
            }
            if (Home != null)
            {   // you: a hollow ring (a country, never a precise place)
                var p = Project(v, Home.Value.X, Home.Value.Y);
                var ring = new Pen(Ui.R("TextSoft"), 1.6); ring.Freeze();
                dc.DrawEllipse(Ui.R("MapBg"), ring, p, 4.5, 4.5);
            }
            if (Server != null && State != "off")
            {
                var p = Project(v, Server.Value.X, Server.Value.Y);
                var t = Pulse;
                if (t > 0) { dc.PushOpacity(Math.Max(0, 0.55 * (1 - t))); dc.DrawEllipse(hot, null, p, 6 + 18 * t, 6 + 18 * t); dc.Pop(); }
                dc.PushOpacity(0.28); dc.DrawEllipse(hot, null, p, 9, 9); dc.Pop();
                dc.DrawEllipse(hot, null, p, 5, 5);
            }
        }
    }
}
