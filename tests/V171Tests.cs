// Hallow VPN 1.7.1 tests: the Connection page's layout rules at every window size (the map keeps its shape and fills the width,
// the status and the Locations list beside it on wide windows and under it on narrow ones, nothing off screen at the smallest
// window), the map's hit-testing (a click / tap picks the nearest dot, a double-click connects), and the page itself in a snap-mode
// controller (every fake - the "connect" is the fake VPN layer; nothing is dialled, no network is changed).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;

namespace HallowVPN.Tests
{
    public static class V171
    {
        const double Bar = 10;            // the page's scroll bar
        const double Chrome = 34;         // 1.10: the status line (the top bar became the icon bar at the side)

        public static void All(Action<bool, string> ok, string dir, string fx)
        {
            // the app's theme (dark, the default orange) - the map and the page draw with it
            var app = Application.Current ?? new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            var x = Program.ThemeXaml(false, "#F07820").Replace("assembly=HallowVPN", "assembly=" + typeof(V171).Assembly.GetName().Name);
            app.Resources.MergedDictionaries.Clear(); app.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Parse(x));
            Layout(ok);
            Hits(ok);
            Page(ok);

            var fv = System.Diagnostics.FileVersionInfo.GetVersionInfo(typeof(Program).Assembly.Location);
            ok(fv.FileVersion == Program.Version + (Program.Version.Count(ch => ch == '.') == 1 ? ".0.0" : ".0"), "1.7.1: the file version matches the app version (1.8 checks the number itself)");
        }

        static double Col(double window) { return Layout171.Content(window - Rail.W - Bar); }

        static void Layout(Action<bool, string> ok)
        {
            ok(Math.Abs(Layout171.Aspect - 2.5) < 1e-9 && MapViewBox.Span == 144, "1.7.1 layout: the map is 2.5 : 1 (the whole world, 360 x 144 degrees)");
            ok(Layout171.Content(960) == 896 && Layout171.Content(5000) == Layout171.MaxContent && Layout171.Content(10) == 0, "1.7.1 layout: the page column is the window less its margins, at most " + Layout171.MaxContent);
            ok(!Layout171.IsWide(Layout171.WideMin - 0.1) && Layout171.IsWide(Layout171.WideMin), "1.7.1 layout: wide from " + Layout171.WideMin + " px of content");

            // the smallest window (1024 x 600): stacked, and the status with its big button is on screen without scrolling
            double minView = 600 - Chrome, w0 = Col(1024);
            var n = Layout171.For(w0, minView, 150);
            ok(!n.Wide && n.Map.Width == w0 && n.Status.Width == w0 && n.List.Width == w0, "1.7.1 layout: the smallest window stacks the map, the status and the list, each the full width");
            ok(n.Status.Top >= n.Map.Bottom + Layout171.Gap - 1e-9 && n.List.Top >= n.Status.Bottom + Layout171.Gap - 1e-9, "1.7.1 layout: stacked - nothing overlaps");
            ok(20 + 54 + n.Status.Bottom <= minView, "1.7.1 layout: at 1024 x 600 the status and its button end at " + (20 + 54 + n.Status.Bottom) + " of " + minView + " px - no scrolling to connect");
            var wr = Layout171.World(n.Map);
            ok(Math.Abs(wr.Width / wr.Height - 2.5) < 1e-6 && Math.Abs(wr.X + wr.Width / 2 - n.Map.Width / 2) < 1e-6 && wr.Height <= n.Map.Height + 1e-9, "1.7.1 layout: a short map card keeps the world's shape, centred");

            // 1280 x 800: side by side
            var m = Layout171.For(Col(1280), 800 - Chrome, 250);
            ok(m.Wide && m.Status.X > m.Map.Right && m.List.X == m.Status.X && m.Status.Width == Layout171.Side && m.Map.Right + Layout171.Gap + Layout171.Side <= Col(1280) + 1e-9, "1.7.1 layout: 1280 x 800 - the status and the list sit beside the map, inside the window");
            ok(Math.Abs(m.Map.Height - (m.Status.Height + Layout171.Gap + m.List.Height)) < 1e-9 && m.List.Height >= Layout171.MinListWide && m.Height == m.Map.Height, "1.7.1 layout: the side column is exactly as tall as the map card, the list gets the rest (at least " + Layout171.MinListWide + ")");
            ok(m.Map.Height + Layout171.ReserveWide <= 800 - Chrome, "1.7.1 layout: 1280 x 800 - the whole map card is on screen");

            // 1920 x 1080 maximized: the map grows with the window and keeps its shape (no empty right side)
            double wMax = Col(1920);
            var x = Layout171.For(wMax, 1032 - Chrome, 220);
            ok(x.Wide && x.Status.Width == Layout171.SideBig && Math.Abs(x.Status.Right - wMax) < 1e-9, "1.7.1 layout: maximized, the side column reaches the right edge (no empty space)");
            ok(Math.Abs(x.Map.Width / x.Map.Height - 2.5) < 1e-6 && Math.Abs(Layout171.World(x.Map).Width - x.Map.Width) < 1e-6, "1.7.1 layout: maximized, the map fills its width at exactly 2.5 : 1 (" + Math.Round(x.Map.Width) + " x " + Math.Round(x.Map.Height) + ")");
            ok(x.Map.Width > m.Map.Width * 1.5 && x.Map.Height > m.Map.Height, "1.7.1 layout: a bigger window gets a bigger map");

            // a very wide, short window: the map card fits the visible height, the world stays fitted and centred
            var s = Layout171.For(Col(2560), 640 - Chrome, 220);
            var sw = Layout171.World(s.Map);
            ok(s.Map.Height + Layout171.ReserveWide <= 640 - Chrome + 1e-9 && Math.Abs(sw.Width / sw.Height - 2.5) < 1e-6 && Math.Abs(sw.X + sw.Width / 2 - s.Map.Width / 2) < 1e-6 && sw.Width < s.Map.Width, "1.7.1 layout: wide and short - the map card fits the screen, the world is centred in it");
            ok(Col(3840) == Layout171.MaxContent, "1.7.1 layout: an ultra-wide screen keeps a centred column");
            // a tiny visible height never squeezes the side column
            var t = Layout171.For(Col(1280), 300, 250);
            ok(t.List.Height >= Layout171.MinListWide - 1e-9 && t.Map.Height >= 250 + Layout171.Gap + Layout171.MinListWide - 1e-9, "1.7.1 layout: a short window scrolls instead of squeezing the list");
            ok(Layout171.For(Col(1280), 0, 250).Map.Height >= (Col(1280) - Layout171.Side - Layout171.Gap) / 2.5 - 1e-9, "1.7.1 layout: an unknown height uses the map's natural height");

            // every size from tiny to huge: inside the column, nothing overlapping, the map never smaller than its floor
            bool all = true; string bad = null;
            foreach (var win in Enumerable.Range(0, 60).Select(i => 600.0 + i * 47))
                foreach (var vh in new[] { 0.0, 300, 514, 700, 1000, 1400 })
                    foreach (var sh in new[] { 120.0, 250, 400 })
                    {
                        double cw = Col(win); var l = Layout171.For(cw, vh, sh);
                        bool good = l.Map.Left >= 0 && l.Map.Right <= cw + 1e-9 && l.Status.Right <= cw + 1e-9 && l.List.Right <= cw + 1e-9 && l.Map.Height >= Layout171.MinMap - 1e-9 && l.List.Height > 0
                            && !Overlap(l.Map, l.Status) && !Overlap(l.Map, l.List) && !Overlap(l.Status, l.List) && l.Height >= Math.Max(l.Map.Bottom, Math.Max(l.Status.Bottom, l.List.Bottom)) - 1e-9
                            && l.Wide == Layout171.IsWide(cw);
                        if (!good && all) { all = false; bad = win + " x " + vh + " (status " + sh + ")"; }
                    }
            ok(all, "1.7.1 layout: 1080 window sizes - inside the window, nothing overlaps, the map never shorter than " + Layout171.MinMap + (bad != null ? " - first bad: " + bad : ""));
        }
        static bool Overlap(Rect a, Rect b) { var i = Rect.Intersect(a, b); return !i.IsEmpty && i.Width > 0.01 && i.Height > 0.01; }

        static void Hits(Action<bool, string> ok)
        {
            var world = MapViewBox.World;
            ok(Math.Abs(MapView.ScaleFor(world, 900, 360) - 2.5) < 1e-9 && MapView.ProjectFor(world, 900, 360, world.Lon, world.Lat) == new Point(450, 180), "1.7.1 map: 900 x 360 is 2.5 px a degree, the view's centre in the middle");
            // fitted, not cropped: a short wide card shows the whole world centred, with room at the sides
            var left = MapView.ProjectFor(world, 1000, 200, world.Lon - 180, world.Lat); var right = MapView.ProjectFor(world, 1000, 200, world.Lon + 180, world.Lat);
            var wr = Layout171.World(new Rect(0, 0, 1000, 200));
            ok(Math.Abs(left.X - wr.Left) < 1e-6 && Math.Abs(right.X - wr.Right) < 1e-6 && left.X > 0 && right.X < 1000, "1.7.1 map: the whole world fits the card (the map's drawing and the layout rules agree)");
            var top = MapView.ProjectFor(world, 500, 900, world.Lon, world.Lat + MapViewBox.Span / 2);
            ok(top.Y > 0 && Math.Abs(top.Y - (900 - 200) / 2.0) < 1e-6, "1.7.1 map: a tall card centres the world vertically");
            // zoomed in on a maximized window: no giant dots
            var z = new MapViewBox { Lon = 5, Lat = 52, Zoom = 2, Off = 0.5 };
            ok(Math.Abs(MapView.ScaleFor(z, 1440, 576) - MapView.MaxPxPerDegree) < 1e-9 && Math.Abs(MapView.ScaleFor(z, 720, 288) - 4) < 1e-9 && Math.Abs(MapView.ScaleFor(z, 3000, 1200) - MapView.ScaleFor(MapViewBox.World, 3000, 1200)) < 1e-9, "1.7.1 map: zoomed in, small maps get 2x, big ones stop at " + MapView.MaxPxPerDegree + " px a degree (never less than the whole world)");
            var ar = MapViewBox.Around(Places.Of("GB"), Places.Of("NL").Value);
            ok(ar.Off == 0.5, "1.7.1 map: connected, the view is centred (the status has its own panel now)");

            var spots = new List<MapSpot> { Spot("NL", "Netherlands"), Spot("DE", "Germany"), Spot("US", "United States"), Spot("AU", "Australia") };
            Func<string, Point> at = code => { var p = Places.Of(code).Value; return MapView.ProjectFor(world, 900, 360, p.X, p.Y); };
            ok(MapView.HitCode(spots, world, 900, 360, at("US")) == "US" && MapView.HitCode(spots, world, 900, 360, at("AU") + new Vector(8, -6)) == "AU", "1.7.1 map: a click on a dot, or near it (a fingertip), finds that country");
            ok(MapView.HitCode(spots, world, 900, 360, at("US") + new Vector(MapView.HitRadius + 1, 0)) == null && MapView.HitCode(spots, world, 900, 360, new Point(450, 340)) == null, "1.7.1 map: a click on the sea finds nothing");
            var nl = at("NL"); var de = at("DE");
            var nearNl = new Point(nl.X + (de.X - nl.X) * 0.3, nl.Y + (de.Y - nl.Y) * 0.3); var nearDe = new Point(nl.X + (de.X - nl.X) * 0.7, nl.Y + (de.Y - nl.Y) * 0.7);
            ok(MapView.HitCode(spots, world, 900, 360, nearNl) == "NL" && MapView.HitCode(spots, world, 900, 360, nearDe) == "DE", "1.7.1 map: close dots (Netherlands, Germany) - the nearest one wins");
            ok(MapView.HitCode(null, world, 900, 360, nl) == null && MapView.HitCode(new List<MapSpot>(), world, 900, 360, nl) == null && MapView.HitCode(spots, world, 1, 1, new Point(0, 0)) == null, "1.7.1 map: no dots or no room - nothing");
            var zz = new MapViewBox { Lon = 5, Lat = 52, Zoom = 2, Off = 0.5 }; var pz = MapView.ProjectFor(zz, 900, 360, Places.Of("DE").Value.X, Places.Of("DE").Value.Y);
            ok(MapView.HitCode(spots, zz, 900, 360, pz) == "DE" && MapView.HitCode(spots, zz, 900, 360, de) != "DE", "1.7.1 map: zoomed in, the dots move and the hit test follows");
            ok(MapView.Nearest(new[] { new Point(0, 0), new Point(10, 0) }, new Point(6, 0), 13) == 1 && MapView.Nearest(new Point[0], new Point(0, 0), 13) == -1, "1.7.1 map: nearest within the radius");

            // the map control itself: once picks, twice connects, the sea does neither
            var mv = new MapView { Still = true };
            mv.Measure(new Size(900, 360)); mv.Arrange(new Rect(0, 0, 900, 360));
            mv.Set(spots, null, null, "off", false);
            string picked = null, opened = null; mv.OnPick = c => picked = c; mv.OnOpen = c => opened = c;
            ok(mv.Click(at("DE"), 1) && picked == "DE" && mv.Selected == "DE" && opened == null, "1.7.1 map: a click on a dot picks it (and rings it)");
            ok(mv.Click(at("US"), 2) && opened == "US" && picked == "DE", "1.7.1 map: a double-click connects - it doesn't just pick");
            picked = opened = null;
            ok(!mv.Click(new Point(450, 340), 1) && !mv.Click(new Point(450, 340), 2) && picked == null && opened == null && mv.Selected == "DE", "1.7.1 map: clicks on the sea do nothing");
            mv.Set(spots, null, Places.Of("SE"), "on", false); mv.ServerCode = "SE";
            var se = mv.Project(mv.View, Places.Of("SE").Value.X, Places.Of("SE").Value.Y);
            ok(mv.CodeAt(se) == "SE" && MapView.HitCode(spots, mv.View, 900, 360, se) == null, "1.7.1 map: the connected server's dot counts too (its country)");
        }
        static MapSpot Spot(string code, string name) { var p = Places.Of(code).Value; return new MapSpot { Code = code, Name = name, Lon = p.X, Lat = p.Y }; }

        // the real page in a snap-mode controller: every fake, the connect is the fake VPN layer
        static void Page(Action<bool, string> ok)
        {
            var keepHome = Places.HomeCountry; Places.HomeCountry = () => "GB";
            MainWindow w;
            try
            {
                var c = new Controller(true, true); c.SnapSetup(true); c.Disconnect(true);
                w = new MainWindow(c); w.Show("connect");
                ok(w.HeroMap != null && w.HeroPanel != null && w.LocationRows != null && w.LocationRows.Count == c.Book.Countries.Count && c.Book.Countries.Count > 0, "1.7.1 page: the Connection page has the map, the status and a Locations row for every country (" + c.Book.Countries.Count + ")");
                ok(w.HeroMap.Spots.Count > 0 && w.HeroMap.Spots.All(s => w.LocationRows.ContainsKey(s.Code)), "1.7.1 page: every dot on the map is in the list (keyboard users can reach them all)");
                Func<double, double, HeroLayout> size = (ww, hh) =>
                {
                    var root = (UIElement)w.Content; root.Measure(new Size(ww, hh)); root.Arrange(new Rect(0, 0, ww, hh)); root.UpdateLayout();
                    return w.HeroPanel.Last;
                };
                var small = size(w.MinWidth, w.MinHeight);
                var heroTop = w.HeroPanel.TranslatePoint(new Point(0, 0), (UIElement)w.Content).Y;
                ok(!small.Wide && heroTop + small.Status.Bottom <= w.MinHeight - 30, "1.7.1 page: the smallest window - stacked, the status card ends at " + Math.Round(heroTop + small.Status.Bottom) + " of " + w.MinHeight + " px (above the status line)");
                ok(Math.Abs(w.HeroPanel.ActualWidth - small.Map.Width) < 1 && w.HeroPanel.ActualWidth > w.MinWidth - Rail.W - 2 * Layout171.Margin - 20, "1.7.1 page: the smallest window - the map is the page's full width");
                var big = size(1920, 1032);
                ok(big.Wide && Math.Abs(w.HeroPanel.ActualWidth - (1920 - Rail.W - 2 * Layout171.Margin)) < 48 && big.Status.Right > 1700, "1.7.1 page: maximized - side by side across the whole width (" + Math.Round(w.HeroPanel.ActualWidth) + " px)");
                var mid = size(1280, 800);
                ok(mid.Wide && mid.Map.Height < big.Map.Height, "1.7.1 page: 1280 x 800 is side by side too, with a smaller map");

                // the list and the map follow each other; a double-click in either connects the same way
                w.HeroMap.OnPick("SE");
                ok(w.Picked == "SE" && (string)w.LocationRows["SE"].Tag == "on" && w.LocationRows.Where(r => r.Key != "SE").All(r => r.Value.Tag == null) && ((string)w.LocationsGo.Content).Contains("Sweden") && w.LocationsGo.IsEnabled, "1.7.1 page: a dot picked on the map is picked in the list (and the button under it says where)");
                w.LocationRows["JP"].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                ok(w.Picked == "JP" && w.HeroMap.Selected == "JP" && c.Phase == Phase.Off, "1.7.1 page: a click in the list picks it on the map - it doesn't connect");
                w.LocationRows["DE"].RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = Control.MouseDoubleClickEvent });
                ok(c.Phase == Phase.On && c.Current != null && c.Current.Code == "DE" && c.CurrentTarget.ToString() == "country:DE", "1.7.1 page: a double-click in the list connects to that country (the fake VPN)");
                c.Disconnect(true); w.Show("connect");
                w.HeroMap.OnOpen("NL");
                ok(c.Phase == Phase.On && c.Current.Code == "NL" && c.CurrentTarget.ToString() == "country:NL" && w.Picked == "NL", "1.7.1 page: a double-click on the map does exactly the same");
                c.Disconnect(true); c.SnapConnecting(); w.Show("connect");
                w.HeroMap.OnOpen("DE");
                ok(c.Phase == Phase.Connecting && c.CurrentTarget.ToString() == "country:SE", "1.7.1 page: while connecting, a double-click waits its turn (the same checks as Search)");
            }
            finally
            {
                Places.HomeCountry = keepHome;
            }
        }
    }
}
