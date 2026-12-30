// Hallow VPN 1.7.1 - the Connection page uses the whole window. The world map keeps its 2.5 : 1 shape (the whole world, never
// cropped) and fills the width it gets, centred; the status (Protected / Connect) and a Locations list sit BESIDE it on a wide
// window and UNDER it on a narrow one. The map is as tall as the window allows: at the smallest window the status and the big button
// stay on screen without scrolling; maximized, the map grows with the window and the list grows with it. Layout171 holds the rules
// (pure numbers, unit-tested); HeroPanel171 applies them whenever the window changes size.
// On the map a click / tap on a country's dot picks it (the list follows) and its name shows on hover; a double-click connects -
// exactly what a double-click (or Enter) on that country in the Locations list does. Keyboard users keep the list.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace HallowVPN
{
    public struct HeroLayout
    {
        public bool Wide;
        public Rect Map, Status, List;
        public double Height;
    }

    public static class Layout171
    {
        public const double Aspect = 360 / MapViewBox.Span;   // 2.5 : 1 - the map's shape at every size
        public const double Margin = 32;                       // the page's left and right margins
        public const double MaxContent = 1760;                 // wider than this (ultra-wide screens) the page stays centred
        public const double WideMin = 1040;                    // from this content width the status and the list sit beside the map
        public const double Gap = 16;
        public const double Side = 344, SideBig = 384, BigFrom = 1500;   // the side column (a bit wider on big windows)
        public const double MinListWide = 236;                 // the Locations list beside the map: at least ~4 rows
        public const double NarrowList = 264;                  // the Locations list under the map
        public const double MinMap = 180;                      // the map never gets shorter than this
        public const double ReserveWide = 110;                 // the search box and the page's top margin above the map
        public const double ReserveNarrow = 100;               // ... and in the narrow layout the status under the map stays on screen too

        // the page column for a window content width: the margins taken off, at most MaxContent
        public static double Content(double width) { return Math.Max(0, Math.Min(MaxContent, width - 2 * Margin)); }
        public static bool IsWide(double content) { return content >= WideMin; }
        public static double SideFor(double content) { return content >= BigFrom ? SideBig : Side; }

        // where the map, the status and the list go in a column `width` wide; viewH = the visible page height (<= 0: unknown),
        // statusH = the status panel's natural height at its width (SideFor(width) when wide, the whole width when narrow)
        public static HeroLayout For(double width, double viewH, double statusH)
        {
            var l = new HeroLayout { Wide = IsWide(width) };
            double cap = viewH > 0 ? viewH : double.PositiveInfinity;
            if (l.Wide)
            {
                double side = SideFor(width), mapW = Math.Max(0, width - side - Gap);
                double minH = statusH + Gap + MinListWide;            // the side column needs this much
                double maxH = Math.Max(minH, cap - ReserveWide);       // the map card fits the visible page
                double h = Math.Max(minH, Math.Min(mapW / Aspect, maxH));
                l.Map = new Rect(0, 0, mapW, h);
                l.Status = new Rect(mapW + Gap, 0, side, statusH);
                l.List = new Rect(mapW + Gap, statusH + Gap, side, h - statusH - Gap);
                l.Height = h;
            }
            else
            {
                double maxH = Math.Max(MinMap, cap - ReserveNarrow - statusH);   // the status (and its big button) stays visible
                double h = Math.Max(MinMap, Math.Min(width / Aspect, maxH));
                l.Map = new Rect(0, 0, width, h);
                l.Status = new Rect(0, h + Gap, width, statusH);
                l.List = new Rect(0, h + Gap + statusH + Gap, width, NarrowList);
                l.Height = l.List.Bottom;
            }
            return l;
        }
        // the world inside the map card: fitted with its shape kept, centred (what MapView draws at zoom 1)
        public static Rect World(Rect card)
        {
            double w = Math.Min(card.Width, card.Height * Aspect), h = w / Aspect;
            return new Rect(card.X + (card.Width - w) / 2, card.Y + (card.Height - h) / 2, w, h);
        }
    }

    // the map card, the status panel and the Locations list, placed by Layout171 at every size
    public class HeroPanel171 : Panel
    {
        public Func<double> ViewHeight;      // the visible height of the page (the scroll area)
        public Action<bool> Mode;            // tells the status panel which shape to take (true = wide)
        bool? wide;
        public HeroLayout Last;

        protected override Size MeasureOverride(Size avail)
        {
            double w = double.IsInfinity(avail.Width) ? 1100 : avail.Width;
            bool wd = Layout171.IsWide(w);
            if (wide != wd) { wide = wd; if (Mode != null) Mode(wd); }
            var kids = InternalChildren; if (kids.Count < 3) return new Size(w, 0);
            kids[1].Measure(new Size(wd ? Layout171.SideFor(w) : w, double.PositiveInfinity));
            var l = Layout171.For(w, ViewHeight != null ? ViewHeight() : 0, kids[1].DesiredSize.Height);
            kids[0].Measure(l.Map.Size); kids[2].Measure(l.List.Size);
            Last = l;
            return new Size(w, l.Height);
        }
        protected override Size ArrangeOverride(Size size)
        {
            var kids = InternalChildren; if (kids.Count < 3) return size;
            var l = Last;
            kids[0].Arrange(l.Map); kids[1].Arrange(l.Status); kids[2].Arrange(l.List);
            return new Size(size.Width, l.Height);
        }
    }

    public partial class MainWindow
    {
        string mapSel;                                     // the country picked on the map or in the list (kept while the app runs)
        Dictionary<string, Button> locRows; Button locGo; HeroPanel171 hero; ScrollViewer locScroll; DateTime countriesAsked = DateTime.MinValue;   // asked at most once a minute, never in a loop
        public string SnapPick { set { mapSel = value; } }
        internal MapView HeroMap { get { return heroMap; } }          // (tests)
        internal HeroPanel171 HeroPanel { get { return hero; } }
        internal string Picked { get { return mapSel; } }
        internal Button LocationsGo { get { return locGo; } }
        internal Dictionary<string, Button> LocationRows { get { return locRows; } }

        // ---- the map card: the map, fitted and centred, and a small legend
        FrameworkElement MapCard171(string serverCode, Point? at, string state)
        {
            var grid = new Grid();
            if (heroMap == null) heroMap = new MapView { Still = Snap.On };
            var oldParent = heroMap.Parent as Panel; if (oldParent != null) oldParent.Children.Remove(heroMap);
            grid.Children.Add(heroMap);
            var spots = c.Book.Countries.Select(x => { var p = Places.Of(x.Code); return p == null ? null : new MapSpot { Code = x.Code.ToUpperInvariant(), Name = x.Name, Lon = p.Value.X, Lat = p.Value.Y }; }).Where(x => x != null).ToList();
            if (spots.Count == 0)
                spots = c.Book.AllCached().Select(s => new { s.Code, s.Country }).Concat(c.S.Favourites.Select(f => new { f.Code, f.Country })).Where(x => x.Code != null).GroupBy(x => x.Code.ToUpperInvariant())
                    .Select(g => { var p = Places.Of(g.Key); return p == null ? null : new MapSpot { Code = g.Key, Name = g.Select(x => x.Country).FirstOrDefault(n => n != null) ?? g.Key, Lon = p.Value.X, Lat = p.Value.Y }; }).Where(x => x != null).ToList();
            var home = Places.Of(Places.HomeCountry());
            heroMap.HomeCode = home != null ? Places.HomeCountry() : null;
            heroMap.Set(spots, home, at, state, !Snap.On);
            heroMap.ServerCode = serverCode != null ? serverCode.ToUpperInvariant() : null;
            heroMap.Selected = mapSel;
            heroMap.PulseOn(at != null && state != "off" && c.Game == null);
            heroMap.ToolTip = null;
            heroMap.OnPick = code => PickPlace(code, false);
            heroMap.OnOpen = code => OpenPlace(code);
            // the legend (bottom left): what the ring and the dots are, and that they can be clicked
            var lg = new StackPanel { Orientation = Orientation.Horizontal };
            if (home != null)
            {
                lg.Children.Add(new Ellipse { Width = 9, Height = 9, Stroke = Ui.R("TextSoft"), StrokeThickness = 1.5, Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center });
                lg.Children.Add(new TextBlock { Text = "Your country (Windows' region setting)", FontSize = 11, Foreground = Ui.R("Muted"), Margin = new Thickness(0, 0, 14, 0), VerticalAlignment = VerticalAlignment.Center });
            }
            lg.Children.Add(new Ellipse { Width = 6, Height = 6, Fill = Ui.R("MapDot"), Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center });
            lg.Children.Add(new TextBlock { Text = "Servers · click to pick, double-click to connect", FontSize = 11, Foreground = Ui.R("Muted"), VerticalAlignment = VerticalAlignment.Center });
            var bg = ((SolidColorBrush)Ui.R("MapBg")).Color;
            var legend = new Border { Child = lg, Background = new SolidColorBrush(Color.FromArgb(200, bg.R, bg.G, bg.B)), CornerRadius = new CornerRadius(12), Padding = new Thickness(10, 5, 10, 6), Margin = new Thickness(12),
                HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom, IsHitTestVisible = false };
            grid.Children.Add(legend);
            var card = new Border { Child = grid, CornerRadius = new CornerRadius(18), Background = Ui.R("MapBg") };
            grid.SizeChanged += (s, e) => grid.Clip = new RectangleGeometry(new Rect(0, 0, grid.ActualWidth, grid.ActualHeight), 18, 18);
            return card;
        }

        // ---- Locations: every country Hallow VPN knows. Click (or Space) picks it, double-click or Enter connects.
        FrameworkElement LocationsCard171(bool can)
        {
            locRows = new Dictionary<string, Button>(StringComparer.OrdinalIgnoreCase);
            var dock = new DockPanel();
            var head = new DockPanel { Margin = new Thickness(4, 0, 4, 8) };
            var count = Ui.Muted(c.Book.Countries.Count > 0 ? c.Book.Countries.Count + " countries" : "", 11.5); count.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(count, Dock.Right); head.Children.Add(count);
            head.Children.Add(Ui.Caps("Locations", 11));
            DockPanel.SetDock(head, Dock.Top); dock.Children.Add(head);
            locGo = Ui.Btn("Pick a location", () => { if (mapSel != null) OpenPlace(mapSel); }); locGo.Margin = new Thickness(0, 8, 0, 0); locGo.HorizontalAlignment = HorizontalAlignment.Stretch; locGo.IsEnabled = false;
            DockPanel.SetDock(locGo, Dock.Bottom); dock.Children.Add(locGo);
            var rows = new StackPanel();
            KeyboardNavigation.SetDirectionalNavigation(rows, KeyboardNavigationMode.Contained);   // arrow keys move through the list
            string here = c.Phase == Phase.On && c.Current != null ? c.Current.Code : null;
            foreach (var co in c.Book.Countries.OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase))
            {
                var code = co.Code.ToUpperInvariant();
                var g = new DockPanel();
                var flag = Ui.RoundFlag(code, 20); flag.Margin = new Thickness(0, 0, 10, 0); DockPanel.SetDock(flag, Dock.Left); g.Children.Add(flag);
                bool on = here != null && string.Equals(here, code, StringComparison.OrdinalIgnoreCase);
                var right = new TextBlock { Text = on ? "Connected" : co.Servers > 0 ? co.Servers + " servers" : "", FontSize = 11.5, Foreground = on ? Ui.R("Green") : Ui.R("Muted"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
                DockPanel.SetDock(right, Dock.Right); g.Children.Add(right);
                g.Children.Add(new TextBlock { Text = co.Name, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });
                var b = new Button { Style = Ui.S("Nav"), Content = g, Padding = new Thickness(10, 6, 10, 6), HorizontalContentAlignment = HorizontalAlignment.Stretch, Tag = string.Equals(mapSel, code, StringComparison.OrdinalIgnoreCase) ? "on" : null,
                    ToolTip = co.Name + " - double-click or Enter to connect" };
                b.Click += (s, e) => PickPlace(code, true);
                b.MouseDoubleClick += (s, e) => { e.Handled = true; OpenPlace(code); };
                b.PreviewKeyDown += (s, e) => { if (e.Key == Key.Enter) { e.Handled = true; OpenPlace(code); } };
                b.GotKeyboardFocus += (s, e) => { if (InputManager.Current.MostRecentInputDevice is KeyboardDevice) PickPlace(code, true); };
                locRows[code] = b; rows.Children.Add(b);
            }
            if (c.Book.Countries.Count == 0) { rows.Children.Add(Ui.Muted("Getting the country list…", 12)); if (DateTime.Now - countriesAsked > TimeSpan.FromMinutes(1)) { countriesAsked = DateTime.Now; LoadCountries(); } }
            var sv = new ScrollViewer { Content = rows, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
            dock.Children.Add(sv); locScroll = sv;
            bool first = true; sv.SizeChanged += (s, e) => { if (first) { first = false; ScrollToPick171(); } };   // the picked country in view
            var card = Ui.Card(dock, 12);
            UpdatePick171();
            return card;
        }

        // pick a country: the list and the map follow each other (no page rebuild - the list keeps its place)
        void PickPlace(string code, bool fromList)
        {
            mapSel = code;
            if (heroMap != null) { heroMap.Selected = code; heroMap.InvalidateVisual(); }
            UpdatePick171();
            if (!fromList) ScrollToPick171();
        }
        // only the list scrolls (BringIntoView could also move the page)
        void ScrollToPick171()
        {
            Button row; if (locScroll == null || locRows == null || mapSel == null || !locRows.TryGetValue(mapSel, out row)) return;
            var panel = locScroll.Content as Visual; if (panel == null || !row.IsDescendantOf(panel)) return;
            try
            {
                double y = row.TransformToAncestor(panel).Transform(new Point(0, 0)).Y, vh = locScroll.ActualHeight;
                if (vh <= 0) return;
                if (y < locScroll.VerticalOffset || y + row.ActualHeight > locScroll.VerticalOffset + vh) locScroll.ScrollToVerticalOffset(Math.Max(0, y - (vh - row.ActualHeight) / 2));
            }
            catch (InvalidOperationException) { }
        }
        void UpdatePick171()
        {
            if (locRows != null) foreach (var kv in locRows) kv.Value.Tag = string.Equals(kv.Key, mapSel, StringComparison.OrdinalIgnoreCase) ? "on" : null;
            if (locGo == null) return;
            var co = mapSel == null ? null : c.Book.Countries.FirstOrDefault(x => string.Equals(x.Code, mapSel, StringComparison.OrdinalIgnoreCase));
            locGo.Content = co != null ? "Connect to " + co.Name : "Pick a location";
            locGo.IsEnabled = co != null;
        }
        // connect to a country - the map's double-click, the list's double-click / Enter and the button under the list all come here
        void OpenPlace(string code)
        {
            if (code == null) return;
            PickPlace(code, false);
            bool can = (c.HasAccount || (c.ProtoFor(false) == Controller.ProtoWg && c.NordLynxReady)) && c.Home.Current == null;
            if (!can || c.Phase == Phase.Connecting || c.Phase == Phase.Disconnecting)   // the same checks as Search and the Servers page
            { Say(c.Home.Current != null ? "Home mode is on - stop it on the Home page first." : !can ? "Add your VPN account first (Account page)." : "Hallow VPN is busy - wait a moment."); return; }
            if (c.Phase == Phase.On && c.Current != null && string.Equals(c.Current.Code, code, StringComparison.OrdinalIgnoreCase) && c.CurrentTarget != null && c.CurrentTarget.Kind == "country")
            { Say("You're already connected to " + (c.Current.Country ?? code) + "."); return; }
            Act(c.Connect(Target.Parse("country:" + code), true));
        }
    }
}
