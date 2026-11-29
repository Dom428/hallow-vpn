// Hallow VPN 1.6 tests: three more Threat protection choices - malware only through Cloudflare (a sub-choice of the one "Malware only"
// card), the family filter (AdGuard DNS Family) and Custom (your own resolver's IPv4 addresses, checked strictly), the "Test it" lookup
// (the fake probe only - no real lookup is ever sent), settings round trips and 1.5 files, and status.json's values (never the custom
// addresses). Pure or in the test folder only - snap-mode controllers with every fake; nothing is dialled, no adapter or DNS is changed.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace HallowVPN.Tests
{
    public static class V16
    {
        static Server Wg(string fx) { return Nord.ParseServers(File.ReadAllText(Path.Combine(fx, "recommendations-wireguard-real.json"))).First(s => s.WgKey != null); }

        public static void All(Action<bool, string> ok, string dir, string fx)
        {
            var keepF = Pbk.FilterOf; var keepC = DnsFilters.CustomOf;
            try
            {
                // ---- the new fixed choices
                ok(DnsFilters.All.Select(f => f.Id).SequenceEqual(new[] { "", "adguard", "quad9", "cloudflare", "adguard-family" }), "1.6: the fixed choices - 1.3's three, then cloudflare and adguard-family");
                var cf = DnsFilters.Get("cloudflare"); var fam = DnsFilters.Get("adguard-family"); var q9 = DnsFilters.Get("quad9");
                ok(cf.Dns1 == "1.1.1.2" && cf.Dns2 == "1.0.0.2" && cf.Name == "Malware only" && cf.Blocks == q9.Blocks, "1.6: Cloudflare is malware only - 1.1.1.2 and 1.0.0.2, the same card text as Quad9");
                ok(cf.More != null && cf.More.Contains("faster") && cf.More.Contains("games") && cf.Service.Contains("Cloudflare"), "1.6: Cloudflare's Details say it's often faster for games");
                ok(fam.Dns1 == "94.140.14.15" && fam.Dns2 == "94.140.15.16" && fam.Name == "Ads, trackers, malware and adult sites - family filter" && fam.Short == "Family filter", "1.6: the family filter - AdGuard DNS Family, 94.140.14.15 and 94.140.15.16");
                ok(!fam.Recommended && !cf.Recommended && DnsFilters.All.Count(f => f.Recommended) == 1 && DnsFilters.Get("adguard").Recommended, "1.6: the independent filter is still the one Recommended choice");
                ok(q9.Dns1 == "9.9.9.9" && q9.Dns2 == "149.112.112.112" && q9.Who == "Quad9" && DnsFilters.Get("adguard").Dns1 == "94.140.14.14", "1.6: quad9 and adguard mean exactly what they did");
                ok(DnsFilters.IsMalware("quad9") && DnsFilters.IsMalware("cloudflare") && !DnsFilters.IsMalware("adguard") && !DnsFilters.IsMalware(null) && !DnsFilters.IsMalware("custom"), "1.6: quad9 and cloudflare share the malware-only card");
                ok(MainWindow.ThreatCards.SequenceEqual(new[] { "", "adguard", "adguard-family", "quad9", "custom" }), "1.6: five cards - off, independent, family, malware only, custom");
                Pbk.FilterOf = () => "cloudflare";
                ok(Pbk.Expected(Split.All)["IpDnsAddress"] == "1.1.1.2" && Pbk.Expected(Split.All)["IpDns2Address"] == "1.0.0.2" && NordLynx.Conf(FakeData.WgPrivateKey, Wg(fx).WgKey, Wg(fx).Station).Contains("DNS = 1.1.1.2, 1.0.0.2\r\n"), "1.6 Cloudflare: the IKEv2 entry and NordLynx both use it");
                Pbk.FilterOf = () => "adguard-family";
                ok(Pbk.Dns1 == "94.140.14.15" && NordLynx.Conf(FakeData.WgPrivateKey, Wg(fx).WgKey, Wg(fx).Station).Contains("DNS = 94.140.14.15, 94.140.15.16\r\n"), "1.6 family filter: the IKEv2 entry and NordLynx both use it");
                ok(!Pbk.Expected(Split.Only).ContainsKey("IpDnsAddress"), "1.6: \"only these\" split mode still never sets DNS");

                // ---- Custom
                DnsFilters.CustomOf = () => null;
                ok(DnsFilters.Custom() == null && DnsFilters.Get("custom").Id == "" && !DnsFilters.IsOn("custom") && DnsFilters.StatusValue("custom") == "off", "1.6: Custom without an address reads as off");
                DnsFilters.CustomOf = () => new[] { "45.90.28.10", "45.90.30.10" };
                var cu = DnsFilters.Get("custom");
                ok(cu.Id == "custom" && cu.Dns1 == "45.90.28.10" && cu.Dns2 == "45.90.30.10" && DnsFilters.IsOn("custom") && DnsFilters.StatusValue("custom") == "custom", "1.6: Custom with two addresses");
                Pbk.FilterOf = () => "custom";
                ok(Pbk.Expected(Split.All)["IpDnsAddress"] == "45.90.28.10" && Pbk.Expected(Split.All)["IpDns2Address"] == "45.90.30.10" && NordLynx.Conf(FakeData.WgPrivateKey, Wg(fx).WgKey, Wg(fx).Station).Contains("DNS = 45.90.28.10, 45.90.30.10\r\n"), "1.6 Custom: the IKEv2 entry and NordLynx use the typed addresses");
                DnsFilters.CustomOf = () => new[] { "76.76.2.11", null };
                ok(Pbk.Dns1 == "76.76.2.11" && Pbk.Dns2 == null && Pbk.Expected(Split.All)["IpDns2Address"] == "0.0.0.0" && NordLynx.Conf(FakeData.WgPrivateKey, Wg(fx).WgKey, Wg(fx).Station).Contains("DNS = 76.76.2.11\r\n"), "1.6 Custom with one address: the phonebook's second is 0.0.0.0 (none), NordLynx lists just the one");
                DnsFilters.CustomOf = () => new[] { "76.76.2.11", "76.76.2.11" };
                ok(DnsFilters.Get("custom").Dns2 == null, "1.6 Custom: the same address twice counts once");
                DnsFilters.CustomOf = () => new[] { "192.168.1.2", "1.1.1.1" };
                ok(DnsFilters.Get("custom").Id == "" && Pbk.Dns1 == Pbk.NordDns1 && DnsFilters.StatusValue("custom") == "off", "1.6 Custom with a refused first address (hand-edited) is off - never a half-set DNS");
                DnsFilters.CustomOf = () => new[] { "45.90.28.10", "10.0.0.1" };
                ok(DnsFilters.Get("custom").Dns1 == "45.90.28.10" && DnsFilters.Get("custom").Dns2 == null, "1.6 Custom: a refused second address is left out");
                ok(DnsFilters.StatusValue("cloudflare") == "cloudflare" && DnsFilters.StatusValue("adguard-family") == "adguard-family" && DnsFilters.StatusValue("quad9") == "quad9" && DnsFilters.StatusValue("adguard") == "adguard" && DnsFilters.StatusValue(null) == "off" && DnsFilters.StatusValue("nord") == "off", "1.6: status.json dnsFilter values - off / adguard / quad9 / cloudflare / adguard-family / custom");

                // ---- the address check: good ones
                var good = new Dictionary<string, string> {
                    { "45.90.28.10", "45.90.28.10" }, { " 76.76.2.11 ", "76.76.2.11" }, { "1.1.1.1", "1.1.1.1" }, { "8.8.8.8", "8.8.8.8" }, { "9.9.9.9", "9.9.9.9" }, { "1.0.0.1", "1.0.0.1" },
                    { "223.255.255.254", "223.255.255.254" }, { "11.0.0.1", "11.0.0.1" }, { "126.255.255.255", "126.255.255.255" }, { "128.0.0.1", "128.0.0.1" },
                    { "172.15.255.255", "172.15.255.255" }, { "172.32.0.1", "172.32.0.1" }, { "192.169.0.1", "192.169.0.1" }, { "192.167.255.1", "192.167.255.1" },
                    { "100.63.255.255", "100.63.255.255" }, { "100.128.0.1", "100.128.0.1" }, { "169.253.1.1", "169.253.1.1" }, { "198.17.0.1", "198.17.0.1" }, { "198.20.0.1", "198.20.0.1" },
                    { "192.0.3.1", "192.0.3.1" }, { "203.0.114.1", "203.0.114.1" }, { "\t94.140.14.14\r\n", "94.140.14.14" }, { "2.2.2.0", "2.2.2.0" }, { "5.6.7.255", "5.6.7.255" } };
                foreach (var g in good) { string n; var e = DnsAddr.Check(g.Key, out n); ok(e == null && n == g.Value, "1.6 address check accepts \"" + g.Key.Trim() + "\""); }
                // bad ones, with the reason's key word
                var bad = new[] {
                    new[] { "", "Type" }, new[] { "   ", "Type" }, new[] { null, "Type" },
                    new[] { "0.0.0.0", "no address" }, new[] { "0.1.2.3", "starting with 0" }, new[] { "127.0.0.1", "loopback" }, new[] { "127.1.2.3", "loopback" },
                    new[] { "255.255.255.255", "broadcast" }, new[] { "224.0.0.1", "multicast" }, new[] { "239.255.255.250", "multicast" }, new[] { "240.0.0.1", "reserved" }, new[] { "250.1.2.3", "reserved" },
                    new[] { "10.0.0.1", "own network" }, new[] { "10.255.255.255", "own network" }, new[] { "172.16.0.1", "own network" }, new[] { "172.31.255.255", "own network" }, new[] { "192.168.1.1", "own network" }, new[] { "192.168.0.53", "around the VPN tunnel" },
                    new[] { "100.64.0.1", "Tailscale" }, new[] { "100.100.100.100", "Tailscale" }, new[] { "100.127.255.255", "Tailscale" }, new[] { "169.254.1.1", "link-local" },
                    new[] { "192.0.2.1", "examples" }, new[] { "198.51.100.7", "examples" }, new[] { "203.0.113.9", "examples" }, new[] { "198.18.0.1", "examples" }, new[] { "198.19.255.1", "examples" }, new[] { "192.0.0.8", "examples" },
                    new[] { "256.1.1.1", "0 to 255" }, new[] { "999.1.1.1", "0 to 255" }, new[] { "1.2.3", "0 to 255" }, new[] { "1.2.3.4.5", "0 to 255" }, new[] { "1..2.3", "0 to 255" }, new[] { "1.2.3.", "0 to 255" }, new[] { ".1.2.3", "0 to 255" },
                    new[] { "01.2.3.4", "0 to 255" }, new[] { "1.2.3.04", "0 to 255" }, new[] { "1.2.3.0004", "0 to 255" }, new[] { "1234.1.1.1", "0 to 255" },
                    new[] { "1.2.3.4:53", "port" }, new[] { "1.2.3.4:853", "port" }, new[] { "2001:db8::1", "IPv6" }, new[] { "::1", "IPv6" }, new[] { "[2001:db8::1]:53", "IPv6" }, new[] { "::ffff:1.2.3.4", "IPv6" },
                    new[] { "1.2.3.0/24", "range" }, new[] { "dns.nextdns.io", "not a name" }, new[] { "one.one.one.one", "not a name" }, new[] { "localhost", "not a name" }, new[] { "0x01.2.3.4", "not a name" }, new[] { "1e3.2.3.4", "not a name" }, new[] { "1.2.3.4a", "not a name" },
                    new[] { "1.2.3.4 5", "spaces" }, new[] { "1. 2.3.4", "spaces" }, new[] { "-1.2.3.4", "IPv4" }, new[] { "+1.2.3.4", "IPv4" }, new[] { "1,2,3,4", "IPv4" }, new[] { "1.2.3.-4", "IPv4" },
                    new[] { "١.٢.٣.٤", "IPv4" }, new[] { "１.２.３.４", "IPv4" }, new[] { new string('1', 80), "too long" }, new[] { "16843009", "0 to 255" } };
                foreach (var b in bad) { string n; var e = DnsAddr.Check(b[0], out n); ok(e != null && n == null && e.Contains(b[1]), "1.6 address check refuses \"" + (b[0] ?? "(null)") + "\" (" + b[1] + ")"); }
                string nn;
                ok(DnsAddr.Check("192.168.1.2", out nn).Contains("your own network") && DnsAddr.Check("10.1.1.1", out nn).Contains("public address"), "1.6: a LAN address is refused with the reason (it would go around the VPN tunnel) and what to use instead");

                // ---- the test lookup's wire format (no network)
                var q = DnsProbe.Query(0x1234);
                ok(q.Length == 29 && q[0] == 0x12 && q[1] == 0x34 && q[2] == 0x01 && q[5] == 1 && q[12] == 7 && System.Text.Encoding.ASCII.GetString(q, 13, 7) == "example" && q[20] == 3 && q[q.Length - 3] == 1 && q[q.Length - 1] == 1, "1.6 Test it: one A question for example.com, recursion desired");
                Func<byte, byte, byte, byte, byte[]> ans = (i1, i2, f1, f2) => new byte[] { i1, i2, f1, f2, 0, 1, 0, 1, 0, 0, 0, 0 };
                ok(DnsProbe.Parse(0x1234, ans(0x12, 0x34, 0x81, 0x80)) == null && DnsProbe.Parse(0x1234, ans(0x12, 0x34, 0x81, 0x83)) == null, "1.6 Test it: an answer or \"no such name\" both mean it answered");
                ok(DnsProbe.Parse(0x1234, ans(0x12, 0x34, 0x81, 0x85)).Contains("refused") && DnsProbe.Parse(0x1234, ans(0x12, 0x34, 0x81, 0x82)).Contains("server failure"), "1.6 Test it: refused / server failure are told apart");
                ok(DnsProbe.Parse(0x1234, ans(0x12, 0x35, 0x81, 0x80)) == "mismatch" && DnsProbe.Parse(0x1234, ans(0x12, 0x34, 0x01, 0x00)) == "mismatch" && DnsProbe.Parse(0x1234, new byte[5]) == "mismatch" && DnsProbe.Parse(0x1234, null) == "mismatch", "1.6 Test it: someone else's packet, a query or a scrap isn't taken as the answer");

                // ---- About and Details
                ok(MainWindow.PoweredBy.Any(l => l.Contains("AdGuard DNS Family") && l.Contains("Cloudflare for Families") && l.Contains("Quad9") && l.Contains("your own DNS service")), "1.6: Settings > About lists the new services");
                var det = MainWindow.ThreatDetailLines(null);
                ok(det.Count == 5 && det.Any(l => l.StartsWith("Malware only:") && l.Contains("9.9.9.9") && l.Contains("1.1.1.2") && l.Contains("faster") && l.Contains("for games")) && det.Any(l => l.StartsWith("Family filter:") && l.Contains("94.140.14.15")) && det.Last().Contains("no address saved yet"), "1.6: Details - one line per card, both malware services, custom not set");
                DnsFilters.CustomOf = () => new[] { "45.90.28.10", "45.90.30.10" };
                ok(MainWindow.ThreatDetailLines(DnsFilters.Custom()).Last() == "Custom: your own DNS service - 45.90.28.10 and 45.90.30.10.", "1.6: Details show the custom addresses");

                // ---- settings (the test folder's settings.json only)
                var file = Path.Combine(VpnSettings.Dir, "settings.json"); var before = File.Exists(file) ? File.ReadAllBytes(file) : null;
                ok(VpnSettings.Dir.StartsWith(dir, StringComparison.OrdinalIgnoreCase), "1.6: settings tests use the test folder only");
                try
                {
                    Directory.CreateDirectory(VpnSettings.Dir);
                    // 1.5 files: unchanged meaning, no custom addresses
                    foreach (var v in new[] { "null", "\"adguard\"", "\"quad9\"" })
                    {
                        File.WriteAllText(file, "{\"AutoReconnect\":true,\"DnsFilter\":" + v + ",\"GameMode\":\"off\",\"LastTarget\":\"fastest\",\"Look\":\"follow\",\"Protocol\":\"auto\",\"SetupDone\":true,\"SplitMode\":\"all\",\"UseHallowAccent\":true,\"UseHallowIcon\":true}");
                        var s15 = VpnSettings.Load();
                        ok(s15.DnsFilter == (v == "null" ? null : v.Trim('"')) && s15.DnsCustom1 == null && s15.DnsCustom2 == null && s15.SetupDone, "1.6: a 1.5 settings file with " + v + " loads unchanged, no custom addresses");
                    }
                    File.Delete(file);
                    var sn = VpnSettings.Load(); ok(sn.DnsFilter == null && sn.DnsCustom1 == null, "1.6: a new install still starts Off");
                    // a round trip
                    var s = new VpnSettings { DnsFilter = "custom", DnsCustom1 = "45.90.28.10", DnsCustom2 = "45.90.30.10" }; s.Fix(); s.Save();
                    var s2 = VpnSettings.Load(); ok(s2.DnsFilter == "custom" && s2.DnsCustom1 == "45.90.28.10" && s2.DnsCustom2 == "45.90.30.10", "1.6: Custom and its addresses survive a save and load");
                    s = new VpnSettings { DnsFilter = "cloudflare" }; s.Save(); ok(VpnSettings.Load().DnsFilter == "cloudflare", "1.6: cloudflare survives a save and load");
                    s = new VpnSettings { DnsFilter = "adguard-family" }; s.Save(); ok(VpnSettings.Load().DnsFilter == "adguard-family", "1.6: adguard-family survives a save and load");
                    // hand-edited or broken custom addresses are dropped on load
                    File.WriteAllText(file, "{\"DnsFilter\":\"custom\",\"DnsCustom1\":\" 192.168.1.2\",\"DnsCustom2\":\"1.1.1.1:53\"}");
                    s2 = VpnSettings.Load(); ok(s2.DnsCustom1 == null && s2.DnsCustom2 == null, "1.6: refused custom addresses in the file are dropped on load");
                    File.WriteAllText(file, "{\"DnsFilter\":\"custom\",\"DnsCustom1\":\" 76.76.2.11 \",\"DnsCustom2\":\"76.76.2.11\"}");
                    s2 = VpnSettings.Load(); ok(s2.DnsCustom1 == "76.76.2.11" && s2.DnsCustom2 == null, "1.6: custom addresses are tidied on load (spaces, a repeat)");

                    // ---- a snap-mode controller (every fake, nothing real)
                    File.WriteAllText(file, "{\"DnsFilter\":\"quad9\"}");
                    var c = new Controller(true, true);
                    ok(c.Probe is FakeDnsProbe, "1.6: a test / snap controller only ever has the fake lookup");
                    ok(DnsFilters.Get(c.S.DnsFilter).Id == "quad9", "1.6: the controller keeps a 1.5 user's \"quad9\"");
                    ok(c.SetDnsFilter("cloudflare") == null && c.S.DnsFilter == "cloudflare" && VpnSettings.Load().DnsFilter == "cloudflare", "1.6: Cloudflare is picked and saved");
                    ok(c.SetDnsFilter("adguard-family") == null && VpnSettings.Load().DnsFilter == "adguard-family", "1.6: the family filter is picked and saved");
                    ok(c.SetDnsFilter("custom") == null && c.S.DnsFilter == null, "1.6: Custom can't be picked before an address is saved (stays Off)");
                    string e1, e2, said;
                    ok(!c.SetCustomDns("192.168.1.2", "", out e1, out e2, out said) && e1.Contains("own network") && e2 == null && c.S.DnsFilter == null && c.S.DnsCustom1 == null, "1.6: a LAN address isn't saved and nothing changes");
                    ok(!c.SetCustomDns("45.90.28.10", "nope", out e1, out e2, out said) && e1 == null && e2 != null && c.S.DnsCustom1 == null, "1.6: a bad second address stops the save too");
                    ok(!c.SetCustomDns("45.90.28.10", "45.90.28.10", out e1, out e2, out said) && e2.Contains("same as the first"), "1.6: the same address twice is refused");
                    ok(!c.SetCustomDns("", "45.90.30.10", out e1, out e2, out said) && e1 != null, "1.6: the first address is needed");
                    ok(c.SetCustomDns(" 45.90.28.10 ", "", out e1, out e2, out said) && e1 == null && e2 == null && c.S.DnsFilter == "custom" && c.S.DnsCustom1 == "45.90.28.10" && c.S.DnsCustom2 == null, "1.6: a good address is saved and Custom is on");
                    var saved = VpnSettings.Load(); ok(saved.DnsFilter == "custom" && saved.DnsCustom1 == "45.90.28.10", "1.6: Custom is in settings.json");
                    ok(Pbk.Dns1 == "45.90.28.10" && Pbk.Expected(Split.All)["IpDnsAddress"] == "45.90.28.10", "1.6: the controller's Custom goes into the VPN profile's DNS");
                    var st = Family.Json(c.StatusData(true));
                    ok(st.Contains("\"dnsFilter\":\"custom\"") && !st.Contains("45.90.28.10"), "1.6: status.json says \"custom\" and never the address");
                    ok(c.SetCustomDns("45.90.28.10", "45.90.30.10", out e1, out e2, out said) && c.S.DnsCustom2 == "45.90.30.10" && !Family.Json(c.StatusData(true)).Contains("45.90.30.10"), "1.6: a second address is added (still not in status.json)");
                    ok(c.SetDnsFilter("adguard") == null && c.S.DnsCustom1 == "45.90.28.10" && c.SetDnsFilter("custom") == null && c.S.DnsFilter == "custom", "1.6: switching away keeps the custom addresses for next time");
                    // "Test it" with the fake lookup
                    var fp = (FakeDnsProbe)c.Probe; string msg = null; bool? okd = null;
                    c.TestCustomDns("not an address", (m, k) => { msg = m; okd = k; });
                    ok(okd == false && fp.Asked.Count == 0, "1.6 Test it: a bad address isn't looked up at all");
                    c.TestCustomDns(" 45.90.28.10", (m, k) => { msg = m; okd = k; });
                    ok(okd == true && msg.StartsWith("It answered") && fp.Asked.SequenceEqual(new[] { "45.90.28.10" }) && !c.DnsTesting, "1.6 Test it: one lookup to the typed address, and it answered");
                    fp.Answers["76.76.2.11"] = DnsProbe.NoAnswer;
                    c.TestCustomDns("76.76.2.11", (m, k) => { msg = m; okd = k; });
                    ok(okd == false && msg.Contains("No answer") && msg.Contains("won't load") && fp.Asked.Count == 2, "1.6 Test it: no answer says what that would mean");
                    c.KillSwitchRules = KillSwitch.Rules().Count;
                    c.TestCustomDns("76.76.2.11", (m, k) => { msg = m; okd = k; });
                    ok(okd == false && msg.Contains("kill switch") && msg.Contains("connect"), "1.6 Test it: disconnected with the kill switch on, it says to connect first");
                    c.KillSwitchRules = 0;

                    // connected: new addresses for Custom need a reconnect, like any other change
                    var cc = new Controller(true, true); cc.SnapSetup(true);
                    ok(cc.Phase == Phase.On, "1.6: a connected snap controller");
                    cc.SetCustomDns("45.90.28.10", "", out e1, out e2, out said); cc.DnsPending = false;
                    ok(cc.SetCustomDns("45.90.28.10", "", out e1, out e2, out said) && said == null && !cc.DnsPending, "1.6: saving the same custom address again changes nothing");
                    ok(cc.SetCustomDns("76.76.2.11", "", out e1, out e2, out said) && said != null && said.Contains("Reconnect") && cc.DnsPending, "1.6: new custom addresses while connected ask for a reconnect");
                }
                finally
                {
                    try { if (before != null) File.WriteAllBytes(file, before); else if (File.Exists(file)) File.Delete(file); } catch { }
                }
            }
            finally { Pbk.FilterOf = keepF; DnsFilters.CustomOf = keepC; }
        }
    }
}
