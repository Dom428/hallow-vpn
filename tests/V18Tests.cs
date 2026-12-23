// Hallow VPN 1.8 tests: Ed25519 (RFC 8032's test vectors) and the signify check of WireGuard's download list (a real latest.sig
// saved once, then changed copies - nothing is downloaded), and mobile broadband next to the kill switch (made-up adapters on the
// fake PC - no adapter, firewall rule, route or DNS setting is read or changed).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace HallowVPN.Tests
{
    public static class V18
    {
        static byte[] Hex(string h) { var b = new byte[h.Length / 2]; for (int i = 0; i < b.Length; i++) b[i] = Convert.ToByte(h.Substring(i * 2, 2), 16); return b; }

        public static void All(Action<bool, string> ok, string dir, string fx)
        {
            Ed(ok);
            Sig(ok, fx);
            Cell(ok);
            Page(ok);
            var fv = System.Diagnostics.FileVersionInfo.GetVersionInfo(typeof(Program).Assembly.Location);
            ok(Program.Version == "1.8" && typeof(Program).Assembly.GetName().Version == new Version(1, 8, 0, 0) && fv.FileVersion == "1.8.0.0", "1.8: version 1.8, file version 1.8.0.0");
        }

        static void Ed(Action<bool, string> ok)
        {
            // RFC 8032 section 7.1, tests 1 (empty message) and 2 (one byte)
            var pk1 = Hex("d75a980182b10ab7d54bfed3c964073a0ee172f3daa62325af021a68f707511a");
            var sg1 = Hex("e5564300c360ac729086e2cc806e828a84877f1eb8e5d974d873e065224901555fb8821590a33bacc61e39701cf9b46bd25bf5f0595bbe24655141438e7a100b");
            var pk2 = Hex("3d4017c3e843895a92b70aa74d1b7ebc9c982ccf2ec4968cc0cd55f12af4660c");
            var sg2 = Hex("92a009a9f0d4cab8720e820b5f642540a2b27b5416503f8fb3762223ebdb69da085ac1e43e15996e458f3613d0f11d8c387b2eaeb4302aeeb00d291612bb0c00");
            ok(Ed25519.Verify(pk1, new byte[0], sg1), "1.8 Ed25519: RFC 8032 test 1 (empty message) verifies");
            ok(Ed25519.Verify(pk2, new byte[] { 0x72 }, sg2), "1.8 Ed25519: RFC 8032 test 2 (one byte) verifies");
            ok(!Ed25519.Verify(pk1, new byte[] { 0x72 }, sg1) && !Ed25519.Verify(pk2, new byte[] { 0x73 }, sg2), "1.8 Ed25519: another message fails");
            ok(!Ed25519.Verify(pk1, new byte[0], sg2) && !Ed25519.Verify(pk2, new byte[] { 0x72 }, sg1), "1.8 Ed25519: another key's signature fails");
            var bent = (byte[])sg2.Clone(); bent[40] ^= 1; var bentR = (byte[])sg2.Clone(); bentR[3] ^= 0x10;
            ok(!Ed25519.Verify(pk2, new byte[] { 0x72 }, bent) && !Ed25519.Verify(pk2, new byte[] { 0x72 }, bentR), "1.8 Ed25519: one changed bit in S or R fails");
            var bigS = (byte[])sg2.Clone(); for (int i = 32; i < 64; i++) bigS[i] = 0xFF;
            ok(!Ed25519.Verify(pk2, new byte[] { 0x72 }, bigS), "1.8 Ed25519: S at or above the group order is refused");
            ok(!Ed25519.Verify(null, new byte[0], sg1) && !Ed25519.Verify(pk1, new byte[0], sg1.Take(63).ToArray()) && !Ed25519.Verify(pk1.Take(31).ToArray(), new byte[0], sg1) && !Ed25519.Verify(pk1, null, sg1), "1.8 Ed25519: wrong lengths and nulls are refused, nothing thrown");
            var notPoint = Hex("0200000000000000000000000000000000000000000000000000000000000000");   // y = 2 is no point on the curve
            ok(!Ed25519.Verify(notPoint, new byte[0], sg1), "1.8 Ed25519: a key that isn't a curve point is refused");
        }

        static void Sig(Action<bool, string> ok, string fx)
        {
            var real = File.ReadAllText(Path.Combine(fx, "wireguard-latest.sig"));
            byte[] num; var key = Signify.Key(Signify.WireGuardKey, out num);
            ok(key != null && key.Length == 32 && num.Length == 8, "1.8 signify: WireGuard's release key parses (\"Ed\", key number, 32-byte key)");
            ok(Signify.Check(real, Signify.WireGuardKey) == null, "1.8 signify: the real latest.sig (saved once) is signed by WireGuard's release key");
            ok(Signify.Check(real.Replace("\n", "\r\n"), Signify.WireGuardKey) == null, "1.8 signify: Windows line ends in the list still verify (read as \\n)");
            var list = WgSetup.ParseList(Signify.SignedText(real));
            ok(list.Count == 3 && list["wireguard-amd64-1.1.1.msi"] == "f64b88dea419f57cd8068c3a2284aedd2f33fb5656985dbdaf4bb6001168ac8b", "1.8 signify: the hashes come from the signed text only (3 installers)");
            var swapped = real.Replace("f64b88dea419f57c", "f64b88dea419f57d");
            ok(swapped != real && Signify.Check(swapped, Signify.WireGuardKey).Contains("doesn't match its signature"), "1.8 signify: one changed hash -> \"doesn't match its signature\", nothing downloaded");
            ok(Signify.Check(real + "0000000000000000000000000000000000000000000000000000000000000000  wireguard-amd64-9.9.msi\n", Signify.WireGuardKey) != null, "1.8 signify: an installer line added after the signature fails");
            var lines = real.Split('\n');
            ok(Signify.Check(string.Join("\n", lines.Skip(2)), Signify.WireGuardKey).Contains("no valid signature"), "1.8 signify: a list without the signature lines is refused");
            ok(Signify.Check(null, Signify.WireGuardKey) != null && Signify.Check("", Signify.WireGuardKey) != null && Signify.Check("<html>Not found</html>", Signify.WireGuardKey) != null, "1.8 signify: nothing / a web page is refused");
            var badB64 = lines[0] + "\n" + "RWRN!!!notbase64\n" + string.Join("\n", lines.Skip(2));
            ok(Signify.Check(badB64, Signify.WireGuardKey).Contains("no valid signature"), "1.8 signify: a broken signature line is refused");
            // another key with WireGuard's key number (the RFC's test key): the signature can't verify
            var otherSameNum = Convert.ToBase64String(new byte[] { (byte)'E', (byte)'d' }.Concat(num).Concat(Hex("d75a980182b10ab7d54bfed3c964073a0ee172f3daa62325af021a68f707511a")).ToArray());
            ok(Signify.Check(real, otherSameNum).Contains("doesn't match its signature"), "1.8 signify: another key with the same key number fails");
            var otherNum = Convert.ToBase64String(new byte[] { (byte)'E', (byte)'d', 1, 2, 3, 4, 5, 6, 7, 8 }.Concat(key).ToArray());
            ok(Signify.Check(real, otherNum).Contains("isn't WireGuard's release key"), "1.8 signify: a signature by another key number is refused before any maths");
            ok(Signify.Check(real, "RWRshort") != null && Signify.Check(real, null) != null, "1.8 signify: no key = refused");
        }

        static NetIf If(string name, bool up, bool cell, bool gw) { return new NetIf { Name = name, Up = up, Cellular = cell, Gateway = gw }; }
        static void Cell(Action<bool, string> ok)
        {
            var none = Cellular.Read(new List<NetIf> { If("Wi-Fi", true, false, true), If("Ethernet", true, false, true) });
            ok(none.Adapters.Count == 0 && Cellular.KillSwitchNote(none, true) == null && Cellular.DiagNote(none, true) == null && Cellular.LeakNote(none, true) == null, "1.8 cellular: no mobile broadband -> nothing is said anywhere");
            ok(Cellular.Read(null).Adapters.Count == 0 && Cellular.KillSwitchNote(null, true) == null, "1.8 cellular: no list -> nothing");
            var idle = Cellular.Read(new List<NetIf> { If("Wi-Fi", true, false, true), If("Cellular", false, true, false) });
            ok(idle.Adapters.SequenceEqual(new[] { "Cellular" }) && idle.Online.Count == 0, "1.8 cellular: an adapter that's off is listed, not online");
            var n = Cellular.KillSwitchNote(idle, true);
            ok(n != null && n.Fg == "Muted" && n.Text.Contains("\"Cellular\"") && n.Text.Contains("isn't in use"), "1.8 cellular: Kill switch page, adapter off -> a quiet note naming it");
            ok(Cellular.DiagNote(idle, true) == null && Cellular.LeakNote(idle, true) == null, "1.8 cellular: adapter off -> no Fix my connection or leak test note");
            var upNoGw = Cellular.Read(new List<NetIf> { If("Cellular", true, true, false) });
            ok(upNoGw.Online.Count == 0, "1.8 cellular: up without a gateway isn't online");
            var on = Cellular.Read(new List<NetIf> { If("Wi-Fi", true, false, true), If("Cellular", true, true, true), If("Cellular", true, true, true), new NetIf { Name = "Hallow VPN", Up = true, Vpn = true, Cellular = true, Gateway = true } });
            ok(on.Online.SequenceEqual(new[] { "Cellular" }) && on.Adapters.Count == 1, "1.8 cellular: online, listed once; the VPN itself is never counted");
            var ks = Cellular.KillSwitchNote(on, true); var noKs = Cellular.KillSwitchNote(on, false);
            ok(ks.Fg == "Amber" && ks.Text.Contains("covers Wi-Fi and wired connections only") && ks.Text.Contains("Cellular"), "1.8 cellular: online + kill switch -> an amber warning with what to do");
            ok(noKs.Fg == "Amber" && noKs.Text.Contains("If you install the kill switch") && noKs.Text != ks.Text, "1.8 cellular: online, no kill switch -> says the kill switch wouldn't cover it");
            ok(Cellular.DiagNote(on, true) != null && Cellular.DiagNote(on, false) == null, "1.8 cellular: Fix my connection mentions it only with the kill switch");
            ok(Cellular.LeakNote(on, true).Contains("kill switch doesn't cover") && Cellular.LeakNote(on, false).Contains("if the VPN drops"), "1.8 cellular: the leak test note, with and without the kill switch");
            var blank = Cellular.Read(new List<NetIf> { If("  ", true, true, true) });
            ok(blank.Online.SequenceEqual(new[] { "Mobile broadband" }), "1.8 cellular: an adapter without a name is called \"Mobile broadband\"");
            var many = Cellular.Read(Enumerable.Range(1, 5).Select(i => If("Cellular " + i, true, true, true)).ToList());
            ok(Cellular.KillSwitchNote(many, true).Text.Contains("Cellular 3") && !Cellular.KillSwitchNote(many, true).Text.Contains("Cellular 4"), "1.8 cellular: at most three names");
            // Diagnosis: the step turns amber and says it
            var steps = Diagnosis.Run(new DiagInput { Account = true, CaChecked = true, CaInstalled = true, Host = null, KillSwitchRules = 16, KillSwitchAll = 16, FirewallOn = true, CellularNote = Cellular.DiagNote(on, true) });
            var b = steps.First(x => x.Id == "blockers");
            ok(b.Status == "warn" && b.Text.Contains("mobile broadband"), "1.8 cellular: Fix my connection's kill switch step warns");
            var steps2 = Diagnosis.Run(new DiagInput { Account = true, CaChecked = true, CaInstalled = true, Host = null, KillSwitchRules = 16, KillSwitchAll = 16, FirewallOn = true });
            ok(steps2.First(x => x.Id == "blockers").Status == "ok", "1.8 cellular: without it the step stays green (unchanged)");
        }

        // snap-mode controllers: every fake (the made-up PC's adapters) - nothing is read from this PC
        static void Page(Action<bool, string> ok)
        {
            var c = new Controller(true, true); c.SnapSetup(true);
            ok(c.CellularNow.Adapters.Count == 0, "1.8 cellular: the made-up PC has no mobile broadband by default");
            int rules = c.KillSwitchRules;
            c.SnapCellular(true, true);
            ok(c.CellularNow.Online.SequenceEqual(new[] { "Cellular" }) && c.KillSwitchRules == rules && c.KillSwitchOn, "1.8 cellular: the admin checks find the made-up adapter (the kill switch state unchanged)");
            var d = c.RunDiagnosisNow().First(x => x.Id == "blockers");
            ok(d.Status == "warn" && d.Text.Contains("mobile broadband"), "1.8 cellular: Fix my connection in the test copy warns");
            c.RunLeakCheck();
            ok(c.LeakNotes.Any(x => x.Contains("Mobile broadband")), "1.8 cellular: the leak test in the test copy notes it");
            var w = new MainWindow(c); w.Show("killswitch");
            var text = Texts(w.Content as System.Windows.DependencyObject);
            ok(text.Any(x => x.Contains("You're online through mobile broadband")), "1.8 cellular: the Kill switch page shows the warning");
            c.SnapCellular(false, false); w.Show("killswitch");
            ok(!Texts(w.Content as System.Windows.DependencyObject).Any(x => x.Contains("mobile broadband (")), "1.8 cellular: and nothing once there's none");
        }
        static List<string> Texts(System.Windows.DependencyObject o)
        {
            var r = new List<string>(); if (o == null) return r;
            var tb = o as System.Windows.Controls.TextBlock; if (tb != null && tb.Text != null) r.Add(tb.Text);
            foreach (var ch in System.Windows.LogicalTreeHelper.GetChildren(o)) { var d = ch as System.Windows.DependencyObject; if (d != null) r.AddRange(Texts(d)); }
            return r;
        }
    }
}
