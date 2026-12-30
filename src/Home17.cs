// Hallow VPN 1.7 - the Connection page feels like a VPN app: a hero card with the world map (WorldMap.cs), the status over it and
// one big Connect / Disconnect; "Search all locations" at the top; a Recents row; Statistics; the connection's details (public IP,
// tunnel, load, health, the leak test) in an expandable Details area. Recents and Statistics are kept on this PC only (settings.json)
// and count only what Hallow VPN measures itself while it runs - no invented numbers. The tray icon shows a coloured dot: green
// protected, amber connecting, lilac paused for a game, calm red not protected.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.Serialization;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using WF = System.Windows.Forms;

namespace HallowVPN
{
    // ---------------- Recents: the last places you connected to
    [DataContract]
    public class Recent
    {
        [DataMember] public string Target;   // country:NL or server:nl4851.nordvpn.com
        [DataMember] public string Name;     // Netherlands / Netherlands #4851
        [DataMember] public string Code;     // NL
        [DataMember] public string City;
        [DataMember] public string When;     // ISO time of the connect
        public bool IsCountry { get { return Target != null && Target.StartsWith("country:"); } }
        public string Sub { get { return IsCountry ? "Fastest" : (City != null ? City + " · " : "") + (Target ?? "").Substring(Math.Min(7, (Target ?? "").Length)).Split('.')[0]; } }
    }
    public static class Recents17
    {
        public const int Max = 6;
        public static List<Recent> Fix(List<Recent> l)
        {
            if (l == null) return new List<Recent>();
            return l.Where(r => r != null && Target.Parse(r.Target) != null && (Target.Parse(r.Target).Kind == "country" || Target.Parse(r.Target).Kind == "server"))
                .GroupBy(r => Target.Parse(r.Target).ToString(), StringComparer.OrdinalIgnoreCase).Select(g => { var r = g.First(); r.Target = g.Key; return r; }).Take(Max).ToList();
        }
        // newest first, each place once, at most 6
        public static void Add(List<Recent> l, Recent r)
        {
            if (r == null || Target.Parse(r.Target) == null) return;
            r.Target = Target.Parse(r.Target).ToString();
            l.RemoveAll(x => string.Equals(x.Target, r.Target, StringComparison.OrdinalIgnoreCase));
            l.Insert(0, r);
            while (l.Count > Max) l.RemoveAt(l.Count - 1);
        }
        public static bool Remove(List<Recent> l, string target) { return l.RemoveAll(x => string.Equals(x.Target, target, StringComparison.OrdinalIgnoreCase)) > 0; }
        // what a connect leaves in Recents: a country (or the country a fastest / gaming / torrents pick landed in) or a server
        public static Recent From(Target t, Server srv, DateTime when)
        {
            if (t == null || srv == null) return null;
            var w = when.ToString("s", CultureInfo.InvariantCulture);
            if (t.Kind == "server") return new Recent { Target = "server:" + srv.Host, Name = srv.Name ?? srv.Short, Code = srv.Code, City = srv.City, When = w };
            var code = t.Kind == "country" ? t.Value : srv.Code;
            if (string.IsNullOrEmpty(code)) return null;
            return new Recent { Target = "country:" + code.ToUpperInvariant(), Name = srv.Code != null && string.Equals(srv.Code, code, StringComparison.OrdinalIgnoreCase) && srv.Country != null ? srv.Country : code.ToUpperInvariant(), Code = code.ToUpperInvariant(), When = w };
        }
    }

    // ---------------- Statistics: one record per day, the last 14 days
    [DataContract]
    public class UsageDay
    {
        [DataMember] public string Day;          // yyyy-MM-dd (local)
        [DataMember] public long Seconds;        // connected (protected) time
        [DataMember] public long Up, Down;       // bytes through the VPN
        [DataMember] public long PingSum; [DataMember] public int PingCount;   // live pings to the connected server
        [DataMember] public int Pauses, Switches;                               // paused for a game / moved to a low-ping server for a game
    }
    public static class Usage17
    {
        public const int KeepDays = 14;
        static string Key(DateTime d) { return d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }
        static DateTime? Parse(string s) { DateTime d; return DateTime.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d) ? d : (DateTime?)null; }
        public static List<UsageDay> Fix(List<UsageDay> l)
        {
            if (l == null) return new List<UsageDay>();
            return l.Where(d => d != null && Parse(d.Day) != null).GroupBy(d => d.Day).Select(g => g.First())
                .Select(d => { d.Seconds = Math.Max(0, d.Seconds); d.Up = Math.Max(0, d.Up); d.Down = Math.Max(0, d.Down); d.PingSum = Math.Max(0, d.PingSum); d.PingCount = Math.Max(0, d.PingCount); d.Pauses = Math.Max(0, d.Pauses); d.Switches = Math.Max(0, d.Switches); return d; })
                .OrderByDescending(d => d.Day, StringComparer.Ordinal).Take(KeepDays).ToList();
        }
        public static UsageDay Day(List<UsageDay> l, DateTime now)
        {
            var k = Key(now); var d = l.FirstOrDefault(x => x.Day == k);
            if (d == null) { d = new UsageDay { Day = k }; l.Insert(0, d); }
            return d;
        }
        public static UsageDay Today(List<UsageDay> l, DateTime now) { var k = Key(now); return l.FirstOrDefault(x => x.Day == k) ?? new UsageDay { Day = k }; }
        public static void Prune(List<UsageDay> l, DateTime now) { var first = now.Date.AddDays(-(KeepDays - 1)); l.RemoveAll(d => { var t = Parse(d.Day); return t == null || t.Value < first || t.Value > now.Date; }); }
        // this week = today and the six days before it
        public static UsageDay Week(List<UsageDay> l, DateTime now)
        {
            var first = now.Date.AddDays(-6); var w = new UsageDay { Day = "week" };
            foreach (var d in l) { var t = Parse(d.Day); if (t == null || t.Value < first || t.Value > now.Date) continue; w.Seconds += d.Seconds; w.Up += d.Up; w.Down += d.Down; w.PingSum += d.PingSum; w.PingCount += d.PingCount; w.Pauses += d.Pauses; w.Switches += d.Switches; }
            return w;
        }
        public static int AvgPing(UsageDay d) { return d.PingCount == 0 ? -1 : (int)Math.Round((double)d.PingSum / d.PingCount); }
        // 0m, 47m, 3h 05m
        public static string Span(long seconds)
        {
            if (seconds < 0) seconds = 0; long m = seconds / 60;
            return m < 60 ? m + "m" : (m / 60) + "h " + (m % 60).ToString("00") + "m";
        }
        // traffic counters only ever grow within a connection; a smaller number means a new one (it counts from zero)
        public static long Delta(long last, long now) { return now < 0 ? 0 : last < 0 ? 0 : now >= last ? now - last : now; }
    }

    // ---------------- "Search all locations": countries, cities and servers Hallow VPN already has (nothing is fetched)
    public class SearchHit
    {
        public string Kind, Label, Sub, Code, Target;
    }
    public static class Search17
    {
        public static List<SearchHit> Find(string q, List<Country> countries, List<Server> servers, int max = 8)
        {
            var hits = new List<SearchHit>(); q = (q ?? "").Trim();
            if (q.Length == 0) return hits;
            Func<string, bool> has = s => s != null && s.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
            servers = servers ?? new List<Server>();
            foreach (var c in (countries ?? new List<Country>()).Where(c => has(c.Name) || string.Equals(c.Code, q, StringComparison.OrdinalIgnoreCase))
                .OrderBy(c => c.Name.StartsWith(q, StringComparison.OrdinalIgnoreCase) || string.Equals(c.Code, q, StringComparison.OrdinalIgnoreCase) ? 0 : 1).ThenBy(c => c.Name))
                hits.Add(new SearchHit { Kind = "country", Label = c.Name, Sub = "Country · the fastest server there", Code = c.Code, Target = "country:" + c.Code });
            // cities: the least busy server Hallow VPN knows there (no ping needed)
            foreach (var g in servers.Where(s => has(s.City) && Nord.ValidHost(s.Host)).GroupBy(s => s.City + "|" + s.Code).OrderBy(g => g.First().City))
            {
                var best = g.Where(s => s.Load >= 0).OrderBy(s => s.Load).FirstOrDefault() ?? g.First();
                hits.Add(new SearchHit { Kind = "city", Label = best.City, Sub = "City in " + (best.Country ?? best.Code) + " · its least busy server", Code = best.Code, Target = "server:" + best.Host });
            }
            foreach (var s in servers.Where(s => Nord.ValidHost(s.Host) && (s.Short.StartsWith(q, StringComparison.OrdinalIgnoreCase) || has(s.Name))).OrderBy(s => s.Load < 0 ? 999 : s.Load).ThenBy(s => s.Short))
                hits.Add(new SearchHit { Kind = "server", Label = s.Name ?? s.Short, Sub = "Server " + s.Short + (s.City != null ? " · " + s.City : "") + (s.Load >= 0 ? " · " + s.Load + "% busy" : ""), Code = s.Code, Target = "server:" + s.Host });
            return hits.Take(max).ToList();
        }
    }

    // ---------------- the tray icon's state
    public static class Tray17
    {
        public static string Key(Phase p, bool paused) { return p == Phase.On ? "on" : p == Phase.Connecting || p == Phase.Disconnecting ? "busy" : paused ? "paused" : "off"; }
        // the tooltip (Windows allows 63 characters)
        public static string Text(Phase p, bool paused, string server)
        {
            var t = p == Phase.On ? "Hallow VPN - Protected" + (server != null ? " (" + server + ")" : "") : p == Phase.Connecting ? "Hallow VPN - Connecting…" : p == Phase.Disconnecting ? "Hallow VPN - Disconnecting…" : paused ? "Hallow VPN - Paused for your game" : "Hallow VPN - Not protected";
            return t.Length > 63 ? t.Substring(0, 63) : t;
        }
        public static System.Drawing.Color Colour(string key)
        {
            return System.Drawing.ColorTranslator.FromHtml(key == "on" ? "#3DBE6E" : key == "busy" ? "#F0BE5A" : key == "paused" ? "#C8CCD3" : "#E05A64");
        }
        // the app's icon with a status dot in the bottom-right corner (outlined, so it reads on light and dark taskbars)
        public static System.Drawing.Bitmap Badge(System.Drawing.Bitmap icon, string key)
        {
            int n = 32; var b = new System.Drawing.Bitmap(n, n, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (var g = System.Drawing.Graphics.FromImage(b))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                if (icon != null) g.DrawImage(icon, 0, 0, n, n);
                float d = 15, x = n - d - 0.5f, y = n - d - 0.5f;
                using (var outline = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(255, 15, 17, 20))) g.FillEllipse(outline, x - 2, y - 2, d + 2.5f, d + 2.5f);
                using (var dot = new System.Drawing.SolidBrush(Colour(key))) g.FillEllipse(dot, x, y, d - 1.5f, d - 1.5f);
            }
            return b;
        }
    }

    public partial class Controller
    {
        bool connectingAuto; long usageUp = -1, usageDown = -1; bool usageDirty; DateTime lastPingSampled = DateTime.MinValue; int tick17;
        string trayKey; IntPtr trayHicon; System.Drawing.Bitmap trayBase;
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);

        // a connect a person asked for goes to Recents (not Hallow VPN's own: auto-reconnects, game switches, auto-connect)
        void Connected17(Server srv)
        {
            usageUp = usageDown = 0;   // RAS / the tunnel count this connection from zero
            if (connectingAuto) return;   // (--snap never saves: its settings are frozen)
            var r = Recents17.From(CurrentTarget, srv, Now()); if (r == null) return;
            Recents17.Add(S.Recents, r); S.Save();
        }
        public void RemoveRecent(string target) { if (Recents17.Remove(S.Recents, target)) { S.Save(); Fire(); } }
        // once a second (Tick): protected time; the data counters every 30 s while connected (a local read, nothing is sent)
        void Tick17()
        {
            if (SnapMode) return;
            tick17++;
            if (Phase == Phase.On)
            {
                Usage17.Day(S.Usage, Now()).Seconds++; usageDirty = true;
                if (tick17 % 30 == 0) ThreadPool.QueueUserWorkItem(_ => { ReadTraffic17(); ui.BeginInvoke(new Action(UsageTraffic17)); });
            }
            else usageUp = usageDown = -1;
            if (usageDirty && (tick17 % 60 == 0 || Phase == Phase.Off)) { usageDirty = false; Usage17.Prune(S.Usage, Now()); S.Save(); }
        }
        void ReadTraffic17()
        {
            long s, r; TimeSpan d;
            try
            {
                if (Proto == ProtoWg) { if (Tunnel.Stats(out s, out r)) { HSent = s; HRecv = r; } }
                else if (Vpn.Stats(out s, out r, out d)) { HSent = s; HRecv = r; HDur = d; }
            }
            catch { }
        }
        void UsageTraffic17()
        {
            if (Phase != Phase.On || HSent < 0 || HRecv < 0) return;
            if (usageUp < 0) { usageUp = HSent; usageDown = HRecv; return; }   // connected before Hallow VPN started: count from now
            var day = Usage17.Day(S.Usage, Now());
            day.Up += Usage17.Delta(usageUp, HSent); day.Down += Usage17.Delta(usageDown, HRecv); usageUp = HSent; usageDown = HRecv; usageDirty = true;
        }
        // after the Connection page's health read: the data, and each new live ping once
        void UsageHealth17()
        {
            UsageTraffic17();
            if (Phase == Phase.On && LivePing >= 0 && lastPing != lastPingSampled) { lastPingSampled = lastPing; var day = Usage17.Day(S.Usage, Now()); day.PingSum += LivePing; day.PingCount++; usageDirty = true; }
        }
        void UsageGame17(bool pause) { var day = Usage17.Day(S.Usage, Now()); if (pause) day.Pauses++; else day.Switches++; usageDirty = true; }
        public UsageDay UsageToday { get { return Usage17.Today(S.Usage, Now()); } }
        public UsageDay UsageWeek { get { return Usage17.Week(S.Usage, Now()); } }

        // the tray icon follows the state (only when it changes)
        void TrayState17()
        {
            if (tray == null) return;
            var key = Tray17.Key(Phase, PausedForGame);
            try { tray.Text = Tray17.Text(Phase, PausedForGame, Phase == Phase.On && Current != null ? Current.Short : null); } catch { }
            if (key == trayKey) return; trayKey = key;
            try
            {
                if (trayBase == null) using (var ico = System.Drawing.Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location)) trayBase = ico.ToBitmap();
                using (var bmp = Tray17.Badge(trayBase, key))
                {
                    var h = bmp.GetHicon(); var old = trayHicon;
                    tray.Icon = System.Drawing.Icon.FromHandle(h); trayHicon = h;
                    if (old != IntPtr.Zero) DestroyIcon(old);
                }
            }
            catch { }
        }

        // --snap: the moment between the click and the dial (nothing is dialled)
        public void SnapConnecting() { if (!SnapMode) return; Phase = Phase.Connecting; CurrentTarget = Target.Parse("country:SE"); LastError = null; }
        // --snap: made-up Recents and Statistics (never saved - settings are frozen in snap mode)
        void Snap17()
        {
            S.Recents = new List<Recent> {
                new Recent { Target = "country:NL", Name = "Netherlands", Code = "NL" },
                new Recent { Target = "server:de5678.nordvpn.com", Name = "Germany #5678", Code = "DE", City = "Frankfurt" },
                new Recent { Target = "country:US", Name = "United States", Code = "US" },
                new Recent { Target = "country:SE", Name = "Sweden", Code = "SE" },
                new Recent { Target = "country:JP", Name = "Japan", Code = "JP" },
                new Recent { Target = "server:uk2214.nordvpn.com", Name = "United Kingdom #2214", Code = "GB", City = "London" } };
            var now = DateTime.Now; Func<int, string> day = n => now.Date.AddDays(-n).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            S.Usage = new List<UsageDay> {
                new UsageDay { Day = day(0), Seconds = 3 * 3600 + 5 * 60, Up = 182452224, Down = 1932735283, PingSum = 23 * 40, PingCount = 40, Pauses = 1 },
                new UsageDay { Day = day(1), Seconds = 2 * 3600 + 40 * 60, Up = 96468992, Down = 1288490188, PingSum = 31 * 60, PingCount = 60, Pauses = 2, Switches = 1 },
                new UsageDay { Day = day(3), Seconds = 1 * 3600 + 12 * 60, Up = 41943040, Down = 734003200, PingSum = 28 * 20, PingCount = 20 },
                new UsageDay { Day = day(9), Seconds = 5 * 3600, Up = 1, Down = 1 } };
        }
    }

    public partial class MainWindow
    {
        MapView heroMap; TextBlock heroPing, statSession; TextBlock clock2; bool detailsOpen; string searchText = "";
        public bool SnapDetails { set { detailsOpen = value; } }
        public string SnapSearch { set { searchText = value ?? ""; } }

        // ================= Connection (1.7)
        FrameworkElement ConnectPage()
        {
            heroPing = null; statSession = null; clock2 = null; hTraffic = null;
            // 1.7.1: the whole window's width (up to an ultra-wide limit, then centred) - the map, status and list share it (Connect171.cs)
            var sp = new StackPanel { Margin = new Thickness(Layout171.Margin, 20, Layout171.Margin, 28), MaxWidth = Layout171.MaxContent + 2 * Layout171.Margin };
            bool can = (c.HasAccount || (c.ProtoFor(false) == Controller.ProtoWg && c.NordLynxReady)) && c.Home.Current == null;
            var search = SearchArea(can); Panel.SetZIndex(search, 10); sp.Children.Add(search);   // its results float over the hero
            // the notes that need a step first (as in 1.6)
            if (!c.HasAccount) { sp.Children.Add(Ui.Note("Add your VPN account's service credentials first - the Account page says where to find them.", "Amber", "AmberBg")); sp.Children.Add(Wrap(Go("account", "Open Account"))); sp.Children.Add(new Border { Height = 10 }); }
            if (c.CaChecked && !c.CaInstalled) { sp.Children.Add(Ui.Note("Windows doesn't trust the VPN servers yet: the VPN certificate isn't installed. Without it, connecting fails with error 13801. Install it on the Account page (Windows asks for permission).", "Amber", "AmberBg")); }
            if (c.Home.Current != null) sp.Children.Add(Ui.Note("Home mode is on: your traffic goes through " + c.Home.Current.Name + " (private network). Stop it on the Home page to use Hallow VPN.", "Lilac", "LilacBg"));
            if (!c.S.SetupDone && c.Phase != Phase.On) { sp.Children.Add(Ui.Note("First time? The setup walks you through it: your service credentials, the VPN certificate, then a test connection.", "Lilac", "LilacBg")); sp.Children.Add(Wrap(Go("setup", "Open the setup"))); sp.Children.Add(new Border { Height = 10 }); }
            bool winLogin = c.HasAccount && c.ProtoFor(false) != Controller.ProtoWg && c.WindowsLogin();
            if (c.HasAccount && c.Phase == Phase.Off && c.ProtoFor(false) != Controller.ProtoWg && !winLogin)
            {
                sp.Children.Add(Ui.Note("One-time step: Windows has to remember your VPN login itself (the VPN's sign-in type only works that way). Click below - a Windows box opens in front of this window. Paste the same service username and password into it, keep \"Save\" ticked and click Connect. After that Hallow VPN connects, reconnects and auto-connects by itself. Windows keeps it encrypted for your Windows user.", "Amber", "AmberBg"));
                var sign = Ui.Btn("Sign in through Windows (opens a Windows box)", () => { Say("Getting the \"Hallow VPN\" connection ready…"); c.RepairAsync("profile", e => { if (e != null) { Say(e); return; } Say(Ras.WindowsSignIn(WindowsVpn.Phonebook, () => Dispatcher.BeginInvoke(new Action(() => c.Poke()))) ?? "Windows' sign-in box is open in front of this window (if you don't see it, check the taskbar): paste the service username and password, tick Save (Me only), click Connect."); }); });
                sp.Children.Add(Wrap(sign)); sp.Children.Add(new Border { Height = 10 });
            }
            if (c.Ipv6 && !c.KillSwitchOn && c.S.SplitMode != Split.Only) sp.Children.Add(Ui.Note("This PC has IPv6 internet. The compatible tunnel carries IPv4 only, so IPv6 traffic can go around the VPN. The kill switch blocks public IPv6 (Kill switch page).", "Amber", "AmberBg"));

            var heroEl = Hero(can, winLogin); sp.Children.Add(heroEl);
            if (c.LastError != null) { var e = Ui.Note(c.LastError, "Red", "RedBg"); e.Margin = new Thickness(0, 10, 0, 0); sp.Children.Add(e); if (c.Phase == Phase.Off) sp.Children.Add(Wrap(Go("fix", "Fix my connection"))); }
            if (c.Phase == Phase.On) sp.Children.Add(DetailsArea());

            sp.Children.Add(Section("Recents"));
            sp.Children.Add(RecentsRow(can));
            sp.Children.Add(Section("Statistics"));
            sp.Children.Add(StatsCards());

            if (c.S.Favourites.Count > 0)
            {
                sp.Children.Add(Section("Favourites"));
                var w = new WrapPanel();
                foreach (var f in c.S.Favourites)
                {
                    var ff = f;
                    var b = new Button { Style = Ui.S("Ghost"), Background = Ui.R("Panel"), Margin = new Thickness(0, 0, 8, 8), Padding = new Thickness(12, 8, 14, 8), IsEnabled = can && c.Phase != Phase.Connecting && c.Phase != Phase.Disconnecting };
                    var row = new StackPanel { Orientation = Orientation.Horizontal }; var tile = Ui.RoundFlag(f.Code, 18); tile.Margin = new Thickness(0, 0, 8, 0); row.Children.Add(tile);
                    row.Children.Add(new TextBlock { Text = f.Name ?? f.Host, VerticalAlignment = VerticalAlignment.Center }); b.Content = row;
                    b.Click += (s, e) => Act(c.Connect(Target.Parse("server:" + ff.Host), true));
                    w.Children.Add(b);
                }
                sp.Children.Add(w);
            }
            sp.Children.Add(Section("How it behaves"));
            var chips = new WrapPanel();
            chips.Children.Add(StatePill("Kill switch " + (c.KillSwitchOn ? "on" : c.KillSwitchPartial ? "partly installed" : "off"), c.KillSwitchOn ? "Green" : c.KillSwitchPartial ? "Amber" : "Muted", () => Show("killswitch")));
            chips.Children.Add(StatePill(Split.Label(c.S.SplitMode), c.S.SplitMode == Split.All ? "Muted" : "Lilac", () => Show("split")));
            var gm = c.EffGame();
            chips.Children.Add(StatePill("When I play: " + (gm == Games.ModePause ? "pause" : gm == Games.ModeLowPing ? "low-ping server" : "nothing"), gm == Games.ModeOff ? "Muted" : "Lilac", () => Show("gaming")));
            chips.Children.Add(StatePill("Auto-reconnect " + (c.S.AutoReconnect ? "on" : "off"), c.S.AutoReconnect ? "Green" : "Muted", () => Show("settings")));
            if (c.Game != null) chips.Children.Add(StatePill("Playing: " + c.Game, "AccentBrush", () => Show("gaming")));
            sp.Children.Add(chips);
            var sv = Scroll(sp);
            // the map is as tall as the visible page allows: re-place it whenever the window changes size
            var hp = heroEl as HeroPanel171;
            if (hp != null) { hp.ViewHeight = () => sv.ActualHeight; /* not ViewportHeight: the scroll area updates that a moment later */ sv.SizeChanged += (s, e) => { if (e.HeightChanged) hp.InvalidateMeasure(); }; }
            return sv;
        }

        // ---- the hero: the map card, the status panel (one big button and small chips) and the Locations list (1.7.1: side by side or stacked)
        FrameworkElement Hero(bool can, bool winLogin)
        {
            string code = null, place = null; Point? at = null;
            if (c.Phase == Phase.On && c.Current != null)
            {
                code = c.Current.Code; place = (c.Current.Country ?? c.Current.Short) + (c.Current.City != null ? " · " + c.Current.City : "");
                at = c.Current.Lat != 0 || c.Current.Lon != 0 ? new Point(c.Current.Lon, c.Current.Lat) : Places.Of(c.Current.Code);
            }
            else if (c.Phase == Phase.Connecting && c.CurrentTarget != null)
            {
                if (c.CurrentTarget.Kind == "country") { code = c.CurrentTarget.Value; var co = c.Book.Countries.FirstOrDefault(x => x.Code == code); place = co != null ? co.Name : code; at = Places.Of(code); }
                else if (c.CurrentTarget.Kind == "server") { var s = c.Book.Find(c.CurrentTarget.Value); if (s != null) { code = s.Code; place = s.Name; at = s.Lat != 0 || s.Lon != 0 ? new Point(s.Lon, s.Lat) : Places.Of(s.Code); } }
            }
            var state = c.Phase == Phase.On ? "on" : c.Phase == Phase.Connecting ? "connecting" : "off";
            var mapCard = MapCard171(code, at, state);

            // 1.7.1: the status has its own panel - beside the map on a wide window, under it on a narrow one
            var left = new StackPanel();
            string word, key, bgKey;
            if (c.Phase == Phase.On) { word = "Protected"; key = "Green"; bgKey = "GreenBg"; }
            else if (c.Phase == Phase.Connecting) { word = "Connecting…"; key = "Amber"; bgKey = "AmberBg"; }
            else if (c.Phase == Phase.Disconnecting) { word = "Disconnecting…"; key = "Amber"; bgKey = "AmberBg"; }
            else if (c.PausedForGame) { word = "Paused for your game"; key = "Lilac"; bgKey = "LilacBg"; }
            else { word = "Not protected"; key = "Red"; bgKey = "RedBg"; }
            var head = new Grid(); head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); head.ColumnDefinitions.Add(new ColumnDefinition());
            var shield = new Grid { Width = 40, Height = 40, Margin = new Thickness(0, 0, 14, 0), VerticalAlignment = VerticalAlignment.Center };
            shield.Children.Add(new Ellipse { Fill = Ui.R(bgKey) });
            if (c.Phase == Phase.Connecting || c.Phase == Phase.Disconnecting) shield.Children.Add(Ring(Ui.R(key)));
            var si = Icons.Make("shield-halved", 18, Ui.R(key)); si.HorizontalAlignment = HorizontalAlignment.Center; si.VerticalAlignment = VerticalAlignment.Center; shield.Children.Add(si);
            head.Children.Add(shield);
            var wordT = new TextBlock { Text = word, FontSize = 28, FontWeight = FontWeights.SemiBold, FontFamily = Ui.Head, Foreground = Ui.R(key), VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap }; Grid.SetColumn(wordT, 1); head.Children.Add(wordT);
            left.Children.Add(head);
            var where = new DockPanel { Margin = new Thickness(54, 6, 0, 0) };
            if (code != null) { var f = Ui.RoundFlag(code, 20); f.Margin = new Thickness(0, 0, 9, 0); f.VerticalAlignment = VerticalAlignment.Top; DockPanel.SetDock(f, Dock.Left); where.Children.Add(f); }
            string whereText = place ?? (c.Phase == Phase.Connecting ? (c.CurrentTarget != null ? "Picking " + TargetLabel(c.CurrentTarget) + "…" : "Picking a server…")
                : c.PausedForGame ? (c.Game ?? "A game") + " is running - back 10 s after it closes"
                : c.Phase == Phase.Off ? "Your traffic goes out directly" : "");
            where.Children.Add(new TextBlock { Text = whereText, FontSize = 15, FontWeight = place != null ? FontWeights.SemiBold : FontWeights.Normal, Foreground = place != null ? Ui.R("Text") : Ui.R("TextSoft"), VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap });
            left.Children.Add(where);

            // ONE big button
            Button big;
            if (c.Phase == Phase.On) big = Ui.Btn("Disconnect", () => c.Disconnect(true), true);
            else if (c.Phase == Phase.Connecting) big = Ui.Btn("Cancel", () => c.Cancel());
            else if (c.Phase == Phase.Disconnecting) { big = Ui.Btn("Disconnecting…", null); big.IsEnabled = false; }
            else { var t = Target.Parse(c.S.LastTarget); big = Ui.Btn("Connect", () => Act(c.Connect(t, true)), true); big.IsEnabled = can; big.ToolTip = "Quick connect: " + TargetLabel(t); }
            big.Height = 48; big.FontSize = 15; big.Margin = new Thickness(0);
            var btns = new StackPanel(); btns.Children.Add(big);
            if (c.Phase == Phase.Off)
            {
                var t = Target.Parse(c.S.LastTarget);
                var q = Ui.Muted("Quick connect · " + TargetLabel(t), 11.5); q.Margin = new Thickness(2, 6, 0, 0); btns.Children.Add(q);
            }
            // small chips
            var chips = new WrapPanel();
            if (c.Phase == Phase.On)
            {
                if (c.CurrentTarget == null || c.CurrentTarget.Kind != "gaming") chips.Children.Add(ChipButton("gamepad", "Best for gaming", () => Act(c.Connect(new Target { Kind = "gaming" }, true)), true));
                else chips.Children.Add(HeroChip("gamepad", null, "Best for gaming", null));
                chips.Children.Add(HeroChip(c.Proto == Controller.ProtoWg ? "bolt" : "lock", null, c.Proto == Controller.ProtoWg ? "Fast tunnel" : "Compatible tunnel", c.Proto == Controller.ProtoWg ? "NordLynx through WireGuard for Windows" : "IKEv2 through Windows' built-in VPN client"));
                if (c.Current != null) chips.Children.Add(HeroChip("globe", null, c.Current.Short, c.Current.Host));
                clock = new TextBlock { Text = c.Since == null ? "-" : Fmt.Span(c.Now() - c.Since.Value), FontFamily = Ui.Mono, FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center };
                chips.Children.Add(HeroChip(null, "Connected", clock, "How long this connection has been up"));
                heroPing = new TextBlock { FontFamily = Ui.Mono, FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center };
                chips.Children.Add(HeroChip(null, "Ping", heroPing, "A live ping to the server, measured by this PC"));
            }
            else if (c.Phase == Phase.Off)
            {
                var t = Target.Parse(c.S.LastTarget); bool idle = can;
                var gb = ChipButton("gamepad", "Best for gaming", () => Act(c.Connect(new Target { Kind = "gaming" }, true)), idle && t.Kind != "gaming"); chips.Children.Add(gb);
                chips.Children.Add(ChipButton("share-nodes", "Best for torrents", () => Act(c.Connect(new Target { Kind = "p2p" }, true)), idle && t.Kind != "p2p"));
                chips.Children.Add(ChipButton("globe", "Pick a server", () => Show("servers"), true));
                var np = c.ProtoFor(false);
                chips.Children.Add(HeroChip(np == Controller.ProtoWg ? "bolt" : "lock", null, np == Controller.ProtoWg ? "Fast tunnel" : "Compatible tunnel", "The tunnel the next connect uses (Fast tunnel page)"));
            }
            // two shapes: a column beside the map (wide), or a strip under it - words left, the big button right (narrow)
            var sg = new Grid();
            sg.ColumnDefinitions.Add(new ColumnDefinition()); sg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            for (int i = 0; i < 3; i++) sg.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            sg.Children.Add(left); sg.Children.Add(btns); sg.Children.Add(chips);
            Action<bool> mode = wide =>
            {
                Grid.SetRow(left, 0); Grid.SetColumn(left, 0); Grid.SetColumnSpan(left, wide ? 2 : 1); left.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetRow(btns, wide ? 1 : 0); Grid.SetColumn(btns, wide ? 0 : 1); Grid.SetColumnSpan(btns, wide ? 2 : 1); Grid.SetRowSpan(btns, wide ? 1 : 2);
                btns.Margin = wide ? new Thickness(0, 20, 0, 0) : new Thickness(24, 0, 0, 0); btns.VerticalAlignment = VerticalAlignment.Center;
                big.Width = wide ? double.NaN : 240; big.HorizontalAlignment = wide ? HorizontalAlignment.Stretch : HorizontalAlignment.Left;
                Grid.SetRow(chips, wide ? 2 : 1); Grid.SetColumn(chips, 0); Grid.SetColumnSpan(chips, wide ? 2 : 1);
                chips.Margin = wide ? new Thickness(0, 16, 0, -6) : new Thickness(54, 12, 0, -6);
            };
            mode(true);
            var status = Ui.Card(sg, 22);
            UpdateHealth17();
            hero = new HeroPanel171 { Mode = mode };
            hero.Children.Add(mapCard); hero.Children.Add(status); hero.Children.Add(LocationsCard171(can));
            return hero;
        }
        // a slowly turning ring around the shield while connecting
        FrameworkElement Ring(Brush b)
        {
            var g = new Grid();
            g.Children.Add(new Ellipse { Stroke = b, StrokeThickness = 2.5, Opacity = 0.2 });
            var rot = new RotateTransform(Snap.On ? 30 : 0);
            var arc = new Path { Stroke = b, StrokeThickness = 2.5, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, Data = Geometry.Parse("M 20,1.25 A 18.75,18.75 0 0 1 38.75,20"), Width = 40, Height = 40, RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = rot };
            g.Children.Add(arc);
            if (!Snap.On) { var a = new DoubleAnimation(0, 360, TimeSpan.FromSeconds(1.1)) { RepeatBehavior = RepeatBehavior.Forever }; Timeline.SetDesiredFrameRate(a, 30); rot.BeginAnimation(RotateTransform.AngleProperty, a); }
            return g;
        }
        static Border HeroChip(string icon, string label, object value, string tip)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            if (icon != null) { var ic = Icons.Make(icon, 11, Ui.R("Muted")); ic.Margin = new Thickness(0, 0, 7, 0); ic.VerticalAlignment = VerticalAlignment.Center; row.Children.Add(ic); }
            if (label != null) row.Children.Add(new TextBlock { Text = label + "  ", FontSize = 11.5, Foreground = Ui.R("Muted"), VerticalAlignment = VerticalAlignment.Center });
            if (value is string) row.Children.Add(new TextBlock { Text = (string)value, FontSize = 11.5, Foreground = Ui.R("TextSoft"), VerticalAlignment = VerticalAlignment.Center });
            else if (value is UIElement) row.Children.Add((UIElement)value);
            var b = new Border { Background = Ui.R("PanelHi"), CornerRadius = new CornerRadius(13), Padding = new Thickness(11, 5, 12, 6), Margin = new Thickness(0, 0, 6, 6), Child = row };
            if (tip != null) b.ToolTip = tip;
            return b;
        }
        static Button ChipButton(string icon, string text, Action click, bool enabled)
        {
            var b = new Button { Style = Ui.S("Ghost"), Background = Ui.R("PanelHi"), Padding = new Thickness(11, 5, 12, 6), Margin = new Thickness(0, 0, 6, 6), IsEnabled = enabled, FontSize = 11.5, Content = Icons.WithText(icon, text, 11, Ui.R("TextSoft")) };
            b.Click += (s, e) => click(); return b;
        }
        // the live ping chip and the session's data (the 2 s health read updates them)
        void UpdateHealth17()
        {
            if (heroPing != null)
            {
                heroPing.Text = c.LivePing < 0 ? "-" : c.LivePing + " ms";
                heroPing.Foreground = c.LivePing < 0 ? Ui.R("Muted") : c.LivePing < 50 ? Ui.R("Green") : c.LivePing <= 150 ? Ui.R("Amber") : Ui.R("Red");
            }
            if (statSession != null) statSession.Text = c.Phase == Phase.On && c.HSent >= 0 ? "↑ " + Diagnosis.Bytes(c.HSent) + "  ↓ " + Diagnosis.Bytes(c.HRecv) : "-";
        }

        // ---- "Search all locations"
        FrameworkElement SearchArea(bool can)
        {
            var sp = new StackPanel { Margin = new Thickness(0, 0, 0, 14) };
            var box = new Grid { MaxWidth = 560, HorizontalAlignment = HorizontalAlignment.Left };
            var field = Ui.Field(searchText); field.FontFamily = (FontFamily)Application.Current.FindResource("BodyFont"); field.FontSize = 13.5; field.Height = 40; field.Width = 560; field.ToolTip = "Countries, cities and servers Hallow VPN knows. Enter connects to the best one.";
            box.Children.Add(field);
            var hint = Ui.Muted("Search all locations", 13.5); hint.Margin = new Thickness(13, 0, 0, 0); hint.VerticalAlignment = VerticalAlignment.Center; hint.IsHitTestVisible = false; hint.Visibility = searchText.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            box.Children.Add(hint);
            var mag = Icons.Make("magnifying-glass", 14, Ui.R("Muted")); mag.HorizontalAlignment = HorizontalAlignment.Right; mag.VerticalAlignment = VerticalAlignment.Center; mag.Margin = new Thickness(0, 0, 14, 0); mag.IsHitTestVisible = false;
            box.Children.Add(mag);
            sp.Children.Add(box);
            // the results float over the hero card (the page gives this area the top z-order), so nothing jumps while typing
            var results = new StackPanel();
            var resultsCard = new Border { Background = Ui.R("Panel"), BorderBrush = Ui.R("Line"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(16), Padding = new Thickness(6), Margin = new Thickness(0, 6, 0, 0), MaxWidth = 560, Width = 560, HorizontalAlignment = HorizontalAlignment.Left, Child = results,
                Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 18, ShadowDepth = 4, Opacity = 0.35, Color = Colors.Black } };
            var floatHost = new Canvas { Height = 0, ClipToBounds = false };
            floatHost.Children.Add(resultsCard);
            sp.Children.Add(floatHost);
            List<SearchHit> hits = new List<SearchHit>();
            Action<SearchHit> go = h =>
            {
                if (h == null) return;
                bool ok = can && c.Phase != Phase.Connecting && c.Phase != Phase.Disconnecting;   // the same checks as the Servers page
                if (!ok) { Say(c.Home.Current != null ? "Home mode is on - stop it on the Home page first." : !can ? "Add your VPN account first (Account page)." : "Hallow VPN is busy - wait a moment."); return; }
                searchText = ""; Act(c.Connect(Target.Parse(h.Target), true));
            };
            Action fill = () =>
            {
                results.Children.Clear();
                hits = Search17.Find(searchText, c.Book.Countries, c.Book.AllCached());
                resultsCard.Visibility = searchText.Trim().Length == 0 ? Visibility.Collapsed : Visibility.Visible;
                if (hits.Count == 0) { var m = Ui.Muted(c.Book.Countries.Count == 0 ? "Getting the country list…" : "Nothing matches \"" + searchText.Trim() + "\".", 12); m.Margin = new Thickness(10, 6, 10, 6); results.Children.Add(m); return; }
                bool first = true;
                foreach (var h in hits)
                {
                    var hh = h;
                    var row = new DockPanel();
                    var flag = Ui.RoundFlag(h.Code, 22); flag.Margin = new Thickness(0, 0, 12, 0); DockPanel.SetDock(flag, Dock.Left); row.Children.Add(flag);
                    if (first) { var enter = Ui.Muted("Enter", 11); enter.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(enter, Dock.Right); row.Children.Add(enter); }
                    var tx = new StackPanel(); tx.Children.Add(new TextBlock { Text = h.Label, FontWeight = FontWeights.SemiBold }); tx.Children.Add(Ui.Muted(h.Sub, 11.5)); row.Children.Add(tx);
                    var b = new Button { Style = Ui.S("Nav"), Content = row, Padding = new Thickness(10, 6, 12, 6), HorizontalContentAlignment = HorizontalAlignment.Stretch, Tag = first ? "on" : null, IsEnabled = can };
                    b.Click += (s, e) => go(hh);
                    results.Children.Add(b); first = false;
                }
            };
            fill();
            field.TextChanged += (s, e) => { searchText = field.Text; hint.Visibility = field.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed; fill(); };
            field.GotKeyboardFocus += (s, e) => { if (c.Book.Countries.Count == 0 && !Snap.On) LoadCountries(); };
            field.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter) { e.Handled = true; go(hits.FirstOrDefault()); }
                else if (e.Key == Key.Escape) { field.Text = ""; }
            };
            return sp;
        }

        // ---- Recents: Quick connect, then the last places (round flags), scroll arrows, right-click or ⋯ to remove
        FrameworkElement RecentsRow(bool can)
        {
            bool idle = can && c.Phase != Phase.Connecting && c.Phase != Phase.Disconnecting;
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(RecentCard(null, "Quick connect", "Fastest server", idle, () => Act(c.Connect(new Target { Kind = "fastest" }, true)), null));
            foreach (var r in c.S.Recents)
            {
                var rr = r; var t = Target.Parse(r.Target);
                bool here = c.Phase == Phase.On && c.Current != null && (t.Kind == "server" ? c.Current.Host == t.Value : c.CurrentTarget != null && c.CurrentTarget.ToString() == t.ToString());
                row.Children.Add(RecentCard(r.Code, r.Name, here ? "Connected" : r.Sub, idle && !here, () => Act(c.Connect(t, true)), () => { c.RemoveRecent(rr.Target); Say("Removed " + rr.Name + " from Recents."); }));
            }
            var sv = new ScrollViewer { Content = row, HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, CanContentScroll = false };
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.Children.Add(sv);
            var back = ArrowButton(true, () => sv.ScrollToHorizontalOffset(Math.Max(0, sv.HorizontalOffset - 420))); Grid.SetColumn(back, 1); back.Margin = new Thickness(8, 0, 2, 8); g.Children.Add(back);
            var fwd = ArrowButton(false, () => sv.ScrollToHorizontalOffset(sv.HorizontalOffset + 420)); Grid.SetColumn(fwd, 2); fwd.Margin = new Thickness(2, 0, 0, 8); g.Children.Add(fwd);
            back.IsEnabled = false;
            sv.ScrollChanged += (s, e) => { back.IsEnabled = sv.HorizontalOffset > 0.5; fwd.IsEnabled = sv.HorizontalOffset < sv.ScrollableWidth - 0.5; };
            var sp = new StackPanel(); sp.Children.Add(g);
            if (c.S.Recents.Count == 0) sp.Children.Add(Ui.Muted("Places you connect to show up here (kept on this PC only).", 11.5));
            return sp;
        }
        FrameworkElement RecentCard(string code, string title, string sub, bool enabled, Action click, Action remove)
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            FrameworkElement icon;
            if (code == null)
            {   // Quick connect: a bolt in the accent
                var q = new Grid { Width = 32, Height = 32 }; q.Children.Add(new Ellipse { Fill = Ui.R("AccentGlow") });
                var b = Icons.Make("bolt", 14, Ui.R("AccentBrush")); b.HorizontalAlignment = HorizontalAlignment.Center; b.VerticalAlignment = VerticalAlignment.Center; q.Children.Add(b); icon = q;
            }
            else icon = Ui.RoundFlag(code, 32);
            icon.Margin = new Thickness(0, 0, 11, 0); icon.VerticalAlignment = VerticalAlignment.Center; g.Children.Add(icon);
            var tx = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            tx.Children.Add(new TextBlock { Text = title, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis });
            tx.Children.Add(new TextBlock { Text = sub, FontSize = 11.5, Foreground = sub == "Connected" ? Ui.R("Green") : Ui.R("Muted"), TextTrimming = TextTrimming.CharacterEllipsis });
            Grid.SetColumn(tx, 1); g.Children.Add(tx);
            var card = new Border { Child = g, Width = 214, Height = 62, Background = Ui.R("Panel"), CornerRadius = new CornerRadius(16), Padding = new Thickness(12, 0, 4, 0), Margin = new Thickness(0, 0, 8, 8), Cursor = enabled ? Cursors.Hand : null, Opacity = enabled || sub == "Connected" ? 1 : 0.6, ToolTip = code == null ? "Connect to the fastest server" : title + " - " + sub };
            if (remove != null)
            {
                var menu = new ContextMenu(); var mi = new MenuItem { Header = "Remove from Recents" }; mi.Click += (s, e) => remove(); menu.Items.Add(mi);
                card.ContextMenu = menu;
                var more = new Button { Style = Ui.S("Ghost"), Content = Icons.Make("ellipsis", 13, Ui.R("TextSoft")), Padding = new Thickness(7, 9, 7, 9), VerticalAlignment = VerticalAlignment.Center, ToolTip = "More" };
                more.Click += (s, e) => { menu.PlacementTarget = more; menu.Placement = PlacementMode.Bottom; menu.IsOpen = true; };
                Grid.SetColumn(more, 2); g.Children.Add(more);
            }
            card.MouseEnter += (s, e) => { if (enabled) card.Background = Ui.R("PanelHi"); }; card.MouseLeave += (s, e) => card.Background = Ui.R("Panel");
            card.MouseLeftButtonUp += (s, e) => { if (enabled) click(); };
            return card;
        }
        static Button ArrowButton(bool left, Action click)
        {
            var p = new Path { Data = Geometry.Parse(left ? "M 6,0 L 0,6 L 6,12" : "M 0,0 L 6,6 L 0,12"), Stroke = Ui.R("TextSoft"), StrokeThickness = 1.8, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round, Width = 7, Height = 12, Stretch = Stretch.None };
            var b = new Button { Style = Ui.S("Ghost"), Background = Ui.R("Panel"), Content = p, Width = 34, Height = 62, Padding = new Thickness(0), HorizontalContentAlignment = HorizontalAlignment.Center, ToolTip = left ? "Back" : "More recents" };
            b.Click += (s, e) => click(); return b;
        }

        // ---- Statistics: only what Hallow VPN measured on this PC
        FrameworkElement StatsCards()
        {
            var today = c.UsageToday; var week = c.UsageWeek;
            var grid = new System.Windows.Controls.Primitives.UniformGrid { Columns = 4 };
            Func<string, UIElement, string, Border> card = (label, value, sub) =>
            {
                var sp = new StackPanel();
                sp.Children.Add(Ui.Caps(label, 10.5));
                if (value is FrameworkElement) ((FrameworkElement)value).Margin = new Thickness(0, 8, 0, 3);
                sp.Children.Add(value);
                sp.Children.Add(Ui.Muted(sub, 11.5));
                var b = Ui.Card(sp, 16); b.Margin = new Thickness(0, 0, 8, 8); return b;
            };
            Func<string, TextBlock> big = s => new TextBlock { Text = s, FontSize = 20, FontWeight = FontWeights.SemiBold, FontFamily = Ui.Head, TextTrimming = TextTrimming.CharacterEllipsis };
            grid.Children.Add(card("Protected today", big(Usage17.Span(today.Seconds)), "This week " + Usage17.Span(week.Seconds)));
            statSession = new TextBlock { FontSize = 15, FontWeight = FontWeights.SemiBold, FontFamily = Ui.Head, TextTrimming = TextTrimming.CharacterEllipsis };
            grid.Children.Add(card("Data this session", statSession, week.Up + week.Down > 0 ? "This week ↑ " + Diagnosis.Bytes(week.Up) + "  ↓ " + Diagnosis.Bytes(week.Down) : "This week -"));
            int avgWeek = Usage17.AvgPing(week), avgToday = Usage17.AvgPing(today);
            grid.Children.Add(card("Average ping", big(avgToday >= 0 ? avgToday + " ms" : "-"), "Today · this week " + (avgWeek >= 0 ? avgWeek + " ms" : "-")));
            grid.Children.Add(card("Game pauses", big(week.Pauses.ToString()), "This week" + (week.Switches > 0 ? " · " + week.Switches + " low-ping switch" + (week.Switches == 1 ? "" : "es") : "")));
            UpdateHealth17();
            var sp2 = new StackPanel(); sp2.Children.Add(grid);
            sp2.Children.Add(Ui.Muted("Measured by this PC while Hallow VPN runs, kept on this PC only (the last 14 days). Pings are the live pings to the connected server.", 11.5));
            return sp2;
        }

        // ---- Details: everything the 1.6 card showed, and the leak test - one click away
        FrameworkElement DetailsArea()
        {
            var sp = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
            var leak = c.LeakState == null ? "Leak test: checking…" : c.LeakState == "ok" ? "No leaks found" : c.LeakState == "warn" ? "Leak test: mostly protected" : "Leak test: leaking";
            var head = new StackPanel { Orientation = Orientation.Horizontal };
            var chev = new Path { Data = Geometry.Parse(detailsOpen ? "M 0,0 L 5,5 L 10,0" : "M 0,0 L 5,5 L 0,10"), Stroke = Ui.R("TextSoft"), StrokeThickness = 1.6, Width = 10, Height = 10, Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
            head.Children.Add(chev);
            head.Children.Add(new TextBlock { Text = "Details", FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
            var summary = new TextBlock { Text = "   Public IP " + (c.IpLoading ? "checking…" : c.PublicIp ?? "-") + "  ·  " + leak, Foreground = c.LeakState == "fail" ? Ui.R("Red") : Ui.R("Muted"), FontSize = 12, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
            head.Children.Add(summary);
            var toggle = new Button { Style = Ui.S("Ghost"), Content = head, HorizontalAlignment = HorizontalAlignment.Left, Padding = new Thickness(10, 7, 12, 7), ToolTip = detailsOpen ? "Hide the details" : "Show the public IP check, tunnel, load, health and the leak test" };
            toggle.Click += (s, e) => { detailsOpen = !detailsOpen; BuildPage(); };
            sp.Children.Add(toggle);
            if (!detailsOpen) return sp;
            var g = new StackPanel();
            if (c.Current != null) { var sv = KV("Server", c.Current.Short, (c.Current.Country ?? "") + (c.Current.City != null ? " · " + c.Current.City : "")); sv.ToolTip = c.Current.Host; g.Children.Add(sv); }
            g.Children.Add(c.Proto == Controller.ProtoWg ? KV("Tunnel", "Fast", "the quickest choice; asks Windows on connect") : KV("Tunnel", "Compatible", "Windows' built-in VPN client"));
            clock2 = new TextBlock { FontFamily = Ui.Mono, FontSize = 12.5, Text = c.Since == null ? "-" : Fmt.Span(c.Now() - c.Since.Value) };
            g.Children.Add(KV("Connected for", clock2));
            g.Children.Add(KV("Public IP", c.IpLoading ? "checking…" : c.PublicIp ?? "-", (c.IpProtected == true ? "protected, " : "") + (c.IpCountry != null ? c.IpCountry + " · " : "") + "the VPN's own IP check, only while connected"));
            if (c.Current != null && c.Current.Load >= 0) g.Children.Add(KV("Load", Ui.Row(Ui.LoadBar(c.Current.Load, 80), Pad(Ui.Num("  " + c.Current.Load + "%", 12.5)))));
            if (c.Current != null && c.Current.Ping >= 0) g.Children.Add(KV("Ping", Fmt.Ms(c.Current.Ping), "measured by this PC before connecting"));
            g.Children.Add(HealthRows());
            var btns = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
            btns.Children.Add(Ui.Ghost("Check my IP again", () => c.FetchIp()));
            if (c.CurrentTarget == null || c.CurrentTarget.Kind != "p2p") btns.Children.Add(Ui.Ghost("Best for torrents", () => Act(c.Connect(new Target { Kind = "p2p" }, true))));
            btns.Children.Add(Ui.Ghost("Pick a server", () => Show("servers")));
            g.Children.Add(btns);
            var card = Ui.Card(g, 18); card.Margin = new Thickness(0, 6, 0, 0);
            sp.Children.Add(card);
            LeakCard(sp);
            return sp;
        }
    }
}
