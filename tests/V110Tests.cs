// Hallow VPN 1.10 tests: the Graphite look - every page is an icon in the bar on the left and the whole bar fits the smallest window;
// 1.10 counts as newer than 1.9. The page is a snap-mode controller (every fake) - nothing is connected or changed.
using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Markup;

namespace HallowVPN.Tests
{
    static class V110Tests
    {
        public static void Run(Action<bool, string> ok)
        {
            Func<string, GhRelease> rel = t => new GhRelease { Tag = t, Assets = new[] { new GhAsset { Name = "HallowVPN.zip" } } };
            ok(rel("v1.10").Version > rel("v1.9").Version && Updater.Ver(rel("v1.10").Version) == "1.10" && Updater.Ver(new Version(1, 10, 0, 0)) == "1.10", "1.10 update: 1.10 comes after 1.9, and is written 1.10");
            ok(!Updater.IsNewer(rel("v1.9")) && !Updater.IsNewer(rel("v1.10")) && Updater.IsNewer(rel("v1.11")) && Updater.IsNewer(rel("v2.0")), "1.10 update: this version offers neither 1.9 nor itself, but 1.11 and 2.0");

            var app = Application.Current ?? new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            foreach (var light in new[] { false, true })
            {
                var x = Program.ThemeXaml(light, "#F07820").Replace("assembly=HallowVPN", "assembly=" + typeof(V110Tests).Assembly.GetName().Name);
                app.Resources.MergedDictionaries.Clear(); app.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Parse(x));
                var c = new Controller(true, true); c.SnapSetup(true); var how = light ? " (light)" : " (dark)";
                var w = new MainWindow(c); var root = (FrameworkElement)w.Content;
                double ww = w.MinWidth - 16, hh = w.MinHeight - 40;   // the smallest window, less its frame and title bar
                root.Measure(new Size(ww, hh)); root.Arrange(new Rect(0, 0, ww, hh)); root.UpdateLayout();
                var rail = ((DockPanel)root).Children.OfType<Rail>().Single();
                var all = rail.Pages.Children.OfType<RailButton>().Concat(rail.End.Children.OfType<RailButton>()).ToList();
                ok(MainWindow.Pages.Where(p => p[0] != "setup").All(p => all.Count(b => (string)b.Content == p[1]) == 1), "1.10 bar: every page has one button (the first-run setup is in More)" + how);
                ok(all.All(b => b.Icon != null && b.ToolTip != null && AutomationProperties.GetName(b) == (string)b.Content), "1.10 bar: every button has an icon, a tooltip and a name for screen readers" + how);
                var ys = all.Select(b => b.TransformToAncestor(root).Transform(new Point(0, 0)).Y).ToList();
                ok(all.Select((b, i) => new { b, y = ys[i], i }).All(a => a.b.ActualHeight >= 34 && a.y >= 0 && a.y + a.b.ActualHeight <= (a.i + 1 < ys.Count ? ys[a.i + 1] : hh)), "1.10 bar: all of them fit the smallest window without overlapping" + how);
                w.Show("fix"); ok((string)all.Single(b => b.IsChecked == true).Content == "Fix my connection", "1.10 bar: only the open page is marked" + how);
                w.Show("settings"); ok((string)all.Single(b => b.IsChecked == true).Content == "Settings", "1.10 bar: Settings is marked while it's open" + how);
                w.Show("setup"); ok((string)all.Single(b => b.IsChecked == true).Content == "More", "1.10 bar: More is marked while the first-run setup is open" + how);
            }
        }
    }
}
