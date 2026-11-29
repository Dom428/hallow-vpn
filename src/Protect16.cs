// Hallow VPN 1.6 - Threat protection's "Custom" choice: your own DNS service (a NextDNS / Control D profile or any resolver) by its
// IPv4 address, checked strictly before it's saved, plus the page's new pieces (the malware-only service sub-choice, the custom boxes,
// the Details lines).
//   * DnsAddr.Check: four plain decimal numbers 0-255 (no leading zeros, ports, ranges, names or IPv6), and only a public unicast
//     address. Refused with a reason: 0.x.x.x, loopback (127/8), multicast (224/4), reserved and broadcast (240/4, 255.255.255.255),
//     link-local (169.254/16), documentation / benchmarking ranges, and private / LAN / shared addresses (10/8, 172.16/12,
//     192.168/16, 100.64/10). Why private ones are refused: the VPN's routes (IKEv2's and NordLynx's) leave your own network outside
//     the tunnel, so lookups to a LAN resolver would go around the VPN (the leak check would flag it), and the kill switch keeps the LAN
//     open on purpose - there's no way to put a home resolver "behind" the VPN.
//   * "Test it" (DnsProbe): ONE lookup of example.com straight to the typed address on UDP port 53, only when you click it. Tests and
//     --snap use FakeDnsProbe; the real one is never created there.
//   * If the custom service stops answering, lookups fail while connected (that's what a DNS setting means). Hallow VPN doesn't swap
//     in another resolver behind your back; the page says so and offers Test it, and Off is one click.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace HallowVPN
{
    public static class DnsAddr
    {
        // null = a usable public IPv4 address (norm = its plain form); else the reason, in plain words
        public static string Check(string text, out string norm)
        {
            norm = null;
            var t = (text ?? "").Trim();
            if (t.Length == 0) return "Type an address.";
            if (t.Length > 64) return "That's too long for an address.";
            if (t.Contains("/")) return "Just one address, not a range.";
            if (t.Count(ch => ch == ':') >= 2 || t.StartsWith("[")) return "That's an IPv6 address. Use the IPv4 one - four numbers with dots.";
            if (t.Contains(":")) return "Leave out the port - just the four numbers (lookups always use port 53).";
            if (t.Any(char.IsWhiteSpace)) return "An address has no spaces.";
            if (t.Any(ch => ch != '.' && (ch < '0' || ch > '9')))
                return t.Any(char.IsLetter) ? "Use the numeric address your service gives you (like 45.90.28.10), not a name." : "That isn't an IPv4 address - four numbers from 0 to 255 with dots, like 45.90.28.10.";
            var parts = t.Split('.');
            if (parts.Length != 4 || parts.Any(p => p.Length == 0 || p.Length > 3 || (p.Length > 1 && p[0] == '0')) || parts.Any(p => int.Parse(p) > 255))
                return "That isn't an IPv4 address - four numbers from 0 to 255 with dots, like 45.90.28.10.";
            var b = parts.Select(int.Parse).ToArray();
            string why = Reserved(b);
            if (why != null) return why;
            norm = string.Join(".", b);
            return null;
        }
        public static bool Valid(string text) { string n; return Check(text, out n) == null; }
        static string Reserved(int[] b)
        {
            if (b[0] == 0) return b.All(x => x == 0) ? "0.0.0.0 means \"no address\" - type your DNS service's address." : "Addresses starting with 0 aren't servers.";
            if (b[0] == 127) return "That's this PC (loopback). Use your DNS service's public address.";
            if (b.All(x => x == 255)) return "That's the broadcast address, not a server.";
            if (b[0] >= 224 && b[0] <= 239) return "That's a multicast address, not a server.";
            if (b[0] >= 240) return "That address is reserved - it isn't a server on the internet.";
            if (b[0] == 169 && b[1] == 254) return "That's a link-local address (169.254.x.x), not a server.";
            if (b[0] == 10 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168))
                return "That's an address on your own network (like your router). Lookups to it would go around the VPN tunnel, so it can't be used here - use your service's public address.";
            if (b[0] == 100 && b[1] >= 64 && b[1] <= 127)
                return "That's a shared or Tailscale address (100.64.x.x - 100.127.x.x). Lookups to it wouldn't go through the VPN tunnel - use your service's public address.";
            if ((b[0] == 192 && b[1] == 0 && (b[2] == 0 || b[2] == 2)) || (b[0] == 198 && b[1] == 51 && b[2] == 100) || (b[0] == 203 && b[1] == 0 && b[2] == 113) || (b[0] == 198 && (b[1] == 18 || b[1] == 19)))
                return "That address is reserved for examples and testing - it isn't a real DNS server.";
            return null;
        }
    }

    // "Test it": one A lookup of example.com, straight to the address. null = it answered; else what went wrong (plain words)
    public interface IDnsProbe { string Lookup(string ip, out int ms); }
    public class RealDnsProbe : IDnsProbe
    {
        public string Lookup(string ip, out int ms)
        {
            ms = -1; string n; if (DnsAddr.Check(ip, out n) != null) return "That isn't an address Hallow VPN can use.";
            var id = (ushort)new Random().Next(1, 65535); var q = DnsProbe.Query(id);
            var sw = Stopwatch.StartNew();
            try
            {
                using (var u = new UdpClient(AddressFamily.InterNetwork))
                {
                    u.Client.ReceiveTimeout = DnsProbe.TimeoutMs;
                    var to = new IPEndPoint(IPAddress.Parse(n), 53);
                    u.Send(q, q.Length, to);
                    var from = new IPEndPoint(IPAddress.Any, 0);
                    while (true)
                    {
                        var a = u.Receive(ref from);
                        if (!from.Address.Equals(to.Address)) continue;
                        var r = DnsProbe.Parse(id, a);
                        if (r == "mismatch") continue;
                        ms = (int)sw.ElapsedMilliseconds; return r;
                    }
                }
            }
            catch (SocketException) { return DnsProbe.NoAnswer; }
            catch (Exception e) { return "The test couldn't run: " + e.Message; }
        }
    }
    // tests / --snap: made-up answers (address -> null = answered, or a reason); remembers what was asked
    public class FakeDnsProbe : IDnsProbe
    {
        public Dictionary<string, string> Answers = new Dictionary<string, string>(); public List<string> Asked = new List<string>();
        public string Lookup(string ip, out int ms)
        {
            Asked.Add(ip); string r; ms = 24;
            if (Answers.TryGetValue(ip ?? "", out r)) { if (r != null) ms = -1; return r; }
            return null;
        }
    }
    public static class DnsProbe
    {
        public const int TimeoutMs = 3000;
        public const string Name = "example.com";
        public const string NoAnswer = "No answer in 3 seconds.";
        // the query: header (id, RD set, one question) + example.com A IN
        public static byte[] Query(ushort id)
        {
            var l = new List<byte> { (byte)(id >> 8), (byte)id, 0x01, 0x00, 0, 1, 0, 0, 0, 0, 0, 0 };
            foreach (var label in Name.Split('.')) { l.Add((byte)label.Length); l.AddRange(System.Text.Encoding.ASCII.GetBytes(label)); }
            l.AddRange(new byte[] { 0, 0, 1, 0, 1 });
            return l.ToArray();
        }
        // the answer: null = answered (NOERROR, or NXDOMAIN - a filter may say "no such name"); "mismatch" = not ours; else the reason
        public static string Parse(ushort id, byte[] a)
        {
            if (a == null || a.Length < 12 || a[0] != (byte)(id >> 8) || a[1] != (byte)id || (a[2] & 0x80) == 0) return "mismatch";
            switch (a[3] & 0x0F)
            {
                case 0: case 3: return null;
                case 5: return "It answered but refused the lookup - your service may not have linked this network's address yet.";
                case 2: return "It answered with an error (server failure).";
                default: return "It answered with an error (code " + (a[3] & 0x0F) + ").";
            }
        }
    }
}

namespace HallowVPN
{
    public partial class Controller
    {
        // 1.6: tests and --snap get the fake; the real probe exists only in the real app and runs only from the "Test it" button
        IDnsProbe probe;
        public IDnsProbe Probe { get { return probe ?? (probe = SnapMode || VpnSettings.Fake ? (IDnsProbe)new FakeDnsProbe() : new RealDnsProbe()); } }
        public bool DnsTesting;

        // check both boxes; when both are fine, save them and switch to Custom. false = nothing changed (err1 / err2 say why)
        public bool SetCustomDns(string first, string second, out string err1, out string err2, out string said)
        {
            string d1, d2 = null; said = null;
            err1 = DnsAddr.Check(first, out d1);
            err2 = string.IsNullOrWhiteSpace(second) ? null : DnsAddr.Check(second, out d2);
            if (err1 == null && err2 == null && d2 == d1) err2 = "That's the same as the first address - leave this one empty instead.";
            if (err1 != null || err2 != null) return false;
            var before = DnsFilters.Get(S.DnsFilter);
            S.DnsCustom1 = d1; S.DnsCustom2 = d2;
            said = ApplyDns(DnsFilters.CustomId, before);
            return true;
        }

        // "Test it": one lookup through the typed address, only when clicked. done(message, ok) on the UI thread
        public void TestCustomDns(string addr, Action<string, bool> done)
        {
            string n, bad = DnsAddr.Check(addr, out n);
            if (bad != null) { done(bad, false); return; }
            if (DnsTesting) return;
            DnsTesting = true; Fire();
            bool ks = KillSwitchOn, on = Phase == Phase.On; var p = Probe;
            Action work = () =>
            {
                int ms; string r; try { r = p.Lookup(n, out ms); } catch (Exception ex) { r = ex.Message; ms = -1; }
                string msg = r == null ? "It answered a test lookup" + (ms >= 0 ? " in " + ms + " ms" : "") + "." :
                    r + (r == DnsProbe.NoAnswer ? " If you use it, websites and games won't load while you're connected." : "") +
                    (ks && !on ? " The kill switch blocks lookups outside the VPN - connect, then test again." : "");
                Action fin = () => { DnsTesting = false; Log("custom DNS test: " + (r == null ? "answered" : "no good")); Fire(); done(msg, r == null); };
                if (SnapMode) fin(); else ui.BeginInvoke(fin);
            };
            if (SnapMode) work(); else new Thread(() => work()) { IsBackground = true, Name = "dns-test" }.Start();
        }
    }
}

namespace HallowVPN
{
    public partial class MainWindow
    {
        // 1.6: the cards in page order ("quad9" stands for the malware-only card, "custom" for Custom)
        public static readonly string[] ThreatCards = { "", "adguard", "adguard-family", "quad9", DnsFilters.CustomId };
        // the custom boxes: open, what's typed (kept across page rebuilds), the reasons a box was refused, the last test's answer
        public bool CustomOpen; public string CustomText1, CustomText2, CustomErr1, CustomErr2, CustomTestText; public bool CustomTestOk;

        // Details: one line per card - the service and its addresses
        public static List<string> ThreatDetailLines(DnsFilter custom)
        {
            Func<DnsFilter, string> line = f => f.Service + " - " + f.Dns1 + " and " + f.Dns2;
            var l = new List<string>();
            foreach (var id in new[] { "", "adguard", "adguard-family" }) { var f = DnsFilters.Get(id); l.Add(f.Short + ": " + line(f) + (f.More == null ? "" : ". " + f.More)); }
            var q9 = DnsFilters.Get("quad9"); var cf = DnsFilters.Get("cloudflare");
            l.Add("Malware only: " + line(q9) + ", or " + line(cf) + ". " + cf.More);
            l.Add("Custom: " + (custom == null ? "your own DNS service - no address saved yet." : "your own DNS service - " + custom.Dns1 + (custom.Dns2 != null ? " and " + custom.Dns2 : "") + "."));
            return l;
        }

        // a small quiet toggle inside a card (the malware-only service)
        ToggleButton MiniChip(string label, bool on, Action click)
        {
            var t = new ToggleButton { Content = label, Style = Ui.S("Chip"), Margin = new Thickness(0, 0, 4, 6), Padding = new Thickness(10, 3, 10, 3), FontSize = 11.5, IsChecked = on };
            t.Click += (s, e) => { e.Handled = true; click(); }; return t;
        }

        // the custom boxes: first address (needed) and second (optional), the one-line hint, Use these / Test it, and what went wrong
        FrameworkElement CustomForm()
        {
            var saved = DnsFilters.Custom();
            var sp = new StackPanel();
            var row = new WrapPanel();
            Func<string, string, string, Action<string>, TextBox> box = (label, text, err, keep) =>
            {
                var col = new StackPanel { Width = 230, Margin = new Thickness(0, 0, 16, 8) };
                col.Children.Add(Ui.Caps(label, 10.5));
                var f = Ui.Field(text); f.Margin = new Thickness(0, 4, 0, 0); f.MaxLength = 64; f.TextChanged += (s, e) => keep(f.Text);
                col.Children.Add(f);
                if (err != null) { var m = Ui.T(err, 11.5, false, Ui.R("Red")); m.Margin = new Thickness(0, 4, 0, 0); col.Children.Add(m); }
                row.Children.Add(col); return f;
            };
            var b1 = box("Address", CustomText1 ?? (saved != null ? saved.Dns1 : ""), CustomErr1, t => CustomText1 = t);
            var b2 = box("Second address (optional)", CustomText2 ?? (saved != null ? saved.Dns2 ?? "" : ""), CustomErr2, t => CustomText2 = t);
            sp.Children.Add(row);
            sp.Children.Add(Ui.Muted("NextDNS / Control D: copy your profile's IPv4 addresses and link your IP while connected - it's the VPN server's, so link again after changing server.", 11.5, 8));
            var use = Ui.Btn("Use these", () =>
            {
                string e1, e2, said;
                bool ok = c.SetCustomDns(b1.Text, b2.Text, out e1, out e2, out said);
                CustomErr1 = e1; CustomErr2 = e2;
                if (ok) { CustomText1 = CustomText2 = null; CustomTestText = null; }
                BuildPage();
                Say(ok ? said ?? "Threat protection is on (custom) - it's used every time you connect." : "Not saved - check the address.");
            });
            var test = Ui.Ghost(c.DnsTesting ? "Testing..." : "Test it", () =>
            {
                CustomTestText = null;
                c.TestCustomDns(b1.Text, (msg, ok) => { CustomTestText = msg; CustomTestOk = ok; if (page == "protection") BuildPage(); });
            }, "Sends one lookup (example.com) to the first address - only now, when you click");
            test.IsEnabled = !c.DnsTesting;
            sp.Children.Add(Ui.Row(use, test));
            if (CustomTestText != null) { var r = Ui.T(CustomTestText, 12, false, Ui.R(CustomTestOk ? "Green" : "Amber")); r.Margin = new Thickness(0, 8, 0, 0); sp.Children.Add(r); }
            return new Border { Child = sp, Background = Ui.R("Panel"), CornerRadius = new CornerRadius(10), Padding = new Thickness(40, 12, 16, 14), Margin = new Thickness(0, -4, 0, 8) };
        }
    }
}
