// Hallow VPN 1.5 tests: Threat protection's tidier page - the independent filter (AdGuard DNS) is the one Recommended choice, the
// choices show no service names or addresses (Details and Settings > About do), status.json's values are unchanged, and settings:
// 1.3 / 1.4 files keep their choice, a new install starts Off as in 1.4, an unreadable file is off and a stray "nord" reads as off.
// Pure or in the test folder only - a snap-mode controller with every fake; nothing is dialled, no adapter or DNS is changed.
using System;
using System.IO;
using System.Linq;

namespace HallowVPN.Tests
{
    public static class V15
    {
        public static void All(Action<bool, string> ok, string dir, string fx)
        {
            var keep = Pbk.FilterOf;
            try
            {
                // ---- the choices
                ok(DnsFilters.All.Select(f => f.Id).Take(3).SequenceEqual(new[] { "", "adguard", "quad9" }) && !DnsFilters.All.Any(f => f.Id == "nord"), "1.5: three choices - off, independent filter, malware only (1.3's ids unchanged, no \"nord\"; 1.6 adds more after them)");
                var ag = DnsFilters.Get("adguard");
                ok(ag.Recommended && DnsFilters.All.Count(f => f.Recommended) == 1 && ag.Name == "Ads, trackers and malware - independent filter", "1.5: the independent filter is the one Recommended choice");
                ok(ag.Dns1 == "94.140.14.14" && ag.Dns2 == "94.140.15.15" && DnsFilters.Get("quad9").Dns1 == "9.9.9.9" && DnsFilters.Get(null).Dns1 == Pbk.NordDns1, "1.5: every choice keeps its 1.3 addresses");
                ok(!DnsFilters.All.Any(f => f.Dns1 == "103.86.96.96" || f.Dns2 == "103.86.99.99"), "1.5: no Threat Protection Lite addresses (they don't filter)");
                var names = new[] { "NordVPN", "Nord ", "AdGuard", "Quad9" };
                ok(DnsFilters.All.All(f => !names.Any(x => (f.Name + " " + f.Blocks).Contains(x)) && !System.Text.RegularExpressions.Regex.IsMatch(f.Name + " " + f.Blocks, @"\d+\.\d+\.\d+")), "1.5: the on-screen choices name no service and show no address (those are under Details)");
                ok(DnsFilters.All.All(f => !string.IsNullOrEmpty(f.Short) && !string.IsNullOrEmpty(f.Service)), "1.5: every choice has a short name and a service for Details");
                ok(ag.More != null && ag.More.Contains("AdGuard DNS") && ag.More.Contains("no-log") && ag.More.Contains("instead of the VPN's own DNS"), "1.5: the independent filter's Details line says where lookups go");
                ok(MainWindow.PoweredBy.Any(l => l.Contains("AdGuard DNS") && l.Contains("Quad9")) && !MainWindow.PoweredBy.Any(l => l.Contains("Threat Protection Lite")), "1.5: Settings > About names AdGuard DNS and Quad9 (and not Threat Protection Lite)");

                // ---- a stray "nord" (1.5 never shipped it) is off everywhere
                Pbk.FilterOf = () => "nord";
                ok(!DnsFilters.IsOn("nord") && Pbk.Dns1 == "103.86.96.100" && Pbk.Dns2 == "103.86.99.100" && Pbk.Expected(Split.All)["IpDnsAddress"] == "103.86.96.100", "1.5: a saved \"nord\" reads as off - NordVPN's plain DNS in the profile");
                ok(DnsFilters.StatusValue(null) == "off" && DnsFilters.StatusValue("") == "off" && DnsFilters.StatusValue("adguard") == "adguard" && DnsFilters.StatusValue("quad9") == "quad9" && DnsFilters.StatusValue("nord") == "off" && DnsFilters.StatusValue("junk") == "off", "1.5: status.json dnsFilter stays off / adguard / quad9 (unknown or \"nord\" = off)");
                ok(KillSwitch.NordDns.SequenceEqual(new[] { "103.86.96.100", "103.86.99.100" }), "1.5: the kill switch rules are unchanged");

                // ---- settings: 1.3 / 1.4 files, new installs, unreadable files (the test folder's settings.json only)
                var file = Path.Combine(VpnSettings.Dir, "settings.json"); var before = File.Exists(file) ? File.ReadAllBytes(file) : null;
                ok(VpnSettings.Dir.StartsWith(dir, StringComparison.OrdinalIgnoreCase), "1.5: settings tests use the test folder only");
                try
                {
                    Directory.CreateDirectory(VpnSettings.Dir);
                    // what 1.4.2 wrote with threat protection off (DataContractJsonSerializer writes the null)
                    File.WriteAllText(file, "{\"AutoReconnect\":true,\"DnsFilter\":null,\"GameMode\":\"off\",\"LastTarget\":\"fastest\",\"Look\":\"follow\",\"Protocol\":\"auto\",\"SetupDone\":true,\"SplitMode\":\"all\",\"UseHallowAccent\":true,\"UseHallowIcon\":true}");
                    var s = VpnSettings.Load(); ok(s.DnsFilter == null && s.SetupDone, "1.5: a 1.4 settings file with threat protection off stays off (not switched)");
                    File.WriteAllText(file, "{\"AutoReconnect\":true,\"SetupDone\":true,\"SplitMode\":\"all\"}");
                    s = VpnSettings.Load(); ok(s.DnsFilter == null, "1.5: a 1.2 file without the DnsFilter key stays off");
                    File.WriteAllText(file, "{\"DnsFilter\":\"adguard\",\"SetupDone\":true}");
                    s = VpnSettings.Load(); ok(s.DnsFilter == "adguard" && DnsFilters.Get(s.DnsFilter).Dns1 == "94.140.14.14", "1.5: a saved \"adguard\" still means the same filter (now called the independent filter)");
                    File.WriteAllText(file, "{\"DnsFilter\":\"quad9\"}");
                    s = VpnSettings.Load(); ok(s.DnsFilter == "quad9" && DnsFilters.Get(s.DnsFilter).Dns1 == "9.9.9.9", "1.5: a saved \"quad9\" still means malware only");
                    File.WriteAllText(file, "{\"DnsFilter\":\"nord\"}");
                    s = VpnSettings.Load(); ok(!DnsFilters.IsOn(s.DnsFilter) && DnsFilters.Get(s.DnsFilter).Id == "", "1.5: a saved \"nord\" loads as off");
                    File.Delete(file);
                    s = VpnSettings.Load(); ok(s.DnsFilter == null, "1.5: a new install (no settings file) starts Off, as in 1.4");
                    File.WriteAllText(file, "{ not json");
                    s = VpnSettings.Load(); ok(s.DnsFilter == null, "1.5: an unreadable settings file falls back to off, as before");

                    // ---- a snap-mode controller (every fake, nothing real)
                    File.WriteAllText(file, "{\"DnsFilter\":\"quad9\"}");
                    var c = new Controller(true, true);
                    ok(c.S.DnsFilter == "quad9", "1.5: the controller keeps a 1.4 user's \"quad9\"");
                    ok(c.SetDnsFilter("adguard") == null && c.S.DnsFilter == "adguard" && VpnSettings.Load().DnsFilter == "adguard", "1.5: the recommended filter is picked and saved");
                    ok(c.SetDnsFilter("nord") == null && c.S.DnsFilter == null, "1.5: asking for \"nord\" sets Off (no such choice)");
                    ok(c.SetDnsFilter("") == null && c.S.DnsFilter == null && !File.ReadAllText(file).Contains("nord"), "1.5: Off is saved as before (no DnsFilter)");
                }
                finally
                {
                    try { if (before != null) File.WriteAllBytes(file, before); else if (File.Exists(file)) File.Delete(file); } catch { }
                }
            }
            finally { Pbk.FilterOf = keep; }
        }
    }
}
