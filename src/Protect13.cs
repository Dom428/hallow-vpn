// Hallow VPN 1.3 - Threat protection without a driver. NordVPN's own app does its Threat Protection inside the app (with kernel
// drivers - mshield / travis); Nord's DNS servers (103.86.96.100 / 103.86.99.100) don't filter anything. Hallow VPN instead points
// the VPN connection's DNS at a FILTERING DNS service while you're connected:
//   * AdGuard DNS (94.140.14.14 / 94.140.15.15) - ads, trackers and malware / phishing sites ("independent filter"; 1.5: Recommended)
//   * Quad9 (9.9.9.9 / 149.112.112.112) - malware and phishing sites only
// Lookups still travel inside the VPN tunnel (your internet provider sees nothing; the DNS service sees the VPN server's address,
// not yours). Off = Nord's DNS, as before. The same two addresses go into IKEv2's phonebook entry (Pbk.Expected - applied when the
// profile is checked after connecting, so a change takes effect at the next connect) and NordLynx's WireGuard config. The kill
// switch is unchanged: it only limits DNS on your normal adapters, never inside the tunnel. "Only these apps" split mode keeps the
// server's DNS (there the VPN isn't your DNS path at all).
// 1.5: the choices show no service names or addresses - those are under a quiet "Details" line (and in Settings > About). Saved
// choices from 1.3 / 1.4 ("adguard", "quad9", none = off) mean exactly what they did and new installs still start Off. (A "nord" choice
// was tried and dropped before release: Nord's Threat Protection Lite is a switch inside Nord's apps, not a public filtering resolver -
// 103.86.96.96 / 103.86.99.99 answered blocked domains normally. Any unknown saved id, "nord" included, reads as off.)
// 1.6: three more choices. "Malware only" gets a quiet sub-choice of service - Quad9 (as before, saved "quad9") or Cloudflare for
// Families (1.1.1.2 / 1.0.0.2, saved "cloudflare"); the family filter (AdGuard DNS Family, 94.140.14.15 / 94.140.15.16, saved
// "adguard-family") adds adult sites to what the independent filter blocks; and Custom (saved "custom") uses one or two IPv4 addresses
// you type - your own NextDNS / Control D profile or any resolver - checked strictly (DnsAddr, Protect16.cs) and testable with one
// lookup that runs only when you click "Test it".
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace HallowVPN
{
    public class DnsFilter
    {
        public string Id, Name, Blocks, Dns1, Dns2, Who;
        public string Short;         // 1.5: the choice's short name in Details and the status line
        public string Service;       // 1.5: the service's own name - only in Details and Settings > About
        public string More;          // 1.5: an extra line in Details (or null)
        public bool Recommended;     // 1.5: the "Recommended" pill
    }

    public static class DnsFilters
    {
        public static readonly List<DnsFilter> All = new List<DnsFilter>
        {
            // 1.4.1: Name / Blocks are what the page shows (no provider names - those are under Details and Settings > About); Who is for the log
            new DnsFilter { Id = "", Name = "Off", Short = "Off", Blocks = "Nothing is blocked. Lookups go to the VPN's own DNS servers, as before.", Dns1 = Pbk.NordDns1, Dns2 = Pbk.NordDns2, Who = "NordVPN", Service = "NordVPN's DNS (no filter)" },
            new DnsFilter { Id = "adguard", Name = "Ads, trackers and malware - independent filter", Short = "Independent filter", Blocks = "Blocks ad and tracker domains and known malware and phishing sites, in every app (games, launchers, browsers). A separate filtering service answers the lookups - it sees the VPN server's address, not yours.", Dns1 = "94.140.14.14", Dns2 = "94.140.15.15", Who = "AdGuard", Service = "AdGuard DNS", More = "Lookups go to AdGuard DNS, a no-log filtering service, instead of the VPN's own DNS.", Recommended = true },
            new DnsFilter { Id = "quad9", Name = "Malware only", Short = "Malware only", Blocks = "Blocks known malware and phishing sites. Ads aren't touched - fewest surprises.", Dns1 = "9.9.9.9", Dns2 = "149.112.112.112", Who = "Quad9", Service = "Quad9" },
            // 1.6: malware only through Cloudflare instead (a quiet sub-choice inside the "Malware only" card), and the family filter
            new DnsFilter { Id = "cloudflare", Name = "Malware only", Short = "Malware only", Blocks = "Blocks known malware and phishing sites. Ads aren't touched - fewest surprises.", Dns1 = "1.1.1.2", Dns2 = "1.0.0.2", Who = "Cloudflare", Service = "Cloudflare for Families (malware)", More = "Cloudflare is often the faster of the two for games." },
            new DnsFilter { Id = "adguard-family", Name = "Ads, trackers, malware and adult sites - family filter", Short = "Family filter", Blocks = "Everything the independent filter blocks, plus adult sites - for a shared or family PC.", Dns1 = "94.140.14.15", Dns2 = "94.140.15.16", Who = "AdGuard Family", Service = "AdGuard DNS Family", More = "AdGuard says it also turns on safe search in search engines and restricted mode on YouTube." },
        };
        // 1.6: "Custom" - your own DNS service (a NextDNS / Control D profile or any resolver). Its addresses are settings (DnsCustom1 / 2,
        // checked by DnsAddr), read through CustomOf (set by the controller). Without a valid first address it reads as off - never a
        // half-set DNS. One address only: Dns2 is null (the phonebook gets 0.0.0.0, Windows' "none"; NordLynx lists just the one).
        public const string CustomId = "custom";
        public static Func<string[]> CustomOf = () => null;
        public static DnsFilter Custom()
        {
            var a = CustomOf() ?? new string[0]; string d1, d2 = null;
            if (a.Length < 1 || DnsAddr.Check(a[0], out d1) != null) return null;
            if (a.Length < 2 || DnsAddr.Check(a[1], out d2) != null || d2 == d1) d2 = null;
            return new DnsFilter { Id = CustomId, Name = "Custom", Short = "Custom", Blocks = "Your own DNS service - a NextDNS or Control D profile, or any resolver you trust.", Dns1 = d1, Dns2 = d2, Who = "your own DNS service", Service = "Your own DNS service" };
        }
        public static DnsFilter Get(string id) { if (id == CustomId) return Custom() ?? All[0]; return All.FirstOrDefault(f => f.Id == (id ?? "")) ?? All[0]; }
        // 1.6: the two services behind the one "Malware only" card
        public static bool IsMalware(string id) { var f = Get(id).Id; return f == "quad9" || f == "cloudflare"; }
        public static bool IsOn(string id) { return Get(id).Id != ""; }
        // status.json: "off", "adguard", "quad9" (1.6: also "cloudflare", "adguard-family", "custom" - never the custom addresses). An
        // unknown saved id, or "custom" without a valid address, reads as off, as in 1.3
        public static string StatusValue(string id) { var f = Get(id); return f.Id == "" ? "off" : f.Id; }
    }
}

namespace HallowVPN
{
    public partial class Controller
    {
        // 1.3: pick the DNS filter; the IKEv2 profile is updated now (it takes effect at the next connect), NordLynx at its next connect
        public bool DnsPending;   // changed while connected: the connection still uses the old DNS until it reconnects
        public string SetDnsFilter(string id) { return ApplyDns(id, DnsFilters.Get(S.DnsFilter)); }
        // 1.6: "changed" also means new addresses for the same choice (Custom with other addresses); before = the filter in use until now
        string ApplyDns(string id, DnsFilter before)
        {
            var f = DnsFilters.Get(id); bool changed = f.Id != before.Id || f.Dns1 != before.Dns1 || f.Dns2 != before.Dns2;
            S.DnsFilter = f.Id == "" ? null : f.Id; S.Save(); if (changed && Phase == Phase.On) DnsPending = true;
            if (!SnapMode) try { ProtectDns(); } catch (Exception ex) { Log("threat protection: " + ex.Message); }
            Log("threat protection: " + (f.Id == "" ? "off" : f.Id)); Fire();
            return !changed ? null : (Phase == Phase.On ? "Saved - it starts at the next connect. Reconnect now to use it straight away." : null);
        }
    }
}

namespace HallowVPN
{
    public partial class MainWindow
    {
        public bool ThreatDetails;   // 1.5: the quiet "Details" line is open

        FrameworkElement ThreatPage()
        {
            var sp = PageBody("Threat protection", "Block ads, trackers and malware sites for every app - while you're connected, with no driver.");
            var cur = DnsFilters.Get(c.S.DnsFilter);
            sp.Children.Add(Ui.Note("Hallow VPN does this with a filtering DNS service: a blocked site simply doesn't resolve. Nothing is installed and no admin is needed.", "Lilac", "LilacBg"));
            Action<string> pick = id =>
            {
                var r = c.SetDnsFilter(id); var now = DnsFilters.Get(c.S.DnsFilter);
                if (now.Id != DnsFilters.CustomId) { CustomOpen = false; CustomText1 = CustomText2 = CustomErr1 = CustomErr2 = CustomTestText = null; }
                BuildPage();
                Say(r ?? (now.Id == "" ? "Threat protection is off - the VPN's own DNS again." : "Threat protection is on (" + now.Short.ToLowerInvariant() + ") - it's used every time you connect."));
            };
            // 1.6: five cards - off, the independent filter (still the one Recommended), the family filter, malware only (two services
            // inside it) and custom. The page names no service except in the malware card's quiet sub-choice, Details and About.
            foreach (var id in ThreatCards)
            {
                var f = DnsFilters.Get(id); var iid = id;
                if (id == "quad9")
                {
                    // one card for both malware-only services; clicking it keeps the service already chosen (Quad9 when coming from elsewhere)
                    bool on = DnsFilters.IsMalware(cur.Id), cf = cur.Id == "cloudflare";
                    var svc = new WrapPanel { Margin = new Thickness(24, 6, 0, 0) };
                    var lab = Ui.Muted("Service", 11.5); lab.VerticalAlignment = VerticalAlignment.Center; lab.Margin = new Thickness(0, 0, 8, 6); svc.Children.Add(lab);
                    svc.Children.Add(MiniChip("Quad9", on && !cf, () => pick("quad9")));
                    svc.Children.Add(MiniChip("Cloudflare", on && cf, () => pick("cloudflare")));
                    sp.Children.Add(Choice(f.Name, f.Blocks, on, () => pick(DnsFilters.IsMalware(c.S.DnsFilter) ? c.S.DnsFilter : "quad9"), null, null, svc));
                    continue;
                }
                if (id == DnsFilters.CustomId)
                {
                    bool on = cur.Id == DnsFilters.CustomId;
                    sp.Children.Add(Choice("Custom", "Your own DNS service - a NextDNS or Control D profile, or any resolver you trust.", on, () =>
                    {
                        // a saved address: use it straight away; none yet: open the boxes (Custom is only chosen once an address is in)
                        CustomOpen = true;
                        if (DnsFilters.Custom() != null) pick(DnsFilters.CustomId);
                        else { BuildPage(); Say("Type your DNS service's address, then click Use these."); }
                    }));
                    if (on || CustomOpen) sp.Children.Add(CustomForm());
                    continue;
                }
                sp.Children.Add(Choice(f.Name, f.Blocks, cur.Id == f.Id, () => pick(iid), null, f.Recommended ? "Recommended" : null));
            }
            // 1.5: two filters at once only get in each other's way (Hallow VPN never reads the other app's settings, so it just says so)
            var two = Ui.Muted("If you turn on Threat Protection in NordVPN's own app, set this to Off so two filters don't overlap.", 11.5); two.Margin = new Thickness(2, 2, 0, 4); sp.Children.Add(two);
            // 1.5: the services and addresses behind each choice, out of the way
            var more = Ui.Ghost(ThreatDetails ? "Hide details" : "Details", () => { ThreatDetails = !ThreatDetails; BuildPage(); }, "Which service and addresses each choice uses");
            more.HorizontalAlignment = HorizontalAlignment.Left; more.Margin = new Thickness(-6, 0, 0, 4); sp.Children.Add(more);
            if (ThreatDetails)
            {
                var det = new StackPanel { Margin = new Thickness(2, 0, 0, 6) };
                foreach (var l in ThreatDetailLines(DnsFilters.Custom())) det.Children.Add(Ui.Muted(l, 11.5, 2));
                sp.Children.Add(det);
            }
            if (c.Phase == Phase.On && c.DnsPending)
            {
                sp.Children.Add(Ui.Note("The connection still uses the DNS it started with. Reconnect to switch to the new setting.", "Amber", "AmberBg"));
                sp.Children.Add(Wrap(Ui.Btn("Reconnect now", () => Act(c.Connect(c.CurrentTarget ?? Target.Parse(c.S.LastTarget), false)), true)));
            }
            if (c.S.SplitMode == Split.Only)
                sp.Children.Add(Ui.Note("Split tunnel is set to \"Only these go through the VPN\", so Windows doesn't use the VPN for lookups and nothing is filtered. Pick \"Everything through the VPN\" on the Split tunnel page to use it.", "Amber", "AmberBg"));
            sp.Children.Add(Section("Good to know"));
            sp.Children.Add(Bullets(new[] {
                "Lookups still go inside the VPN tunnel: your internet provider sees nothing, and the filtering service sees the VPN server's address, not yours.",
                "It works only while Hallow VPN is connected. Disconnected, Windows uses your normal network's DNS.",
                "If a site or game login breaks, switch this off for a moment to check - a filter can block something it shouldn't.",
                "Custom uses exactly the address you type: if that service stops answering, websites and games won't load while you're connected. Test it first, and pick another choice (or Off) if it fails.",
                "The leak test still checks that every lookup goes through the VPN.",
                "Hallow Browser's Shield blocks inside web pages too; this covers every other app.",
            }));
            return Scroll(sp);
        }
    }
}
