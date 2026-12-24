// Hallow VPN 1.9 - the world map as real country shapes instead of dots. tools\make-world.ps1 turns Natural Earth's 1:50m countries
// GeoJSON (public domain - "Made with Natural Earth") into src\map\world.txt once, at build time: every country's outline, simplified
// to what a map this size can show. The app only reads that embedded text; nothing is downloaded or looked up at run time.
// Pure code (no WPF), so the converter can compile it too (with MapLand.cs).
//
// world.txt: '#' comment lines; "scale <n>" (units a degree); then one line per country: "<code> <ring> <ring> ..." - code is the
// two-letter country code or "--"; a ring is its points as lon / lat steps, zigzag, 5 bits a character (from '?', as in encoded polylines).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace HallowVPN
{
    public class WorldShape { public string Code; public List<double[][]> Rings = new List<double[][]>(); }   // points: lon, lat

    public class WorldShapes
    {
        public const int Units = 50;   // a unit is 0.02 degrees - an eighth of a pixel at the closest view
        public List<WorldShape> Countries = new List<WorldShape>();
        public int PointCount { get { return Countries.Sum(c => c.Rings.Sum(r => r.Length)); } }

        // ---- GeoJSON (with ISO_A2_EH / ISO_A2 codes) -> simplified shapes; Antarctica left out
        public static WorldShapes FromGeoJson(string geojson, double tolerance, double minSize)
        {
            var js = new System.Web.Script.Serialization.JavaScriptSerializer { MaxJsonLength = 64 * 1024 * 1024, RecursionLimit = 256 };
            var root = js.DeserializeObject(geojson) as Dictionary<string, object>;
            object fs; if (root == null || !root.TryGetValue("features", out fs) || !(fs is IEnumerable)) throw new ArgumentException("not a FeatureCollection");
            var w = new WorldShapes();
            foreach (var f in ((IEnumerable)fs).OfType<Dictionary<string, object>>())
            {
                object p; f.TryGetValue("properties", out p); var code = CodeOf(p as Dictionary<string, object>);
                if (code == "aq") continue;
                var rings = new List<double[][]>(); LandGrid.Collect(f, rings);
                var s = new WorldShape { Code = code };
                foreach (var r in rings)
                {
                    double size = Math.Max(r.Max(a => a[0]) - r.Min(a => a[0]), r.Max(a => a[1]) - r.Min(a => a[1]));
                    if (size < minSize) continue;
                    var q = Simplify(r, tolerance); if (q.Length >= 3) s.Rings.Add(q);
                }
                if (s.Rings.Count > 0) w.Countries.Add(s);
            }
            if (w.Countries.Count == 0) throw new ArgumentException("no countries in the file");
            return w;
        }
        static string CodeOf(Dictionary<string, object> p)
        {
            if (p != null) foreach (var k in new[] { "ISO_A2_EH", "ISO_A2" }) { object v; var s = p.TryGetValue(k, out v) ? v as string : null; if (s != null && s.Length == 2 && s.All(char.IsLetter)) return s.ToLowerInvariant(); }
            return "--";
        }

        // Douglas-Peucker on a closed ring (split at its farthest point); no recursion, so a long coast can't run out of stack
        public static double[][] Simplify(double[][] ring, double tol)
        {
            int n = ring.Length; if (n > 1 && ring[0][0] == ring[n - 1][0] && ring[0][1] == ring[n - 1][1]) n--;
            if (n < 4 || tol <= 0) return ring.Take(n).ToArray();
            int far = 0; double fd = -1;
            for (int i = 1; i < n; i++) { double dx = ring[i][0] - ring[0][0], dy = ring[i][1] - ring[0][1], d = dx * dx + dy * dy; if (d > fd) { fd = d; far = i; } }
            var keep = new bool[n + 1]; keep[0] = keep[far] = keep[n] = true;
            var todo = new Stack<int[]>(); todo.Push(new[] { 0, far }); todo.Push(new[] { far, n });
            while (todo.Count > 0)
            {
                var s = todo.Pop(); int a = s[0], b = s[1], best = -1; double bd = tol * tol; var pa = ring[a]; var pb = ring[b % n];
                for (int i = a + 1; i < b; i++) { double d = SegDist2(ring[i], pa, pb); if (d > bd) { bd = d; best = i; } }
                if (best < 0) continue;
                keep[best] = true; todo.Push(new[] { a, best }); todo.Push(new[] { best, b });
            }
            var r = new List<double[]>(); for (int i = 0; i < n; i++) if (keep[i]) r.Add(ring[i]);
            return r.ToArray();
        }
        static double SegDist2(double[] p, double[] a, double[] b)
        {
            double dx = b[0] - a[0], dy = b[1] - a[1], l = dx * dx + dy * dy, t = l == 0 ? 0 : Math.Max(0, Math.Min(1, ((p[0] - a[0]) * dx + (p[1] - a[1]) * dy) / l));
            double ex = p[0] - a[0] - t * dx, ey = p[1] - a[1] - t * dy; return ex * ex + ey * ey;
        }

        // ---- the text form
        public string ToText(string note)
        {
            var sb = new StringBuilder();
            if (note != null) foreach (var l in note.Split('\n')) sb.Append("# ").Append(l.TrimEnd('\r')).Append("\r\n");
            sb.Append("scale ").Append(Units.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
            foreach (var c in Countries)
            {
                var line = new StringBuilder();
                foreach (var r in c.Rings)
                {
                    var enc = new StringBuilder(); int px = 0, py = 0, kept = 0;
                    foreach (var p in r)
                    {
                        int x = (int)Math.Round(p[0] * Units), y = (int)Math.Round(p[1] * Units);
                        if (kept > 0 && x == px && y == py) continue;   // two points in the same place
                        Put(enc, x - px); Put(enc, y - py); px = x; py = y; kept++;
                    }
                    if (kept >= 3) line.Append(' ').Append(enc);
                }
                if (line.Length > 0) sb.Append(c.Code).Append(line).Append("\r\n");
            }
            return sb.ToString();
        }
        static void Put(StringBuilder sb, int v)
        {
            uint u = (uint)((v << 1) ^ (v >> 31));
            while (u >= 32) { sb.Append((char)(63 + (32 | (u & 31)))); u >>= 5; }
            sb.Append((char)(63 + u));
        }
        // null when it's missing or damaged (the map then draws the 1.7 land dots)
        public static WorldShapes Parse(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            try
            {
                var w = new WorldShapes(); double scale = 0;
                foreach (var raw in text.Split('\n'))
                {
                    var line = raw.TrimEnd('\r'); if (line.Length == 0 || line[0] == '#') continue;
                    var p = line.Split(' ');
                    if (scale == 0) { if (p[0] != "scale") return null; scale = double.Parse(p[1], CultureInfo.InvariantCulture); if (!(scale >= 1 && scale <= 1000)) return null; continue; }
                    if (p[0].Length != 2 || p.Length < 2) return null;
                    var c = new WorldShape { Code = p[0] };
                    for (int i = 1; i < p.Length; i++)
                    {
                        var r = new List<double[]>(); int at = 0, x = 0, y = 0;
                        while (at < p[i].Length)
                        {
                            x += Get(p[i], ref at); y += Get(p[i], ref at);
                            double lon = x / scale, lat = y / scale; if (Math.Abs(lon) > 180.01 || Math.Abs(lat) > 90.01) return null;
                            r.Add(new[] { lon, lat });
                        }
                        if (r.Count < 3) return null;
                        c.Rings.Add(r.ToArray());
                    }
                    w.Countries.Add(c);
                }
                return w.Countries.Count > 0 ? w : null;
            }
            catch { return null; }
        }
        static int Get(string s, ref int at)
        {
            uint u = 0; int shift = 0;
            while (true)
            {
                int c = s[at++] - 63; if (c < 0 || c > 63 || shift > 25) throw new FormatException();
                u |= (uint)(c & 31) << shift; shift += 5; if ((c & 32) == 0) break;
            }
            return (int)(u >> 1) ^ -(int)(u & 1);
        }
        // the country at a place, or null for water
        public string At(double lon, double lat) { var c = Countries.FirstOrDefault(x => LandGrid.Inside(x.Rings, lon, lat)); return c == null ? null : c.Code; }
    }
}
