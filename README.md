# Hallow VPN

**A game-aware VPN client for your NordVPN subscription - on Windows' own IKEv2 VPN client, or NordLynx through the official WireGuard for Windows.**

Part of the Hallow family of Windows apps. Hallow VPN uses the NordVPN subscription you already have, through the VPN client
built into Windows: **no NordVPN app, no drivers of its own, no admin** for everyday IKEv2 use (NordLynx, optional, uses the
official WireGuard for Windows and asks Windows on each connect). It knows when you're
playing: it can pause the VPN for your game and reconnect after, or move you to a low-ping server.

![Connected (made-up data)](docs/connect.png)

## What's new in 1.10

- **A new look**: neutral black or clean white, rounder corners, the pages as icons in a slim bar on the left (hover for the name).

## What's new in 1.9

- **A real world map.** The Connection page draws every country as a solid shape with a thin border, instead of a grid of dots. The
  server's country is lit green, yours a shade lighter, and the one you pick in the accent colour. Close up, countries keep their
  shape. The outlines come from **Natural Earth** (1:50m countries, public domain), reduced once to a 71 KB file built into the app;
  nothing is downloaded or looked up.
- Switches, tabs and option buttons work for screen readers and other accessibility tools.

## What's new in 1.8

- **WireGuard's download list is checked with WireGuard's own signature.** Before *Install WireGuard* downloads anything, the list
  of installers and their hashes (`latest.sig`) must carry a valid **signify (Ed25519) signature by WireGuard's release key** - the
  same key WireGuard for Windows' own updater trusts. A missing, broken or other-key signature, or a list changed on the way, and
  nothing is downloaded (the message says why). The hash Hallow VPN then checks the installer against comes only from the signed
  part. The BLAKE2b hash and the WireGuard LLC Authenticode check still follow. .NET Framework has no Ed25519, so Hallow VPN carries
  a small one (verification only, RFC 8032), tested with the RFC's vectors and a real `latest.sig`.
- **Mobile broadband and the kill switch, said plainly.** The kill switch covers Wi-Fi and wired connections; a mobile-broadband
  (cellular) adapter is a separate type in Windows and isn't covered. Hallow VPN now notices one (read-only, the adapter list the
  leak test already reads) and says so: on the **Kill switch** page (a quiet note when it's off, an amber warning with what to do
  when you're online through it), in **Fix my connection** (while the kill switch is on), and in the **leak test**. Only the
  adapter's name as Windows shows it - nothing about the SIM or operator, and nothing in status.json or the pipe.

![Kill switch with mobile broadband online (made-up data)](docs/killswitch-cellular.png)

## New in 1.7.2: a crash report fix

- **Fixed: crash reports from the server ping.** A TCP connect that outlived the 1.2 s wait failed after its client was disposed, and nobody read that failure, so the finalizer turned it into an "unobserved task" crash report. The ping now always picks the failure up; a test checks it.

## New in 1.7.1: the Connection page uses the whole window

- **The map fills the width** and keeps its shape - the whole world, never cropped, centred. A bigger window gets a bigger map;
  maximized, nothing is left empty on the right. On very wide screens the page stays a centred column.
- **The status and a new Locations list sit beside the map** on a wide window (Protected / Not protected, the big Connect or
  Disconnect, the chips, then every country Hallow VPN has servers in), and **under it** on a narrow one - at the smallest window
  the status and its big button are still on screen without scrolling.
- **Click or tap a dot on the map** to pick that country (its name shows when you point at it); **double-click** connects to it -
  exactly what a double-click on that country in the Locations list does. The list and the map follow each other, and the button
  under the list says where it connects ("Connect to Sweden").
- **Keyboard**: Tab into the Locations list, arrow keys move through it (and pick on the map), Enter connects.
- Connected, the map's view now centres on you and the server (the status has its own panel), and a maximized window shows more of
  the region instead of bigger dots. Nothing else changed: connecting, Search, Recents, Statistics and Details work as in 1.7.

![Maximized, 1920 x 1080 (made-up data)](docs/connect-maximized.png)

![The smallest window (made-up data)](docs/connect-small.png)

## New in 1.7: a Connection page that feels like a VPN app

The Connection page is redesigned around one big card - still Hallow's colours, fonts and orange accent, and nothing removed.

- **A world map** drawn by Hallow VPN itself (vector, it scales with the window): land as a calm dot grid, a dot for every country
  Hallow VPN knows servers in, the server you're on lit up with a soft pulse, and a line from **you** to it. "You" is only your
  **country**, taken from Windows' own region setting - never a precise place, and nothing is looked up. When you connect, the map
  eases toward that part of the world. The land comes from **Natural Earth** (1:110m land, public domain), reduced once to a 3 KB
  file that's built into the app (`tools\make-land.ps1`); nothing is downloaded. The pulse runs at a low frame rate and stops
  while you play.
- **Over the map**: a shield, the country's flag, country and city, and **Protected** (green), **Not protected** (red),
  **Connecting...** (with a turning ring) or **Paused for your game**. Under it one large button - **Connect** (Quick connect: your
  usual choice, fastest unless you picked something else) or **Disconnect** - and small chips: Best for gaming, the tunnel, the
  server, connected time and the live ping.
- **Search all locations** at the top: countries, cities and servers Hallow VPN already has. Click one, or press Enter for the
  first, to connect - with the same checks as the Servers page. A city connects to its least busy server.
- **Recents**: Quick connect, then the last six places you connected to (a country's fastest server, or a specific server), with
  round flags and scroll arrows. Right-click or "..." removes one. Only connects you asked for are added - not auto-reconnects or
  game switches.
- **Statistics**: time protected today and this week, data this session and this week, average live ping, and game pauses (and
  low-ping switches) this week. Only what Hallow VPN measures on this PC while it runs: the data counters are read locally every
  30 seconds while connected, the pings are the live pings to the server. Kept in `settings.json` for 14 days, never sent anywhere,
  not in status.json.
- **Details** (one click): everything the old card showed - server, tunnel, connected time, public IP, load, ping, data, live ping,
  the slow-server hint, "Check my IP again" - and the leak test.
- The **Servers** page shows round flags. The **tray icon** has a coloured dot - green protected, amber connecting, lilac paused
  for a game, red not protected - and its tooltip says so.
- Nothing else changed: connecting, the kill switch, Threat protection, the pipe and status.json work exactly as in 1.6.

![Not connected, light mode (made-up data)](docs/connect-light.png)

## New in 1.6: three more Threat protection choices

Still DNS only - no driver, no admin - and still Off for new installs. **Your saved choice doesn't change.**

- **Ads, trackers, malware and adult sites - family filter** (AdGuard DNS Family, 94.140.14.15 / 94.140.15.16): everything the
  independent filter blocks, plus adult sites - for a shared or family PC.
- **Malware only** now has a quiet **Service** choice inside its card: **Quad9** (as before) or **Cloudflare** (Cloudflare for
  Families, malware only - 1.1.1.2 / 1.0.0.2). Details says Cloudflare is often the faster of the two for games.
- **Custom**: type your own DNS service's IPv4 address (and an optional second one) - a NextDNS or Control D profile, or any
  resolver you trust. Addresses are checked strictly: four plain numbers, and only a public address. 0.0.0.0, loopback,
  multicast, broadcast, reserved, link-local and example ranges are refused, and so are addresses on your own network (10.x,
  172.16-31.x, 192.168.x, 100.64-127.x): lookups to those would go around the VPN tunnel. **Test it** sends one lookup
  (example.com) to the address - only when you click it. If your service stops answering, websites won't load while you're
  connected, so the page says so; Off is one click away.
- Details and Settings > About list the new services. status.json's `dnsFilter` can now also be `"cloudflare"`,
  `"adguard-family"` or `"custom"` (the custom addresses are never written there).

## New in 1.5: a tidier Threat protection page

The **Threat protection** page names its choices by what they do: **Off**, **Ads, trackers and malware - independent filter**
(AdGuard DNS, now marked **Recommended**) and **Malware only** (Quad9). Still DNS only - no driver, no admin.

- The choices no longer show service names or addresses; a quiet **Details** line under them does (with a note that the
  independent filter sends lookups to AdGuard DNS, a no-log filtering service, instead of the VPN's own DNS), and Settings > About
  lists both services.
- A note under the choices: if you turn on Threat Protection in NordVPN's own app, set this to Off so two filters don't overlap.
  (Hallow VPN doesn't read the NordVPN app's settings, so it can't tell - it just says so.)
- Why not NordVPN's own filter: Nord's Threat Protection Lite is a switch inside Nord's apps, not a public filtering DNS service -
  its addresses answered blocked domains normally, so it isn't offered.
- **Your saved choice doesn't change**, and new installs still start Off. status.json's `dnsFilter` is unchanged (`"off"`,
  `"adguard"`, `"quad9"`).

## New in 1.4.2: full version numbers

Update prompts show the full version number (e.g. v1.4.1).

## New in 1.4.1: cleaner wording

Cleaner wording: Hallow's own names on everyday screens; the parts that power it are listed under Settings > About.

## New in 1.4: a cleaner, calmer look

A cleaner, calmer look matching Hallow Hub: the main pages are text tabs along the top (Connection, Servers, Split tunnel, Gaming,
Kill switch, Threat protection), the rest (Auto-connect, Home, Account, NordLynx, Fix my connection, Check for updates) are in the
"..." menu and Settings is behind the gear. Whether you're connected is always in the top bar, and the Connection page has one big
Connect / Disconnect in your accent colour. Cards without outlines, rounded corners, quiet secondary buttons, round switches and
slim scroll bars, in light and dark. On a narrow window the tabs that don't fit move into the "..." menu. Nothing else changed:
connecting, the kill switch, Threat protection, their defaults, the pipe and status.json work exactly as in 1.3.

## New in 1.3: Threat protection, with no driver

NordVPN's own Threat Protection blocks ads, trackers and malware sites with drivers inside Windows. Hallow VPN's new
**Threat protection** page does it without any: while you're connected, the VPN connection's DNS points at a filtering DNS
service, so a blocked site simply doesn't resolve - in every app, not just the browser.

- **Off - NordVPN's DNS** (default): nothing is blocked, exactly as before.
- **AdGuard DNS** (94.140.14.14 / 94.140.15.15): ads, trackers and malware / phishing sites.
- **Quad9** (9.9.9.9 / 149.112.112.112): malware and phishing sites only.

Lookups still travel inside the VPN tunnel (your internet provider sees nothing; the DNS service sees the Nord server's address,
not yours). It applies to IKEv2 and NordLynx alike, from the next connect ("Reconnect now" appears when you change it while
connected). The kill switch is unchanged and the leak test still checks that every lookup goes through the VPN. Split tunnel's
"Only these go through the VPN" mode doesn't use the VPN for lookups, so nothing is filtered there. status.json adds `dnsFilter`.

## New in 1.2.6: the sign-in box in front, and more for Remote and Hub

- **Sign in through Windows** (the one-time step from 1.2.5) now brings Windows' box **in front of** Hallow VPN's window (it opened
  behind it), and the button says that a Windows box opens. Once Windows has your Nord login saved, the Connection page says so
  and the one-time note goes away - it re-checks as soon as the box closes.
- **status.json** adds `nextProtocol` (the protocol the next connect uses - always, also while connected; `protocol` keeps its
  meaning), `needsUac` (`{"connect": true|false, "disconnect": true|false}` - NordLynx asks Windows, IKEv2 never does), `target`
  (what *Connect* connects to) and `windowsLogin` (Windows has the saved Nord login). Hallow Remote and Hub can show the right buttons.
- The pipe's `connect <target> --keep-target` (or `--once`) connects to that target **without** changing what *Connect* means.
- The WireGuard installer is downloaded into your **Downloads** folder (else `%ProgramData%\HallowVPN`), where Windows Installer can
  read it, as `HallowVPN-<name>.msi`, and deleted after the install. If msiexec fails, the message shows the path of its log.

## New in 1.2: NordLynx, and a tighter kill switch

- **NordLynx (Nord's WireGuard)** as a second protocol, through the **official WireGuard for Windows**: a **Protocol** choice -
  *Automatic* (NordLynx when it's set up, else IKEv2), *NordLynx* or *IKEv2* - on the new NordLynx page.
  - **WireGuard for Windows** is detected (`%ProgramFiles%\WireGuard\wireguard.exe`). If it's missing, *Install WireGuard* downloads
    the official MSI from `download.wireguard.com` **only when you click**, checks that its **BLAKE2b-256 hash** matches the list
    WireGuard publishes (`latest.sig`; from 1.8 the list's own signify signature first) and that its **Authenticode signature is valid and from WireGuard LLC**, then runs it - Windows
    asks (UAC), your click.
  - **Your NordLynx key**: paste a Nord **access token** (Nord Account > NordVPN > Set up NordVPN manually > Generate new token);
    Hallow VPN asks Nord once (`GET api.nordvpn.com/v1/users/services/credentials`, basic auth `token:<access token>`) for
    `nordlynx_private_key`. Token and key are kept in `%APPDATA%\HallowVPN\nordlynx.dat`, **DPAPI-encrypted for your Windows
    user**; never logged, never in status / the pipe / crash reports / a command line.
  - **Connecting** uses WireGuard's documented CLI (`wireguard.exe /installtunnelservice <conf>`, `/uninstalltunnelservice
    HallowNordLynx`). A WireGuard tunnel is a Windows service, so **each NordLynx connect and disconnect asks Windows (UAC)**: Hallow
    VPN runs itself elevated with one fixed command (`wg-up <server ip> <server key>` / `wg-down`); that copy - still you - decrypts
    the key, writes the `.conf` into `%LOCALAPPDATA%\HallowVPN\wg` (only you, SYSTEM and Administrators can open it), starts the
    tunnel, waits until it runs and **deletes the `.conf`**.
  - The `.conf`: Address `10.5.0.2/32`, DNS `103.86.96.100, 103.86.99.100`, the server's public key from Nord's server list
    (`technologies` > `wireguard_udp` > `metadata` > `public_key` - checked against a saved answer), Endpoint `<station>:51820`,
    AllowedIPs `0.0.0.0/0, ::/0`.
  - Status, connected time, health, the leak test, P2P picks and auto-connect work for both. status.json says `protocol:
    "NordLynx"` and **`adapter: "HallowNordLynx"`** (IKEv2: `"Hallow VPN"`), which is exactly what Hallow Torrents binds to - no
    Torrents change needed.

  ![NordLynx (made-up data)](docs/nordlynx.png)
- **Kill switch v2** (still Windows Firewall rules only, no service): **DNS (53) only to NordVPN's DNS servers**; **all public
  IPv6 blocked** (every port); **UDP 51820 open** for NordLynx; the NordLynx tunnel's own address (10.5.0.2) is never blocked; UDP
  500 / 4500 stay open to any server. 16 rules named `Hallow VPN kill switch - v2 ...`. PCs with the 1.0 rules get **Upgrade kill
  switch** (one UAC click swaps them).

  ![Kill switch upgrade (made-up data)](docs/killswitch-upgrade.png)

## New in 1.1: first connect just works, and nothing leaks

- **First-run setup**: a step-by-step screen that opens until your first successful connection (and from Settings any time):
  **1** the service credentials (with the same checks as before and where to find them), **2** NordVPN's root certificate -
  installed or missing, with the Install button (Windows asks - UAC - and that click is yours), **3** *Test connection to
  Fastest* with a plain pass / fail. Each step gets a green tick or a plain-English fix.

  ![First-run setup (made-up data)](docs/setup.png)
- **Fix my connection**: read-only checks, in order - credentials saved, certificate installed, the "Hallow VPN" profile there
  and set up as expected (IKEv2 only, a Nord server, Nord's DNS), a Nord server that resolves and answers a ping, Windows' last VPN
  error explained (13801, 691, 809...), and whether Tailscale's exit node or a half-installed kill switch is in the way. Repairs
  that need no admin are one click: **recreate the per-user profile** and **refresh the server list**. The pipe has `diagnose`.

  ![Fix my connection (made-up data)](docs/fix.png)
- **DNS leak protection** (no admin): Windows' `Set-VpnConnection` has no DNS option, so Hallow VPN edits **only the "Hallow VPN"
  entry** of your per-user phonebook (`%APPDATA%\Microsoft\Network\Connections\Pbk\rasphone.pbk`): `IpNameAssign=2`,
  `IpDnsAddress=103.86.96.100`, `IpDns2Address=103.86.99.100` (NordVPN's DNS) and `IpInterfaceMetric=1` (Windows asks the VPN's
  DNS first). The file is backed up first (`%APPDATA%\HallowVPN\rasphone.pbk.bak`) and replaced atomically; other connections are
  left byte for byte. With split tunnel "Only these" the entry goes back to automatic DNS (Nord's DNS isn't reachable outside the tunnel).
- **Leak test** while connected (Connection page): your public IPv4 from Nord's IP check (and whether Nord calls it "protected"),
  which DNS servers Windows asks and whether they go through the VPN (read from Windows' own per-interface settings - no third-party
  test sites), and an **IPv6** warning: Nord's IKEv2 carries IPv4 only, so on a PC with IPv6 internet, IPv6 traffic can go around
  the VPN unless the kill switch is on (it blocks public IPv6). Adapter settings are never changed. **Show my real IP** asks Nord's IP
  check once through your normal connection - only when you click, never saved. status.json gets `leakCheck` (`ok` / `warn` /
  `fail`) and `leakCheckAt` - never the addresses.
- **Auto-connect** (new page): start with Windows + connect at start (= connected at sign-in, per-user Run key, no admin), and
  **connect on untrusted Wi-Fi**: any Wi-Fi not on your trusted list; **open Wi-Fi (no password) is always untrusted**; wired counts
  as trusted unless you switch that off. The Wi-Fi name comes from Windows' Native Wifi API (the current connection only) - never
  profiles, keys or passwords. If you disconnect by hand it stays off on that network; with "Disconnect while I play" it waits for
  the game to close; nothing pops up during a game.

  ![Auto-connect (made-up data)](docs/auto.png)
- **Best for torrents**: Nord's P2P servers (recommendations with `filters[servers_groups][identifier]=legacy_p2p` - group 15, "P2P"),
  on the Servers page, the Connection page, Hub's menu and the pipe (`connect p2p`).
- **Connection health**: data sent / received (RasGetConnectionStatistics), a live ping to the server and a *slow server? switch*
  hint when the ping is over 150 ms or the server is 75% busy. Read every 2 s at most, only while the Connection page is showing
  and the window isn't minimised.

## What it does

- **Account**: paste your Nord **service credentials** (Nord Account > NordVPN > *Set up NordVPN manually* > Service credentials).
  They are **not your Nord login** - Hallow VPN refuses an email address and says where to find the right ones. They're stored in
  `%APPDATA%\HallowVPN\account.dat`, encrypted with **Windows DPAPI for your Windows user** (CurrentUser), and never logged, never
  in status or the family pipe, never in crash reports and never on a command line.
- **Servers** from Nord's **public server API** (no key): `v1/servers/recommendations` with the IKEv2 filter, per country with
  `filters[country_id]`, and the country list. Cached in `servers.json` and refreshed **at most every 3 hours** (a manual Refresh at
  most every 5 minutes). Each server shows its country, city, **load** and a **ping measured by this PC** (ICMP echo, or the time a
  TCP connection to port 443 takes when ICMP gets no answer). Choices: **Fastest** (ping + 0.8 x load), **by country**,
  **favourites** (star any server) and **Best for gaming** (nearby and quiet: under 40% load, then the lowest ping).

  ![Best for gaming (made-up data)](docs/servers-gaming.png)
- **Connect** with Windows' own IKEv2 client: one **per-user** VPN connection called "Hallow VPN" (PowerShell `Add-VpnConnection`
  / `Set-VpnConnection` **without** `-AllUserConnection`, so no admin): IKEv2, EAP (EAP-MSCHAPv2), encryption AES-256-GCM / SHA-256 /
  DH group 14 (Windows' defaults are refused by Nord - error 13868). **One-time sign-in through Windows:** for this EAP method Windows
  only uses a login it saved itself (an app's user name / password are ignored - error 691), so the Connection page's **Sign in
  through Windows** opens Windows' own dialog once; Windows keeps the login encrypted for your Windows user. After that it's dialled
  with `RasDial` **inside Hallow VPN** - the password is never on a command line (no `rasdial <user> <pass>`). The Connection page shows the server, protocol, **connected time** and your
  **public IP** - fetched from Nord's own IP check (`api.nordvpn.com/v1/helpers/ips/insights`) **only while connected**.
  **Auto-reconnect** (3 s, 10 s, 30 s ... up to 5 minutes) when the connection drops.
- **NordVPN's root certificate**: Windows' IKEv2 client only accepts servers whose certificate it trusts, and Nord's servers use
  NordVPN's own root ("NordVPN Root CA"), which Windows doesn't include. Hallow VPN **checks** for it (read-only) and offers an
  **Install** button: it downloads Nord's file (`downloads.nordcdn.com`) only when you click, checks it is NordVPN's self-signed root
  CA without a private key, shows its fingerprint, and then Windows asks (UAC) - it's a change to the computer's Trusted Root store.
  Never silently. A matching **Remove** button.
- **Split tunnel** - honest version: Windows' built-in client splits by **address** (routes), not by app; per-app split
  tunnelling needs a network driver and Hallow VPN installs none. So: **Everything through the VPN**, **Only these go through the
  VPN** (addresses, ranges, websites - the profile's SplitTunneling + one route each, websites looked up on each connect), or
  **Everything except games** (everything through Nord, but the VPN pauses while a game runs).

  ![Split tunnel (made-up data)](docs/split.png)
- **Game-aware**: the family game list (DeltaForceClient-Win64-Shipping.exe, Discovery-d.exe, your own exe names) plus Hallow Hub's
  `playing`. When a game starts: **do nothing**, **disconnect and reconnect 10 s after it closes**, or **stay connected on a low-ping
  server** (and back to your choice after). Nothing pops up while you play - notifications are held.
- **Kill switch** (optional, **asks Windows**): Windows Firewall outbound **block** rules on Wi-Fi and wired connections for TCP, UDP
  and ICMP to public internet addresses, **except** IKEv2 (UDP 500 / 4500) and NordLynx (UDP 51820) to any server, and DNS only to
  NordVPN's two DNS servers; all public IPv6 is blocked. The VPN's own connection, the NordLynx tunnel (10.5.0.2), your home network
  (your router's DNS included), Tailscale's 100.64.0.0/10 and link-local addresses stay reachable. Installing, upgrading and
  removing it runs Hallow VPN elevated with one fixed command after Windows' UAC prompt - the user clicks. See the limits below.
- **Home** (Tailscale): if Tailscale is installed, "Route through my home" lists only the machines Tailscale reports as **exit-node
  capable** and switches with `tailscale set --exit-node=<ip>` (and back with `--exit-node=`). It uses your **home** connection -
  websites see your home's address, and it **doesn't hide your traffic from your home internet provider**.
- **Hallow family**: the pipe `HallowFamily.VPN.<user>` (`ping`, `status`, `connect [fastest|gaming|p2p|<country code>|<server>]`,
  `disconnect`, `menu`, `open [page]`, `invoke <id>`, `diagnose`, `leaktest`, `quit`), `HallowVPN.exe --cmd "<line>"`, `%APPDATA%\HallowVPN\status.json`
  (`connected`, `connecting`, `server`, `country`, `protocol`, `killSwitch`, `splitMode`, `since` - Hallow Torrents reads these;
  1.1 adds `p2p` (true while connected to one of Nord's P2P servers - so Hallow Torrents can prefer them later), `leakCheck`
  (`ok` / `warn` / `fail`, or null when not connected / not checked yet), `leakCheckAt`, `setupDone`, `untrustedNetwork` and
  `autoConnect`; 1.2 adds `adapter` (`Hallow VPN` or `HallowNordLynx` while connected), `protocolChoice` and `killSwitchUpgrade`,
  and `protocol` can be `NordLynx`; 1.2.6 adds `nextProtocol`, `needsUac` (`connect` / `disconnect`), `target` and `windowsLogin`;
  never an address, a Wi-Fi name, the credentials, the access token or the key; the pipe also has `protocol [auto|nordlynx|ikev2]`
  and, from 1.2.6, `connect <target> --keep-target`),
  Hallow Hub's tray menu (Hub 2.13+ lists any app answering `menu`), the Hallow accent and **light / dark mode** from
  `%APPDATA%\Hallow\theme.json` (or its own Look setting), crash reports kept on this PC, and the GitHub updater (checks the
  download's SHA-256).

  ![Light mode (made-up data)](docs/connect-light.png)

## Limits (honest)

- **Split tunnelling is route-based, not per app** (see above). With "Only these", DNS lookups use your normal connection.
- **Kill switch**: Windows Firewall has no rule order and a block always wins over an allow, so it's done by blocking everything
  else. IKEv2 (UDP 500 / 4500) and NordLynx (UDP 51820) can reach **any** address: limiting them to the server in use would mean
  changing the rules - and a UAC prompt - on every server change. Rarer IP protocols (not TCP / UDP / ICMP) aren't blocked (IKEv2
  needs ESP; one rule per protocol would be hundreds). If your network's DNS server is a **public** address (not your router),
  IKEv2 can't look up its server while the kill switch is on - NordLynx connects by address, or set that network's DNS to automatic.
  Mobile-broadband (cellular) adapters aren't covered or tested (from 1.8 Hallow VPN says so when this PC has one). It works only while Windows Firewall is on. While it's installed,
  **no VPN = no internet** - so "disconnect while gaming" becomes "low-ping server", and Home mode needs it removed first.
- **NordLynx asks Windows (UAC) on every connect and disconnect** - WireGuard's tunnels are Windows services, and Hallow apps don't
  install a service of their own. So while a game runs Hallow VPN never starts, switches or pauses NordLynx (it waits), game modes
  don't apply while NordLynx is connected, and *Automatic* uses IKEv2 for anything Hallow VPN does by itself. WireGuard's own
  no-admin option (`HKLM\Software\WireGuard\LimitedOperatorUI` = 1 plus the "Network Configuration Operators" group) is a system
  change that only covers WireGuard's own window, so Hallow VPN only explains it. If Windows' prompt is approved with **another**
  account, the key (DPAPI, your account) can't be read: NordLynx needs your own account to be an administrator.
- **NordLynx** always tunnels everything (split tunnel "Only these" is IKEv2's). The WireGuard installer's hash list is fetched
  over HTTPS and, from 1.8, must carry WireGuard's signify signature (Ed25519, its release key); the Authenticode check follows.
- **DNS**: Windows may still send a lookup to another network's DNS (your router) as a fallback if Nord's DNS is slow - that's
  Windows' smart multi-homed name resolution, and turning it off is a Group Policy that needs admin, so Hallow VPN doesn't. The
  leak test says so when it applies. The phonebook keys take effect on the next connect.
- **IPv6** isn't carried by Nord's IKEv2; Hallow VPN warns instead of changing your adapters. The kill switch blocks public IPv6.
- **Leak test**: it can't test WebRTC (a browser thing). "Show my real IP" doesn't work while the kill switch is on - that's the
  kill switch working.
- **Connection test**: whether UDP 500 / 4500 get through can only be seen by connecting (error 809 means they don't); the checks
  stop at "the server resolves and answers a ping".
- **Untrusted Wi-Fi** is read every 5 seconds while Hallow VPN runs; only the Wi-Fi name and whether it has a password.
- Quitting Hallow VPN leaves the VPN connection as it is (Windows keeps it). Auto-reconnect and game awareness only work while
  Hallow VPN runs.
- Hallow VPN isn't made by or affiliated with Nord Security.

## Install

1. Download `Hallow.VPN.zip` from the [latest release](https://github.com/Dom428/hallow-vpn/releases/latest).
2. Right-click the zip > Properties > tick **Unblock** > OK, then Extract All.
3. Double-click `INSTALL.bat` (no admin needed). It installs to `%LOCALAPPDATA%\Programs\Hallow VPN` with Start menu and
   Desktop shortcuts and an entry in Windows' Apps list. Settings live in `%APPDATA%\HallowVPN`. Uninstalling removes the
   "Hallow VPN" connection and offers to remove the kill switch.

Or install it from [Hallow Setup](https://github.com/Dom428/hallow-setup).

## Build

Built with the C# compiler that ships with Windows (.NET Framework 4.8): run `build.ps1` (`build.ps1 -Tests` also builds
`tests\VpnTests.exe`). WPF in code, `src\Theme.xaml` embedded (light mode swaps its values). `HallowVPN.exe --snap <folder>`
renders every page in dark and light with made-up data.

Tests (`tests\VpnTests.exe`): Nord API parsing from fixtures (one is a real answer saved once), picking, the 3-hour cache,
split-tunnel parsing and the profile script, DPAPI storage and crash-report blanking, the kill switch rules (built, never added),
the certificate check (with certificates made up in memory), Tailscale parsing, game modes, light / dark contrast, and the family
pipe of a test copy where the VPN layer, firewall, Tailscale and games are **fakes**. 1.1 adds the phonebook DNS edit (on temp
copies only), P2P parsing (a real P2P answer and Nord's group list saved once), the leak verdict, untrusted networks, the checks
of "Fix my connection", and in the test copy: `connect p2p`, the leak test, auto-connect on open Wi-Fi (fake network), the setup
test and the profile repair. The only real calls are read-only: `RasEnumConnections`, `RasDial` against an empty test phonebook
(no entry, nothing dialled), `RasGetConnectionStatistics` with no connection, the firewall rule list, the certificate store,
`tailscale status --json`, the network interfaces and their metrics, and the Native Wifi current connection (the name is never printed).
1.2 adds BLAKE2b (RFC 7693's vectors), WireGuard's published list (saved once) and the installer checks (made-up files with a fake
signer, plus - when given - the real installer downloaded once and **never run**), the NordLynx key in DPAPI and its `.conf` (with
injection refused), Nord's WireGuard keys from a saved public answer (the credentials endpoint is never called - a fake answers), the
v2 kill switch rules (built and compared, never added), the elevated helper refusing anything odd, and in the test copy: NordLynx
connect / status / leak test / health with a fake tunnel, no game-time reconnects, Automatic choosing IKEv2 for auto-connects, and
the kill switch upgrade with a fake firewall. 1.2.6 adds `needsUac` for every state, `--keep-target` parsing, picking Windows'
sign-in box from made-up window lists (a test copy never starts rasphone or msiexec), the installer's folder and clean-up (temp
files), and in the test copy: `nextProtocol` / `needsUac` / `target` / `windowsLogin` while off, connected over IKEv2 and over
NordLynx (fake tunnel), and `connect ... --keep-target` leaving the remembered target alone. 1.7 adds the land converter on made-up GeoJSON (holes, MultiPolygons, the text form and
broken files), the built-in map (land where it should be, the Natural Earth credit), a place for every country with a flag, the map
views, Recents, Statistics (days, the week, pruning, data differences), Search, the tray dot and tooltip, settings round trips and
1.6 files, and snap-mode controllers recording Recents and game pauses. 1.7.1 adds the Connection page's layout rules at 1080 window sizes
(inside the window, nothing overlapping, the map's 2.5 : 1 shape, side by side from 1040 px of content, the status on screen at
960 x 600), the map's hit-testing (nearest dot within a fingertip's radius, the sea, close dots, zoomed views, the connected server)
and the real page in a snap-mode controller: picks follow between the map and the list, a double-click in either connects (the
fake VPN layer), and nothing connects while busy. 1.8 adds Ed25519 (RFC 8032's vectors), the signify check of the saved `latest.sig`
and changed copies of it, and mobile broadband on made-up adapters (the notes, Fix my connection, the leak test and the Kill switch
page in a snap-mode controller). The test run stops itself after 5 minutes.

`tools\make-world.ps1 -GeoJson <ne_50m_admin_0_countries.geojson>` rebuilds `src\map\world.txt` (the country shapes);
`tools\make-land.ps1 -GeoJson <ne_110m_land.geojson>` rebuilds `src\map\land.txt` (the map's land dots) from Natural Earth's file;
`build.ps1` embeds it when it's there (without it the map draws a plain latitude / longitude grid).

## Credits

World map: made with [Natural Earth](https://www.naturalearthdata.com) (1:50m countries and 1:110m land, public domain), built into the app.

Flags: [flagcdn.com](https://flagcdn.com) (country flags are public domain), built into the app.

Icons: [Font Awesome Free](https://fontawesome.com) 7.3.1 by Fonticons, Inc., licensed CC BY 4.0 - see `FontAwesome-LICENSE.txt`.
NordVPN is a trademark of Nord Security; Hallow VPN only uses your own subscription through Nord's manual-setup credentials.
