// Hallow VPN 1.2 page: NordLynx - the protocol choice, WireGuard for Windows (install on a click), the access token, and what asks Windows.
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace HallowVPN
{
    public partial class MainWindow
    {
        FrameworkElement NordLynxPage()
        {
            var sp = PageBody("Fast tunnel", "Which tunnel Hallow VPN uses, and setting up the fast one - usually quicker than the compatible tunnel, and it connects by address.");
            sp.Children.Add(Section("Tunnel"));
            Action<string> set = p => { c.SetProtocol(p); BuildPage(); };
            var pr = c.S.Protocol;
            // 1.4.1: plain names on screen; the protocol's own name is in the tooltip (and under Settings > About)
            sp.Children.Add(Choice("Automatic (recommended)", "The fast tunnel when it's set up below, otherwise the compatible one. Things Hallow VPN does by itself (reconnecting, untrusted Wi-Fi, after a game) use the compatible tunnel when it's ready, so Windows never asks out of nowhere.", pr == Protocols.Auto, () => set(Protocols.Auto), "NordLynx when it's set up, otherwise IKEv2"));
            sp.Children.Add(Choice("Fast", "Always the fast tunnel. Each connect and disconnect asks Windows (UAC). While a game runs, Hallow VPN never starts it by itself - it waits for the game to close.", pr == Protocols.NordLynx, () => set(Protocols.NordLynx), "NordLynx (WireGuard)"));
            sp.Children.Add(Choice("Compatible", "Always Windows' own VPN client - no admin for connecting, game pausing and switching work fully.", pr == Protocols.Ikev2, () => set(Protocols.Ikev2), "IKEv2, Windows' built-in VPN client"));
            sp.Children.Add(Ui.Muted("Next connect uses: " + Protocols.Friendly(c.ProtoFor(false)).ToLowerInvariant() + (c.Phase == Phase.On ? "   ·   connected now with the " + Protocols.Friendly(c.Proto).ToLowerInvariant() : ""), 12, 6));

            sp.Children.Add(Section("Set up the fast tunnel"));
            // 1 - WireGuard for Windows
            if (c.WgInstalled) sp.Children.Add(Step("ok", "1  WireGuard for Windows", "Installed (" + (Snap.On ? @"C:\Program Files\WireGuard" : System.IO.Path.GetDirectoryName(WgSetup.Exe ?? @"C:\Program Files\WireGuard\wireguard.exe")) + ")."));
            else
            {
                var b = Ui.Btn(c.WgBusy ? "Getting WireGuard…" : "Install WireGuard (asks Windows)", () =>
                {
                    if (!Dialogs.Confirm(this, "Install WireGuard for Windows?", "Hallow VPN downloads the official installer from download.wireguard.com, checks that it matches the hash in the list WireGuard signs with its release key and that it's signed by WireGuard LLC, then runs it. Windows will ask for permission (UAC) - that click is yours. WireGuard installs its own service and adapter driver.", "Download and install", false)) return;
                    Say("Downloading WireGuard from download.wireguard.com...");
                    c.InstallWireGuardAsync(m => Say(m), err => Say(err ?? "WireGuard for Windows is installed."));
                }, true);
                b.IsEnabled = !c.WgBusy; b.HorizontalAlignment = HorizontalAlignment.Left;
                sp.Children.Add(Step("fail", "1  WireGuard for Windows", "Not installed. The fast tunnel uses the official WireGuard app's tunnel service (Hallow VPN installs no driver itself). Only when you click: Hallow VPN downloads its installer, checks it twice (the hash in WireGuard's signed list and the WireGuard LLC signature) and runs it.", b));
            }
            // 2 - the access token -> the NordLynx key
            if (NordLynx.Exists || (Snap.On && c.WgInstalled))
                sp.Children.Add(Step("ok", "2  Your fast-tunnel key", "Saved, encrypted for your Windows user (Windows DPAPI). Never logged or shown.", Wrap(Ui.Danger("Remove", () => { if (Dialogs.Confirm(this, "Remove the fast-tunnel key?", "Hallow VPN forgets the access token and the key. Your VPN account isn't affected.", "Remove", true)) c.RemoveAccessToken(); }))));
            else
            {
                var tok = new PasswordBox { Width = 420, HorizontalAlignment = HorizontalAlignment.Left, Background = Ui.R("Well"), Foreground = Ui.R("Text"), BorderBrush = Ui.R("Line"), CaretBrush = Ui.R("AccentBrush"), Padding = new Thickness(8, 6, 8, 6), FontFamily = Ui.Mono, FontSize = 12.5 };
                var save = Ui.Btn("Get my key", () =>
                {
                    var t = tok.Password; tok.Clear(); Say("Getting your fast-tunnel key...");
                    c.SaveAccessToken(t, err => { Say(err ?? "Your fast-tunnel key is saved, encrypted for your Windows user."); if (err != null) Dialogs.Info(this, "Not saved", err); BuildPage(); });
                }, true);
                save.Margin = new Thickness(0, 10, 0, 0); save.HorizontalAlignment = HorizontalAlignment.Left;
                sp.Children.Add(Step("fail", "2  Your fast-tunnel key",
                    "Paste an ACCESS TOKEN from your VPN account: on nordaccount.com go to NordVPN > \"Set up NordVPN manually\" > Generate new token. Hallow VPN asks your VPN account once for your private key and keeps both encrypted for your Windows user.",
                    Ui.Muted("Access token", 12, 4), tok, save));
            }
            bool ready = c.NordLynxReady;
            sp.Children.Add(Step(ready ? "ok" : "pending", "3  Connect", ready ? "Ready. Pick Fast or Automatic above and connect on the Connection page - Windows asks (UAC) each time." : "Do steps 1 and 2 first.", ready ? (UIElement)Wrap(Go("connect", "Open the Connection page")) : new Border()));

            sp.Children.Add(Section("What asks Windows, and why"));
            sp.Children.Add(Bullets(new[] {
                "Installing WireGuard for Windows: once (its installer).",
                "Every fast-tunnel connect and disconnect: the tunnel runs as a Windows service, and adding or removing a service needs admin. Hallow VPN then runs itself elevated with one fixed command; that copy - still you - reads your key, writes the tunnel's settings into a folder only you, SYSTEM and Administrators can open, starts the tunnel and deletes the settings file right away.",
                "So Hallow VPN never connects, switches or pauses the fast tunnel by itself while a game runs, and with Automatic it uses the compatible tunnel for things it does by itself.",
                "WireGuard's own no-admin option: an administrator can set HKLM\\Software\\WireGuard\\LimitedOperatorUI = 1 and add you to Windows' \"Network Configuration Operators\" group; then WireGuard's OWN window lets you switch its tunnels without admin. That's a system change and it doesn't cover other apps starting tunnels, so Hallow VPN doesn't do it." }));
            sp.Children.Add(Section("Good to know"));
            sp.Children.Add(Bullets(new[] {
                "The fast tunnel's settings: address 10.5.0.2, DNS as set on the Threat protection page (the VPN's own when it's off), the server's own public key from the server list, port 51820. Everything goes through it (IPv4 and IPv6 - the VPN has no IPv6, so IPv6 just stops).",
                "Split tunnel \"Only these\" applies to the compatible tunnel only; with Automatic, the compatible tunnel is used then.",
                "Hallow Torrents finds the tunnel by itself (Hallow VPN's status says which adapter is in use).",
                "The kill switch from Hallow VPN 1.0 blocks the fast tunnel - upgrade it on the Kill switch page." }));
            return Scroll(sp);
        }
    }
}
