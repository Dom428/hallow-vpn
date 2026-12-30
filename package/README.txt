HALLOW VPN - a game-aware VPN client for your NordVPN subscription

Uses your EXISTING NordVPN subscription through Windows' own IKEv2 VPN client. No NordVPN app, no
drivers, nothing else to download, no admin for everyday use.

HOW TO INSTALL
1. Right-click the zip > Properties > tick "Unblock" > OK
2. Right-click the zip > Extract All
3. Double-click INSTALL.bat (no admin needed)

FIRST TIME (the First-run setup screen walks you through it)
1. Paste your Nord SERVICE credentials. They are NOT your Nord login: on nordaccount.com go to
   NordVPN > "Set up NordVPN manually" and copy the Service credentials. They're kept encrypted
   (Windows DPAPI) for your Windows user only, never logged.
2. Click "Install Nord's certificate". Hallow VPN downloads NordVPN's root certificate from Nord,
   checks it and shows its fingerprint; Windows then asks for permission (UAC) because it's a
   system change. Without it, connecting fails with error 13801.
3. Click "Test connection to Fastest". Pass = you're done. Fail = click "Fix my connection".

WHAT IT DOES
- Servers from Nord's public server list (IKEv2 only), cached and refreshed at most every 3 hours,
  with the load and a ping this PC measures. Fastest, by country, favourites, Best for gaming.
- Status: server, connected time, public IP (Nord's IP check, only while connected).
- Auto-reconnect when the connection drops.
- Split tunnel: everything, only some addresses / websites, or everything except games.
- Gaming: while Delta Force, Discovery, your extra games or the game Hallow Hub says you're
  playing runs, it can disconnect (and reconnect after) or move to a low-ping server. It never
  pops anything up during a game.
- Kill switch (optional, asks Windows): firewall rules that block traffic outside the VPN.
- NordLynx (optional): Nord's WireGuard through the official WireGuard for Windows.
- Home: route through a computer at home with Tailscale (if Tailscale is installed).
- Hallow family: Hallow Hub's tray menu lists it, the Hallow accent, light / dark, status for
  other apps (Hallow Torrents can read it).

GOOD TO KNOW (honest limits)
- Split tunnelling is by ADDRESS, not by app: Windows' built-in VPN client splits by routes, and
  per-app splitting needs a network driver, which Hallow VPN doesn't install. "Everything except
  games" works by pausing the VPN while a game runs.
- The kill switch is Windows Firewall rules (block TCP / UDP / ICMP to public addresses on Wi-Fi and
  wired, except IKEv2's UDP 500 / 4500, NordLynx's UDP 51820, and DNS only to NordVPN's DNS servers;
  all public IPv6 is blocked). Rarer IP protocols aren't blocked, it
  needs Windows Firewall on, and while it's installed no VPN = no internet. Installing and removing
  it asks Windows for permission (UAC).
- NordLynx asks Windows (UAC) on every connect and disconnect, so Hallow VPN never starts or
  switches it by itself during a game, and game modes don't apply while it's connected.
- Home mode uses your home connection: it doesn't hide your traffic from your home internet
  provider.
- Quitting Hallow VPN leaves the VPN connection as it is (Windows keeps it).
- Nothing is sent anywhere except to Nord (server list, IP check, the VPN itself), the servers it
  pings, and GitHub for updates. Crash reports stay on this PC and never contain your credentials.

WHAT'S NEW IN 1.10 - A NEW LOOK
- Neutral black or clean white, rounder corners, the pages as icons in a slim bar on the left (hover for the name).

WHAT'S NEW IN 1.9 - A REAL WORLD MAP
- The Connection page draws every country as a solid shape with a thin border instead of dots. The server's country is lit
  green, yours is a shade lighter, and the one you pick is tinted.
- Switches, tabs and option buttons work for screen readers and other accessibility tools.

WHAT'S NEW IN 1.8
- Installing WireGuard (for the fast tunnel): WireGuard's list of installers must now carry
  WireGuard's own signature (signify / Ed25519, its release key) before anything is downloaded.
  The hash and the WireGuard LLC signature checks still follow.
- Mobile broadband: the kill switch covers Wi-Fi and wired only. If this PC has a mobile-broadband
  (cellular) adapter, the Kill switch page, Fix my connection and the leak test now say so, with
  what to do while you rely on the kill switch.

WHAT'S NEW IN 1.7.2
- Fixed: the server ping could leave a failed connection attempt behind that turned into a crash report (a slow server, after the 1.2-second wait).

WHAT'S NEW IN 1.7.1 - THE CONNECTION PAGE USES THE WHOLE WINDOW
- The map fills the window's width and keeps its shape (the whole world, centred); a bigger window
  gets a bigger map, maximized nothing is left empty.
- The status and a new Locations list sit beside the map on a wide window and under it on a narrow
  one; at the smallest window the big Connect button is still on screen.
- Click or tap a dot on the map to pick that country (its name shows when you point at it);
  double-click connects - the same as double-clicking it in the Locations list. Keyboard: Tab into
  the list, arrow keys move, Enter connects.

WHAT'S NEW IN 1.7 - A CONNECTION PAGE THAT FEELS LIKE A VPN APP
- A world map card: a dot for each country with servers, the server you're on lit up, and a line
  from your country (only the country, from Windows' region setting - nothing is looked up). The map
  is built in (made with Natural Earth, public domain); nothing is downloaded.
- Over it: Protected / Not protected / Connecting..., the flag, country and city, one big Connect
  or Disconnect, and small chips (Best for gaming, tunnel, server, time, ping).
- Search all locations: countries, cities and servers; Enter connects to the first one.
- Recents: Quick connect and the last six places you connected to (right-click or "..." removes one).
- Statistics: time protected, data, average ping and game pauses - measured on this PC, kept on
  this PC only (14 days).
- Details (one click): public IP, tunnel, load, health and the leak test, as before.
- Round flags on the Servers page; the tray icon has a coloured dot (green = protected).

WHAT'S NEW IN 1.6 - THREAT PROTECTION: THREE MORE CHOICES
- "Ads, trackers, malware and adult sites - family filter" (AdGuard DNS Family): the independent filter plus adult sites.
- "Malware only" lets you pick the service inside its card: Quad9 (as before) or Cloudflare (often faster for games).
- Custom: your own DNS service's IPv4 address(es) - a NextDNS / Control D profile or any resolver. Only public addresses are
  accepted (an address on your own network would go around the VPN tunnel). "Test it" sends one lookup, only when you click it.
- Your saved choice doesn't change, and new installs still start Off.

WHAT'S NEW IN 1.5 - A TIDIER THREAT PROTECTION PAGE
- The choices are named by what they do: Off, "Ads, trackers and malware - independent filter" (AdGuard DNS, Recommended)
  and "Malware only" (Quad9). Service names and addresses are under "Details" on the page and in Settings > About.
- If you turn on Threat Protection in NordVPN's own app, set this to Off so two filters don't overlap.
- Your saved choice doesn't change, and new installs still start Off.

WHAT'S NEW IN 1.4.2
- Update prompts show the full version number (e.g. v1.4.1).

WHAT'S NEW IN 1.4.1 - CLEANER WORDING
- Cleaner wording: Hallow's own names on everyday screens; the parts that power it are listed under Settings > About

WHAT'S NEW IN 1.4 - A CLEANER, CALMER LOOK
- A cleaner, calmer look matching Hallow Hub: the main pages are text tabs along the top, the rest are in the "..." menu,
  Settings is behind the gear, and whether you're connected is always in the top bar. One big Connect / Disconnect.
- Nothing else changed: connecting, the kill switch, Threat protection and their defaults work exactly as before.

WHAT'S NEW IN 1.3 - THREAT PROTECTION, WITH NO DRIVER
- A new Threat protection page: while connected, block ads, trackers and malware sites in every app (AdGuard DNS) or malware only (Quad9) - with no driver and no admin. Off (NordVPN's DNS) by default.
- Lookups stay inside the VPN tunnel; the kill switch and leak test work as before.

WHAT'S NEW IN 1.2.7
- Percentages read 45% instead of 45 %.

WHAT'S NEW IN 1.2.6 - the sign-in box in front
- "Sign in through Windows" now brings Windows' box in front of Hallow VPN (it opened behind it). Once Windows has
  your Nord login saved, the Connection page says so and the one-time note goes away.
- For Hallow Remote and Hub: status.json says which protocol the next connect uses and whether connect / disconnect
  ask Windows (UAC); the pipe can connect once without changing your remembered server ("--keep-target").
- The WireGuard installer is downloaded into your Downloads folder (where Windows Installer can read it) and deleted
  after the install. If it fails, the message shows where Windows Installer's log is.

WHAT'S NEW IN 1.2.5 - Nord accepts the login
- Fixed error 691 with correct credentials: Nord's login is EAP, and for EAP Windows only uses a login it saved itself.
  One-time step: Connection page > "Sign in through Windows" (paste the same service login, keep Save ticked).
  After that Hallow VPN connects, reconnects and auto-connects by itself. Windows keeps the login encrypted for you.

WHAT'S NEW IN 1.2.4 - Nord's encryption
- Fixed error 13868: Windows offers old encryption by default and Nord's servers refuse it. The "Hallow VPN"
  connection now uses AES-256-GCM, SHA-256 and DH group 14 (set on every connect, no admin).
- Spaces copied along with the service password are removed (they gave error 691).

WHAT'S NEW IN 1.2.3 - flags
- Countries and servers show their flag instead of a two-letter code (hover for the code). The flags are built in,
  nothing is downloaded while you use the app.

WHAT'S NEW IN 1.2.2 - the first connect works (really)
- Fixed: the script that creates the "Hallow VPN" connection reached PowerShell with an invisible byte-order mark
  in front, so its first line failed and Windows never got the request ("Windows couldn't set up the VPN profile:"
  with no reason). It's handed to PowerShell a safer way now, and an error always says why.
- Server list: the "best for gaming" / "P2P" badges wrap to a new line instead of being cut off.

WHAT'S NEW IN 1.2.1 - the first connect works
- Fixed: Windows refused to create the "Hallow VPN" connection ("conflicting PPP Tunnel types"), so Connect and
  Test connection never dialled. Two on/off settings were passed to PowerShell the wrong way; found on a real PC.

WHAT'S NEW IN 1.2 - NordLynx, and a tighter kill switch
- NordLynx (Nord's WireGuard) next to IKEv2, through the official WireGuard for Windows. Protocol:
  Automatic / NordLynx / IKEv2 (NordLynx page). "Install WireGuard" downloads the official installer
  from download.wireguard.com only when you click, checks WireGuard's published hash and its
  WireGuard LLC signature, then Windows asks. Paste a Nord ACCESS TOKEN once for your NordLynx key
  (kept encrypted for your Windows user). Each NordLynx connect / disconnect asks Windows (UAC):
  WireGuard's tunnels are Windows services. Never during a game.
- Kill switch 1.2: DNS only to NordVPN's DNS servers, all public IPv6 blocked, NordLynx allowed.
  Had the 1.0 kill switch? Click "Upgrade kill switch" (Windows asks once).

WHAT'S NEW IN 1.1 - first connect just works, and nothing leaks
- First-run setup: credentials, Nord's certificate, then a test connection - each with a green
  tick or a plain-English fix.
- Fix my connection: checks everything in order and offers the repairs that need no admin.
- DNS leak protection: the "Hallow VPN" connection uses NordVPN's DNS and asks it first (no admin;
  only that entry of your own phonebook is changed, after a backup).
- Leak test while connected (public IP, DNS, an IPv6 warning). Your real IP only when you click.
- Auto-connect: at sign-in, and on Wi-Fi you don't trust (open Wi-Fi is never trusted).
- Best for torrents: Nord's P2P servers ("connect p2p" for Hallow Torrents).
- Connection health: data up / down, live ping, and a hint when the server is slow.

WHAT'S NEW IN 1.0
- The first version: Nord servers (fastest, by country, favourites, best for gaming), connect
  through Windows' IKEv2, auto-reconnect, split tunnel, game awareness, kill switch, Home mode
  (Tailscale) and the family link.

CREDITS
World map: made with Natural Earth (https://www.naturalearthdata.com) - 1:50m countries and 1:110m land, public domain.
Icons: Font Awesome Free 7.3.1 by Fonticons, Inc. (https://fontawesome.com), licensed CC BY 4.0 - see FontAwesome-LICENSE.txt.
Hallow VPN isn't made by or affiliated with Nord Security; NordVPN is their trademark.
