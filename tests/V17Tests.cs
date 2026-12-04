// Hallow VPN 1.7 tests: the Connection page's map data (the land converter on made-up GeoJSON, the embedded Natural Earth dots, the
// country places and the map views), Recents, Statistics, "Search all locations", the tray icon's state, settings round trips and
// 1.6 files, and snap-mode controllers (every fake - nothing is dialled, no network, no registry, no tray).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;

namespace HallowVPN.Tests
{
    public static class V17
    {
        const string Square = "{\"type\":\"FeatureCollection\",\"features\":[{\"type\":\"Feature\",\"properties\":{},\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[[0,0],[10,0],[10,10],[0,10],[0,0]],[[4,4],[6,4],[6,6],[4,6],[4,4]]]}}," +
            "{\"type\":\"Feature\",\"geometry\":{\"type\":\"MultiPolygon\",\"coordinates\":[[[[100,-20],[104,-20],[104,-16],[100,-16],[100,-20]]]]}}]}";

        public static void All(Action<bool, string> ok, string dir, string fx)
        {
            // ---- the land converter (tools\make-land.ps1 uses the same code)
            var g = LandGrid.FromGeoJson(Square, 2);
            ok(g.Dots.Count == 24 + 4, "1.7 land: a 10x10 degree square with a 2x2 lake gives 24 dots (the lake is water), a MultiPolygon 4 more: " + g.Dots.Count);
            ok(!g.Dots.Any(d => d.Key == 5 && d.Value == 5) && g.Dots.Any(d => d.Key == 1 && d.Value == 1) && g.Dots.Any(d => d.Key == -17 && d.Value == 101), "1.7 land: dots are cell centres; the hole is left out");
            var text = g.ToText("made-up test land");
            var back = LandGrid.Parse(text);
            ok(back != null && back.Step == 2 && back.Dots.Count == g.Dots.Count && back.Dots.All(d => g.Dots.Contains(d)), "1.7 land: the text form reads back exactly");
            ok(text.StartsWith("# made-up test land") && text.Contains("\r\n9 1_9\r\n") && text.Contains("5 1_3 7_9"), "1.7 land: rows with runs (first_last), the lake splits a row");
            ok(LandGrid.Parse(null) == null && LandGrid.Parse("nonsense") == null && LandGrid.Parse("step 2\n5 1_x") == null && LandGrid.Parse("step 99\n1 1") == null && LandGrid.Parse("1 1") == null && LandGrid.Parse("step 2\n5 9_1") == null, "1.7 land: a broken file reads as missing (the map draws its grid)");
            bool threw = false; try { LandGrid.FromGeoJson("{\"type\":\"FeatureCollection\",\"features\":[]}", 2); } catch (ArgumentException) { threw = true; } ok(threw, "1.7 land: GeoJSON without polygons is refused");
            threw = false; try { LandGrid.FromGeoJson(Square, 0.1); } catch (ArgumentException) { threw = true; } ok(threw, "1.7 land: a silly step is refused");
            ok(LandGrid.Inside(LandGrid.Rings(Square), 2, 2) && !LandGrid.Inside(LandGrid.Rings(Square), 5, 5) && !LandGrid.Inside(LandGrid.Rings(Square), 50, 50), "1.7 land: point in polygon, even-odd");

            // ---- the embedded map
            var land = Places.Land;
            ok(land != null && land.Dots.Count > 2500 && land.Step == 2, "1.7 map: the Natural Earth land dots are built in: " + (land == null ? 0 : land.Dots.Count));
            string raw; using (var s = typeof(Places).Assembly.GetManifestResourceStream("HallowVPN.Land.txt")) using (var r = new StreamReader(s)) raw = r.ReadToEnd();
            ok(raw.Contains("Made with Natural Earth") && raw.Length < 20000, "1.7 map: the file credits Natural Earth and stays small (" + raw.Length + " bytes)");
            Func<double, double, bool> landAt = (lat, lon) => land.Dots.Any(d => Math.Abs(d.Key - lat) < 1.01 && Math.Abs(d.Value - lon) < 1.01);
            ok(landAt(50, 10) && landAt(40, -100) && landAt(-25, 135) && landAt(0, 20) && !landAt(30, -40) && !landAt(0, -140), "1.7 map: land in Germany, the US, Australia and Africa; the Atlantic and the Pacific are water");
            ok(MapView.HasLand, "1.7 map: the map draws land, not the fallback grid");

            // ---- places (dots only - approximate, never a precise place)
            var nl = Places.Of("NL");
            ok(nl != null && Math.Abs(nl.Value.X - 4.9) < 0.5 && Math.Abs(nl.Value.Y - 52.4) < 0.5 && Places.Of("uk") == Places.Of("GB") && Places.Of("zz") == null && Places.Of(null) == null, "1.7 places: NL is Amsterdam-ish, uk = gb, unknown codes have none");
            var flags = typeof(Places).Assembly.GetManifestResourceNames().Where(n => n.StartsWith("HallowVPN.Flags.")).Select(n => n.Substring(16, 2)).ToList();
            ok(flags.Count >= 149 && flags.All(c => Places.Of(c) != null) && Places.Count >= flags.Count, "1.7 places: every country with a flag has a place on the map (" + flags.Count + ")");
            ok(Places.Of("US").Value.Y > 24 && Places.Of("US").Value.Y < 50 && Places.Of("AU").Value.Y < 0 && Places.Of("JP").Value.X > 120, "1.7 places: the rough shape is right (US north, AU south, JP east)");
            var keepHome = Places.HomeCountry;
            try { Places.HomeCountry = () => "xx"; ok(Places.Of(Places.HomeCountry()) == null, "1.7: an unknown home region draws no ring and no arc"); }
            finally { Places.HomeCountry = keepHome; }

            // ---- map views
            var w = MapViewBox.World;
            ok(w.Zoom == 1 && w.Off == 0.5, "1.7 map: not connected = the whole world, centred");
            var v = MapViewBox.Around(Places.Of("GB"), Places.Of("NL").Value);
            ok(v.Zoom > 1 && v.Zoom <= 2 && v.Lon > -1 && v.Lon < 5 && v.Off > 0.5, "1.7 map: connected eases toward the two ends (never closer than 2x), right of the status text");
            var far = MapViewBox.Around(Places.Of("GB"), Places.Of("AU").Value);
            ok(far.Zoom == 1, "1.7 map: a far server keeps the whole world in view");
            var half = MapViewBox.Lerp(w, v, 0.5);
            ok(Math.Abs(half.Zoom - (1 + v.Zoom) / 2) < 1e-9 && Math.Abs(half.Off - (0.5 + v.Off) / 2) < 1e-9, "1.7 map: easing goes half way at half time");

            // ---- Recents
            var l = new List<Recent>();
            for (int i = 0; i < 8; i++) Recents17.Add(l, new Recent { Target = "country:" + new[] { "NL", "DE", "US", "SE", "JP", "FR", "ES", "IT" }[i], Name = "x" });
            ok(l.Count == 6 && l[0].Target == "country:IT" && l[5].Target == "country:US", "1.7 recents: newest first, at most 6");
            Recents17.Add(l, new Recent { Target = "country:se", Name = "Sweden" });
            ok(l.Count == 6 && l[0].Target == "country:SE" && l.Count(r => r.Target == "country:SE") == 1, "1.7 recents: a place already there moves to the front (once)");
            ok(Recents17.Remove(l, "country:SE") && l.Count == 5 && !Recents17.Remove(l, "country:SE"), "1.7 recents: remove one");
            var fixd = Recents17.Fix(new List<Recent> { null, new Recent { Target = "fastest" }, new Recent { Target = "server:nl1.nordvpn.com", Name = "a" }, new Recent { Target = "SERVER:NL1.nordvpn.com", Name = "b" }, new Recent { Target = "country:xyz" }, new Recent { Target = "country:de" } });
            ok(fixd.Count == 2 && fixd[0].Target == "server:nl1.nordvpn.com" && fixd[1].Target == "country:DE", "1.7 recents: a hand-edited list is tidied (only countries and servers, each once)");
            ok(Recents17.Fix(null).Count == 0, "1.7 recents: none in a 1.6 file");
            var srv = new Server { Host = "nl4851.nordvpn.com", Name = "Netherlands #4851", Country = "Netherlands", Code = "NL", City = "Amsterdam" };
            var rc = Recents17.From(Target.Parse("country:NL"), srv, DateTime.Now); var rs = Recents17.From(Target.Parse("server:nl4851"), srv, DateTime.Now); var rf = Recents17.From(new Target { Kind = "fastest" }, srv, DateTime.Now);
            ok(rc.Target == "country:NL" && rc.Name == "Netherlands" && rc.Sub == "Fastest", "1.7 recents: a country connect is \"Netherlands - Fastest\"");
            ok(rs.Target == "server:nl4851.nordvpn.com" && rs.Name == "Netherlands #4851" && rs.Sub == "Amsterdam · nl4851", "1.7 recents: a server connect is the server, with its city");
            ok(rf.Target == "country:NL" && Recents17.From(new Target { Kind = "gaming" }, new Server { Host = "x1.nordvpn.com" }, DateTime.Now) == null, "1.7 recents: fastest / gaming land in a country (none without a country)");

            // ---- Statistics
            var now = new DateTime(2026, 12, 3, 20, 0, 0);
            var u = new List<UsageDay>();
            Usage17.Day(u, now).Seconds += 600; Usage17.Day(u, now).Seconds += 60;
            Usage17.Day(u, now.AddDays(-3)).Up = 1000; Usage17.Day(u, now.AddDays(-6)).Pauses = 2; Usage17.Day(u, now.AddDays(-7)).Seconds = 99999; Usage17.Day(u, now.AddDays(-20)).Seconds = 5;
            var wk = Usage17.Week(u, now);
            ok(u.Count == 5 && Usage17.Today(u, now).Seconds == 660 && wk.Seconds == 660 && wk.Up == 1000 && wk.Pauses == 2, "1.7 stats: today, and this week = today and the six days before (day 7 and older not counted)");
            Usage17.Prune(u, now);
            ok(u.Count == 4 && !u.Any(d => d.Day == "2026-11-13"), "1.7 stats: only the last 14 days are kept");
            ok(Usage17.Today(new List<UsageDay>(), now).Seconds == 0, "1.7 stats: nothing yet reads as zero (not invented)");
            ok(Usage17.Span(0) == "0m" && Usage17.Span(47 * 60 + 12) == "47m" && Usage17.Span(3 * 3600 + 5 * 60) == "3h 05m" && Usage17.Span(-5) == "0m", "1.7 stats: 0m / 47m / 3h 05m");
            ok(Usage17.AvgPing(new UsageDay()) == -1 && Usage17.AvgPing(new UsageDay { PingSum = 70, PingCount = 3 }) == 23, "1.7 stats: average ping only from real samples");
            ok(Usage17.Delta(100, 250) == 150 && Usage17.Delta(500, 40) == 40 && Usage17.Delta(-1, 40) == 0 && Usage17.Delta(10, -1) == 0, "1.7 stats: data counted as differences; a new connection counts from zero");
            var fu = Usage17.Fix(new List<UsageDay> { null, new UsageDay { Day = "nonsense" }, new UsageDay { Day = "2026-12-01", Seconds = -4, Up = 7 }, new UsageDay { Day = "2026-12-01", Seconds = 9 } });
            ok(fu.Count == 1 && fu[0].Seconds == 0 && fu[0].Up == 7, "1.7 stats: a hand-edited file is tidied (bad days, repeats, negatives)");

            // ---- Search all locations
            var countries = new List<Country> { new Country { Id = 81, Name = "Germany", Code = "DE" }, new Country { Id = 153, Name = "Netherlands", Code = "NL" }, new Country { Id = 228, Name = "United States", Code = "US" } };
            var servers = new List<Server> {
                new Server { Host = "de10.nordvpn.com", Name = "Germany #10", Code = "DE", Country = "Germany", City = "Frankfurt", Load = 40 },
                new Server { Host = "de11.nordvpn.com", Name = "Germany #11", Code = "DE", Country = "Germany", City = "Frankfurt", Load = 12 },
                new Server { Host = "nl20.nordvpn.com", Name = "Netherlands #20", Code = "NL", Country = "Netherlands", City = "Amsterdam", Load = 30 } };
            var h = Search17.Find("ger", countries, servers);
            ok(h.Count == 3 && h[0].Kind == "country" && h[0].Target == "country:DE" && h[1].Target == "server:de11.nordvpn.com", "1.7 search: a country first, then its servers (least busy first)");
            var hc = Search17.Find("frank", countries, servers);
            ok(hc.Count == 1 && hc[0].Kind == "city" && hc[0].Target == "server:de11.nordvpn.com" && hc[0].Sub.Contains("Germany"), "1.7 search: a city connects to its least busy server Hallow VPN knows");
            ok(Search17.Find("us", countries, servers)[0].Target == "country:US" && Search17.Find("nl20", countries, servers).Single().Target == "server:nl20.nordvpn.com", "1.7 search: a country code, a server's short name");
            ok(Search17.Find("  ", countries, servers).Count == 0 && Search17.Find("zzz", countries, servers).Count == 0 && Search17.Find("e", countries, servers, 2).Count == 2 && Search17.Find("a", null, null).Count == 0, "1.7 search: empty, nothing, the limit, no lists");
            ok(Search17.Find("ger", countries, servers).All(x => Target.Parse(x.Target) != null), "1.7 search: every hit is a target Connect understands");

            // ---- the tray icon
            ok(Tray17.Key(Phase.On, false) == "on" && Tray17.Key(Phase.Connecting, false) == "busy" && Tray17.Key(Phase.Disconnecting, false) == "busy" && Tray17.Key(Phase.Off, true) == "paused" && Tray17.Key(Phase.Off, false) == "off", "1.7 tray: protected / connecting / paused / not protected");
            ok(Tray17.Text(Phase.On, false, "nl4851") == "Hallow VPN - Protected (nl4851)" && Tray17.Text(Phase.Off, false, null) == "Hallow VPN - Not protected" && Tray17.Text(Phase.On, false, new string('x', 80)).Length <= 63, "1.7 tray: the tooltip says it, within Windows' 63 characters");
            using (var baseIcon = new System.Drawing.Bitmap(32, 32))
            {
                using (var gr = System.Drawing.Graphics.FromImage(baseIcon)) gr.Clear(System.Drawing.Color.FromArgb(255, 40, 40, 200));
                using (var on = Tray17.Badge(baseIcon, "on")) using (var off = Tray17.Badge(baseIcon, "off"))
                {
                    var pOn = on.GetPixel(24, 24); var pOff = off.GetPixel(24, 24); var corner = on.GetPixel(4, 4);
                    ok(pOn.G > 150 && pOn.R < 100 && pOff.R > 180 && pOff.G < 120 && corner.B == 200 && on.Width == 32, "1.7 tray: a green dot when protected, a red one when not; the icon stays");
                }
            }

            // ---- settings: round trip, 1.6 files, --snap never reads them
            var file = Path.Combine(dir, "settings.json"); Directory.CreateDirectory(dir);
            byte[] before = File.Exists(file) ? File.ReadAllBytes(file) : null;
            try
            {
                File.WriteAllText(file, "{\"LastTarget\":\"country:SE\",\"DnsFilter\":\"quad9\"}");
                var s6 = VpnSettings.Load(); ok(s6.Recents != null && s6.Recents.Count == 0 && s6.Usage != null && s6.Usage.Count == 0 && s6.LastTarget == "country:SE", "1.7: a 1.6 settings file loads with empty Recents and Statistics");
                s6.Recents.Add(new Recent { Target = "country:NL", Name = "Netherlands", Code = "NL" }); Usage17.Day(s6.Usage, DateTime.Now).Seconds = 42; s6.Save();
                var s7 = VpnSettings.Load(); ok(s7.Recents.Count == 1 && s7.Recents[0].Target == "country:NL" && Usage17.Today(s7.Usage, DateTime.Now).Seconds == 42, "1.7: Recents and Statistics survive a save and load");
                VpnSettings.Frozen = true;
                try { var sf = VpnSettings.Load(); ok(sf.Recents.Count == 0 && sf.Usage.Count == 0 && sf.LastTarget == "fastest", "1.7: --snap never reads this PC's settings (made-up data only)"); }
                finally { VpnSettings.Frozen = false; }

                // ---- snap-mode controllers (every fake)
                File.WriteAllText(file, "{}");
                var c = new Controller(true, true); c.SnapSetup(true);
                ok(c.S.Recents.Count == 6 && c.UsageWeek.Pauses == 3 && c.UsageToday.Seconds > 0, "1.7: --snap has made-up Recents and Statistics");
                c.Disconnect(true);
                c.S.Recents.Clear();
                ok(c.Connect(Target.Parse("country:DE"), true) == null && c.Phase == Phase.On && c.S.Recents.Count == 1 && c.S.Recents[0].Target == "country:DE", "1.7: a connect you ask for goes to Recents");
                c.Disconnect(true); c.Connect(Target.Parse("country:SE"), false);
                ok(c.Phase == Phase.On && c.S.Recents.Count == 1, "1.7: Hallow VPN's own connects (auto-reconnect, games) don't");
                c.Disconnect(true); c.Connect(Target.Parse("country:SE"), false, false);
                ok(c.S.Recents.Count == 2 && c.S.Recents[0].Target == "country:SE", "1.7: a one-off connect you ask for (--keep-target) does");
                ok(VpnSettings.Load().Recents.Count == 2, "1.7: Recents are saved to settings.json (the test folder)");
                c.RemoveRecent("country:SE");
                ok(c.S.Recents.Count == 1 && VpnSettings.Load().Recents.Count == 1, "1.7: removing one saves too");
                var pauses = c.UsageToday.Pauses;
                c.SnapPaused();
                ok(c.PausedForGame && c.UsageToday.Pauses == pauses + 1, "1.7: a game pause is counted");
                ok(!Family.Json(c.StatusData(true)).Contains("Recents") && !Family.Json(c.StatusData(true)).Contains("usage"), "1.7: status.json is unchanged (Recents and Statistics stay in settings)");
            }
            finally
            {
                try { if (before != null) File.WriteAllBytes(file, before); else if (File.Exists(file)) File.Delete(file); } catch { }
            }

            // ---- the version
            var fv = System.Diagnostics.FileVersionInfo.GetVersionInfo(typeof(Program).Assembly.Location);
            ok(MainWindow.PoweredBy.Any(x => x.Contains("made with Natural Earth") && x.Contains("public domain")), "1.7: Settings > About credits Natural Earth for the map");
            ok(Program.Version == "1.7" && typeof(Program).Assembly.GetName().Version == new Version(1, 7, 0, 0) && fv.FileVersion == "1.7.0.0", "1.7: version 1.7, file version 1.7.0.0");
        }
    }
}
