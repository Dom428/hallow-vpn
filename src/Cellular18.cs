// Hallow VPN 1.8 - mobile broadband (cellular) and the kill switch, said plainly.
//   The kill switch's firewall rules are per connection type: Wi-Fi and wired. Windows lists a mobile-broadband adapter as its own type
//   (WWAN), and Hallow VPN has never been able to test the rules on one - so it doesn't claim to cover it. What 1.8 adds: it looks
//   (read-only, the same NetworkInterface list the leak test reads) for a mobile-broadband adapter and says so where it matters -
//   the Kill switch page, "Fix my connection" and the leak test. Only the adapter's name as Windows shows it ("Cellular"); never a
//   phone number, SIM, operator or address, and nothing of it goes into status.json, the pipe or a log.
using System;
using System.Collections.Generic;
using System.Linq;

namespace HallowVPN
{
    public static class Cellular
    {
        public class Report { public List<string> Adapters = new List<string>(), Online = new List<string>(); }
        // which mobile-broadband adapters this PC has, and which of them are online (up, with a gateway)
        public static Report Read(IEnumerable<NetIf> ifs)
        {
            var r = new Report();
            foreach (var i in (ifs ?? new NetIf[0]).Where(x => x != null && x.Cellular && !x.Vpn))
            {
                var n = string.IsNullOrWhiteSpace(i.Name) ? "Mobile broadband" : i.Name.Trim();
                if (!r.Adapters.Contains(n)) r.Adapters.Add(n);
                if (i.Up && i.Gateway && !r.Online.Contains(n)) r.Online.Add(n);
            }
            return r;
        }
        static string Names(List<string> l) { return l.Count == 1 ? "\"" + l[0] + "\"" : string.Join(", ", l.Take(3).Select(x => "\"" + x + "\"")); }

        public class Note { public string Text, Fg, Bg; }
        // the Kill switch page: null = no mobile broadband on this PC
        public static Note KillSwitchNote(Report r, bool killSwitchOn)
        {
            if (r == null || r.Adapters.Count == 0) return null;
            if (r.Online.Count > 0 && killSwitchOn)
                return new Note { Fg = "Amber", Bg = "AmberBg", Text = "You're online through mobile broadband (" + Names(r.Online) + "). The kill switch covers Wi-Fi and wired connections only, so on this one your traffic can still go out directly whenever the VPN isn't connected. To be safe, turn mobile broadband off in Windows' settings (Network & internet > Cellular) while you rely on the kill switch, or use Wi-Fi or a cable." };
            if (r.Online.Count > 0)
                return new Note { Fg = "Amber", Bg = "AmberBg", Text = "You're online through mobile broadband (" + Names(r.Online) + "). If you install the kill switch, it won't cover this connection - it covers Wi-Fi and wired connections only." };
            return new Note { Fg = "Muted", Bg = "PanelHi", Text = "This PC has a mobile-broadband adapter (" + Names(r.Adapters) + "). It isn't in use now. The kill switch doesn't cover it - if you go online with it, your traffic can go out directly whenever the VPN isn't connected." };
        }
        // "Fix my connection" (the Home mode and kill switch step): null = nothing to say
        public static string DiagNote(Report r, bool killSwitchOn)
        {
            if (r == null || r.Online.Count == 0 || !killSwitchOn) return null;
            return "You're online through mobile broadband (" + Names(r.Online) + "), which the kill switch doesn't cover - turn it off in Windows' settings while you rely on the kill switch.";
        }
        // the leak test, connected: mobile broadband online next to the VPN (the VPN carries the traffic; this is about when it drops)
        public static string LeakNote(Report r, bool killSwitchOn)
        {
            if (r == null || r.Online.Count == 0) return null;
            return "Mobile broadband (" + Names(r.Online) + ") is online too. Your traffic goes through the VPN now, but " + (killSwitchOn ? "the kill switch doesn't cover mobile broadband, so if the VPN drops, traffic can go out on it directly." : "if the VPN drops, traffic goes out directly - and the kill switch wouldn't cover mobile broadband either.");
        }
    }

    public partial class Controller
    {
        // read with the other admin checks (CheckAdminThings) - the Kill switch page shows it
        public Cellular.Report CellularNow = new Cellular.Report();
        Cellular.Report ReadCellular() { try { return Cellular.Read(Net.Interfaces()); } catch { return new Cellular.Report(); } }
        // --snap / tests: a made-up mobile-broadband adapter (online or not), on the made-up PC
        public void SnapCellular(bool adapter, bool online)
        {
            var f = (FakeNetInfo)Net; f.CellularAdapter = adapter; f.CellularOnline = online;
            int k = KillSwitchRules, o = OldKillSwitchRules; CheckAdminThings(); KillSwitchRules = k; OldKillSwitchRules = o; Fire();
        }
    }
}
