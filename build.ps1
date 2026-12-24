# Builds HallowVPN.exe with the C# compiler that ships with Windows (.NET Framework 4.8) - nothing to install.
#   .\build.ps1          the app
#   .\build.ps1 -Tests   also tests\VpnTests.exe (unit tests with fakes: Nord API fixtures, a fake VPN layer, fake firewall, fake
#                        Tailscale, fake games; and the family pipe of a test copy with all of those faked)
param([switch]$Tests)
$ErrorActionPreference = 'Stop'
$fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$wpf = "$fw\WPF"
$src = Join-Path $PSScriptRoot 'src'
$out = Join-Path $PSScriptRoot 'HallowVPN.exe'
$refs = "$wpf\PresentationFramework.dll", "$wpf\PresentationCore.dll", "$wpf\WindowsBase.dll", "$wpf\UIAutomationProvider.dll", "$wpf\UIAutomationTypes.dll", "$fw\System.Xaml.dll",
    "$fw\System.Windows.Forms.dll", "$fw\System.Drawing.dll", "$fw\System.Runtime.Serialization.dll", "$fw\System.Core.dll",
    "$fw\System.IO.Compression.dll", "$fw\System.IO.Compression.FileSystem.dll", "$fw\System.Web.Extensions.dll", "$fw\System.Xml.dll", "$fw\System.Security.dll", "$fw\System.ServiceProcess.dll", "$fw\System.Numerics.dll"
$common = @('/nologo', '/optimize+', "/win32icon:$src\hallow.ico", "/resource:$src\Theme.xaml,HallowVPN.Theme.xaml") + ($refs | ForEach-Object { "/reference:$_" })
# country flags (flagcdn.com, 40 px wide PNGs) -> HallowVPN.Flags.<code>.png
$common += Get-ChildItem (Join-Path $src 'flags') -Filter *.png -ErrorAction SilentlyContinue | ForEach-Object { "/resource:$($_.FullName),HallowVPN.Flags.$($_.BaseName.ToLowerInvariant()).png" }
# 1.7: the world map's land dots (tools\make-land.ps1, made with Natural Earth) -> HallowVPN.Land.txt; without it the map draws a lat / long grid
$land = Join-Path $src 'map\land.txt'
if (Test-Path $land) { $common += "/resource:$land,HallowVPN.Land.txt" }
# 1.9: the country shapes (tools\make-world.ps1, made with Natural Earth) -> HallowVPN.World.txt; without it the map draws the land dots
$world = Join-Path $src 'map\world.txt'
if (Test-Path $world) { $common += "/resource:$world,HallowVPN.World.txt" }
$files = Get-ChildItem $src -Filter *.cs | ForEach-Object FullName
& "$fw\csc.exe" @($common + @('/target:winexe', "/out:$out") + $files)
if ($LASTEXITCODE -ne 0) { throw "Build failed" }
"Built $out ($([math]::Round((Get-Item $out).Length / 1KB)) KB)"
if ($Tests) {
    $t = Join-Path $PSScriptRoot 'tests\VpnTests.exe'
    & "$fw\csc.exe" @($common + @('/target:exe', "/out:$t", '/main:HallowVPN.Tests.Run') + $files + (Get-ChildItem (Join-Path $PSScriptRoot 'tests') -Filter *Tests.cs | ForEach-Object FullName))
    if ($LASTEXITCODE -ne 0) { throw "Test build failed" }
    "Built $t"
}
