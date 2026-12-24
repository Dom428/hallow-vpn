// Hallow VPN 1.9 tests: the world map as country shapes - the converter on made-up GeoJSON, the text form (and damaged ones), the built-in
// map, the close-up shape, and the drawn picture (made once, not on every pulse). Nothing is looked up or connected.
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace HallowVPN.Tests
{
    static class V19Tests
    {
        const string Two = "{\"type\":\"FeatureCollection\",\"features\":[" +
            "{\"type\":\"Feature\",\"properties\":{\"ISO_A2\":\"-99\",\"ISO_A2_EH\":\"FR\"},\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[[0,0],[5,0.001],[10,0],[10,10],[0,10],[0,0]],[[4,4],[6,4],[6,6],[4,6],[4,4]]]}}," +
            "{\"type\":\"Feature\",\"properties\":{\"ISO_A2_EH\":\"-99\"},\"geometry\":{\"type\":\"MultiPolygon\",\"coordinates\":[[[[-20,-20],[-10,-20],[-10,-10],[-20,-20]]],[[[50,50],[50.01,50],[50.01,50.01],[50,50]]]]}}," +
            "{\"type\":\"Feature\",\"properties\":{\"ISO_A2_EH\":\"AQ\"},\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[[0,-80],[10,-80],[10,-70],[0,-80]]]}}]}";

        public static void Run(Action<bool, string> ok)
        {
            var w = WorldShapes.FromGeoJson(Two, 0.05, 0.1);
            ok(w.Countries.Count == 2 && w.Countries[0].Code == "fr" && w.Countries[1].Code == "--", "1.9 world: codes read (France's fallback field), a country without one is --, Antarctica is left out");
            ok(w.Countries[0].Rings.Count == 2 && w.Countries[0].Rings[0].Length == 4 && w.Countries[1].Rings.Count == 1, "1.9 world: a point on a straight line and a speck of an island are dropped, the lake is kept");
            ok(w.At(2, 2) == "fr" && w.At(5, 5) == null && w.At(30, 30) == null && w.At(-11, -18) == "--", "1.9 world: which country is at a place (the lake and the sea: none)");
            var back = WorldShapes.Parse(w.ToText("made-up"));
            ok(back != null && back.PointCount == w.PointCount && back.Countries.Select(c => c.Code).SequenceEqual(w.Countries.Select(c => c.Code)) && back.Countries[1].Rings[0].Zip(w.Countries[1].Rings[0], (a, b) => Math.Abs(a[0] - b[0]) < 0.011 && Math.Abs(a[1] - b[1]) < 0.011).All(x => x), "1.9 world: the text form reads back (west and south too)");
            var good = w.ToText(null);
            ok(new[] { null, "", "nonsense", "scale 0\nfr ???", "fr ??????", "scale 50\nfr", "scale 50\nfr ??", "scale 50\nfr \x01\x02\x03", "scale 50\nfr ~~~~~~~~~~~~", good.Replace("fr ", "fra ") }.All(t => WorldShapes.Parse(t) == null), "1.9 world: a missing or damaged file reads as none (the map draws its dots)");
            bool threw = false; try { WorldShapes.FromGeoJson("{\"features\":[]}", 0.05, 0.1); } catch (ArgumentException) { threw = true; } ok(threw, "1.9 world: a file without countries is refused");

            var map = Places.World;
            ok(map != null && map.Countries.Count > 200 && map.PointCount > 15000 && map.PointCount < 40000, "1.9 map: the country shapes are built in: " + (map == null ? 0 : map.Countries.Count) + " countries, " + (map == null ? 0 : map.PointCount) + " points");
            string raw; using (var s = typeof(Places).Assembly.GetManifestResourceStream("HallowVPN.World.txt")) using (var r = new StreamReader(s)) raw = r.ReadToEnd();
            ok(raw.Contains("Made with Natural Earth") && raw.Length < 100000, "1.9 map: credits Natural Earth and stays small (" + raw.Length / 1024 + " KB)");
            ok(map.At(2.4, 48.5) == "fr" && map.At(10, 61) == "no" && map.At(-98.6, 39.8) == "us" && map.At(134, -25) == "au" && map.At(28.2, -29.5) == "ls" && map.At(-40, 35) == null && map.At(-86.5, 44) == "us", "1.9 map: France, Norway, the US, Australia, Lesotho inside South Africa; the Atlantic is water");

            // close up, the shape is kept: a degree north is longer on screen than a degree east, never more than 1.4x; the world stays as it was
            var us = MapViewBox.Around(Places.Of("US"), new Point(-74, 40.7)); var sg = MapViewBox.Around(Places.Of("SG"), Places.Of("MY").Value);
            ok(us.Tall > 0.25 && us.Tall <= 0.4 && sg.Tall < 0.01 && MapViewBox.World.Tall == 0 && Math.Abs(MapViewBox.Lerp(MapViewBox.World, us, 0.5).Tall - us.Tall / 2) < 1e-9, "1.9 map: the US keeps its shape close up (" + us.Tall.ToString("0.00") + "), Singapore needs nothing, the world view is unchanged");
            foreach (var sz in new[] { new Size(700, 300), new Size(1440, 576), new Size(360, 260) })
                foreach (var pair in new[] { new[] { "GB", "SE" }, new[] { "US", "CA" }, new[] { "NO", "IS" }, new[] { "AU", "NZ" } })
                {
                    var a = Places.Of(pair[0]).Value; var b = Places.Of(pair[1]).Value; var v = MapViewBox.Around(a, b);
                    var pa = MapView.ProjectFor(v, sz.Width, sz.Height, a.X, a.Y); var pb = MapView.ProjectFor(v, sz.Width, sz.Height, b.X, b.Y); var box = new Rect(8, 8, sz.Width - 16, sz.Height - 16);
                    if (!box.Contains(pa) || !box.Contains(pb)) ok(false, "1.9 map: both ends in view: " + pair[0] + "-" + pair[1] + " at " + sz);
                }
            ok(true, "1.9 map: you and the server are both in view, at three sizes");

            // the picture: made once for a view, not again while the dot pulses; again when the state or the size changes
            var mv = new MapView { Still = true, HomeCode = "US", ServerCode = "US" };
            Lay(mv, 900, 360); mv.Set(new List<MapSpot>(), Places.Of("US"), new Point(-74, 40.7), "on", false);
            var p1 = Shot(mv, 900, 360, "us"); int n1 = mv.LandDrawn;
            for (int i = 1; i <= 5; i++) { mv.Pulse = i / 6.0; Shot(mv, 900, 360, null); }
            ok(n1 >= 1 && mv.LandDrawn == n1, "1.9 map: the land is drawn once, not on every pulse (" + mv.LandDrawn + ")");
            mv.Pulse = 0; var sea = mv.Project(mv.View, -60, 32); var land = mv.Project(mv.View, -105, 36); var other = mv.Project(mv.View, -103, 26);
            Func<Color[,], Point, Color> at = (px, p) => px[(int)p.X, (int)p.Y];
            var cs = at(p1, sea); var cl = at(p1, land); var co = at(p1, other);
            ok(cl.G > cl.R && cl.G > cs.G + 30 && co.G < cl.G - 18 && co != cs, "1.9 map: the server's country is lit green, its neighbour is plain land, the sea is dark (" + cl + ", " + co + ", " + cs + ")");
            mv.Set(new List<MapSpot>(), Places.Of("US"), null, "off", false); var p2 = Shot(mv, 900, 360, null); var c2 = at(p2, mv.Project(mv.View, -105, 36));
            ok(mv.LandDrawn == n1 + 1 && c2.G <= c2.R + 4 && c2.R > at(p2, mv.Project(mv.View, 100, 50)).R + 10, "1.9 map: disconnected, your country is a shade lighter - and not green");
            mv.Selected = "CN"; var p3 = Shot(mv, 900, 360, null); ok(at(p3, mv.Project(mv.View, 100, 35)).R > at(p2, mv.Project(mv.View, 100, 35)).R + 20, "1.9 map: the picked country is tinted");
            Lay(mv, 1200, 480); Shot(mv, 1200, 480, null); ok(mv.LandDrawn > n1 + 2, "1.9 map: a new size draws the land again");
            var tip = mv.Project(mv.View, 187, 66); var p4 = Shot(mv, 1200, 480, null); ok(at(p4, tip) != at(p4, mv.Project(mv.View, 187, 50)), "1.9 map: the tip of Russia past 180 E is there");
        }
        static void Lay(FrameworkElement e, double w, double h) { e.Measure(new Size(w, h)); e.Arrange(new Rect(0, 0, w, h)); }
        static Color[,] Shot(MapView m, int w, int h, string save)
        {
            m.InvalidateVisual(); m.UpdateLayout();
            var r = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32); r.Render(m);
            var dir = Environment.GetEnvironmentVariable("HALLOW_VPN_MAPSHOT");
            if (save != null && dir != null) using (var f = File.Create(Path.Combine(dir, save + ".png"))) { var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); e.Save(f); }
            var b = new byte[w * h * 4]; r.CopyPixels(b, w * 4, 0); var c = new Color[w, h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int i = (y * w + x) * 4; c[x, y] = Color.FromArgb(b[i + 3], b[i + 2], b[i + 1], b[i]); }
            return c;
        }
    }
}
