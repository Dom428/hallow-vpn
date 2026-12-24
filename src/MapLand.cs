// Hallow VPN 1.7 - the world map's land, as a compact dot grid. tools\make-land.ps1 turns Natural Earth's 1:110m land GeoJSON
// (public domain - "Made with Natural Earth") into src\map\land.txt once, at build time; the app only reads that small text file
// (embedded in the exe). Nothing is downloaded or looked up at run time. Pure code (no WPF), so the converter can compile it too.
//
// land.txt: comment lines start with '#'; "step <degrees>"; then one line per row of dots: "<lat> <lon>_<lon> <lon> ..." - the
// centres of the land cells in that row, runs of neighbouring cells written as first_last.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace HallowVPN
{
    public class LandGrid
    {
        public double Step = 2;
        public readonly List<KeyValuePair<double, double>> Dots = new List<KeyValuePair<double, double>>();   // lat, lon
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static string N(double v) { return Math.Round(v, 3).ToString("0.###", Inv); }

        // ---- GeoJSON -> rings (Polygon / MultiPolygon geometries of a FeatureCollection, a Feature or a bare geometry)
        public static List<double[][]> Rings(string geojson)
        {
            var js = new System.Web.Script.Serialization.JavaScriptSerializer { MaxJsonLength = 64 * 1024 * 1024, RecursionLimit = 256 };
            var root = js.DeserializeObject(geojson);
            var rings = new List<double[][]>();
            Collect(root, rings);
            return rings;
        }
        internal static void Collect(object o, List<double[][]> rings)
        {
            var d = o as Dictionary<string, object>; if (d == null) return;
            object t; d.TryGetValue("type", out t); var type = t as string;
            object v;
            if (type == "FeatureCollection" && d.TryGetValue("features", out v) && v is IEnumerable) { foreach (var f in (IEnumerable)v) Collect(f, rings); return; }
            if (type == "Feature" && d.TryGetValue("geometry", out v)) { Collect(v, rings); return; }
            if (type == "GeometryCollection" && d.TryGetValue("geometries", out v) && v is IEnumerable) { foreach (var g in (IEnumerable)v) Collect(g, rings); return; }
            if (!d.TryGetValue("coordinates", out v)) return;
            if (type == "Polygon") AddPolygon(v, rings);
            else if (type == "MultiPolygon" && v is IEnumerable) foreach (var p in (IEnumerable)v) AddPolygon(p, rings);
        }
        static void AddPolygon(object poly, List<double[][]> rings)
        {
            if (!(poly is IEnumerable)) return;
            foreach (var ring in (IEnumerable)poly)
            {
                if (!(ring is IEnumerable)) continue;
                var pts = new List<double[]>();
                foreach (var p in (IEnumerable)ring)
                {
                    var a = (p as IEnumerable) == null ? null : ((IEnumerable)p).Cast<object>().Take(2).Select(x => Convert.ToDouble(x, Inv)).ToArray();
                    if (a != null && a.Length == 2 && !double.IsNaN(a[0]) && !double.IsNaN(a[1])) pts.Add(a);   // lon, lat
                }
                if (pts.Count >= 3) rings.Add(pts.ToArray());
            }
        }
        // even-odd over every ring: holes (lakes) count as water
        public static bool Inside(List<double[][]> rings, double lon, double lat)
        {
            bool inside = false;
            foreach (var r in rings)
                for (int i = 0, j = r.Length - 1; i < r.Length; j = i++)
                {
                    double xi = r[i][0], yi = r[i][1], xj = r[j][0], yj = r[j][1];
                    if ((yi > lat) != (yj > lat) && lon < (xj - xi) * (lat - yi) / (yj - yi) + xi) inside = !inside;
                }
            return inside;
        }
        // the dot grid: cell centres every `step` degrees, from 84 N down to 56 S (Antarctica is left out - no servers there)
        public static LandGrid FromGeoJson(string geojson, double step)
        {
            if (step < 0.5 || step > 10) throw new ArgumentException("step must be 0.5-10 degrees");
            var rings = Rings(geojson);
            if (rings.Count == 0) throw new ArgumentException("no Polygon or MultiPolygon in the file");
            var g = new LandGrid { Step = step };
            for (double lat = 84 - step / 2; lat > -56; lat -= step)
                for (double lon = -180 + step / 2; lon < 180; lon += step)
                    if (Inside(rings, lon, lat)) g.Dots.Add(new KeyValuePair<double, double>(Math.Round(lat, 3), Math.Round(lon, 3)));
            return g;
        }

        // ---- the text form
        public string ToText(string note)
        {
            var sb = new StringBuilder();
            if (note != null) foreach (var l in note.Split('\n')) sb.Append("# ").Append(l.TrimEnd('\r')).Append("\r\n");
            sb.Append("step ").Append(N(Step)).Append("\r\n");
            foreach (var row in Dots.GroupBy(d => d.Key).OrderByDescending(r => r.Key))
            {
                sb.Append(N(row.Key));
                var lons = row.Select(d => d.Value).OrderBy(x => x).ToList();
                for (int i = 0; i < lons.Count; )
                {
                    int j = i; while (j + 1 < lons.Count && Math.Abs(lons[j + 1] - lons[j] - Step) < 1e-6) j++;
                    sb.Append(' ').Append(N(lons[i])); if (j > i) sb.Append('_').Append(N(lons[j]));
                    i = j + 1;
                }
                sb.Append("\r\n");
            }
            return sb.ToString();
        }
        // reads land.txt; null when it's missing or unreadable (the map then draws a plain latitude / longitude grid)
        public static LandGrid Parse(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            try
            {
                var g = new LandGrid(); bool step = false;
                foreach (var raw in text.Split('\n'))
                {
                    var line = raw.Trim(); if (line.Length == 0 || line[0] == '#') continue;
                    var p = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (p[0] == "step") { g.Step = double.Parse(p[1], Inv); step = g.Step >= 0.5 && g.Step <= 10; if (!step) return null; continue; }
                    if (!step) return null;
                    var lat = double.Parse(p[0], Inv); if (lat < -90 || lat > 90) return null;
                    for (int i = 1; i < p.Length; i++)
                    {
                        var r = p[i].Split('_'); double a = double.Parse(r[0], Inv), b = r.Length > 1 ? double.Parse(r[1], Inv) : a;
                        if (a < -180 || b > 180 || b < a || (b - a) / g.Step > 400) return null;
                        for (double lon = a; lon <= b + 1e-6; lon += g.Step) g.Dots.Add(new KeyValuePair<double, double>(lat, Math.Round(lon, 3)));
                    }
                }
                return g.Dots.Count > 0 ? g : null;
            }
            catch { return null; }
        }
    }
}
