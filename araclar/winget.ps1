# winget paket tanimini uretir. Once surum GitHub Releases'ta yayimlanmis olmali, cunku winget dosyayi oradan indirir.
# Kullanim: araclar\winget.ps1 -Kurulum yayin\Tidebar-win-Setup.exe -Surum 0.1.0
param([Parameter(Mandatory)][string]$Kurulum, [Parameter(Mandatory)][string]$Surum, [string]$Cikti = "$PSScriptRoot\..\yayin\winget")
$ErrorActionPreference = 'Stop'
$ozet = (Get-FileHash $Kurulum -Algorithm SHA256).Hash
$ad = Split-Path $Kurulum -Leaf
$kimlik = 'highlvmami.Tidebar'
$ortak = "PackageIdentifier: $kimlik`nPackageVersion: $Surum"
$c = [char]0xE7
$dosyalar = @{
    "$kimlik.yaml" = @"
$ortak
DefaultLocale: tr-TR
ManifestType: version
ManifestVersion: 1.9.0
"@
    "$kimlik.installer.yaml" = @"
$ortak
Platform:
- Windows.Desktop
MinimumOSVersion: 10.0.19045.0
InstallerType: exe
Scope: user
InstallModes:
- interactive
- silent
InstallerSwitches:
  Silent: --silent
  SilentWithProgress: --silent
UpgradeBehavior: install
Dependencies:
  PackageDependencies:
  - PackageIdentifier: Microsoft.DotNet.DesktopRuntime.10
AppsAndFeaturesEntries:
- ProductCode: Tidebar
Installers:
- Architecture: x64
  InstallerUrl: https://github.com/highlvmami/Tidebar/releases/download/v$Surum/$ad
  InstallerSha256: $ozet
ManifestType: installer
ManifestVersion: 1.9.0
"@
    "$kimlik.locale.tr-TR.yaml" = @"
$ortak
PackageLocale: tr-TR
Publisher: highlvmami
PublisherUrl: https://github.com/highlvmami
PackageName: Tidebar
PackageUrl: https://github.com/highlvmami/Tidebar
License: MIT
LicenseUrl: https://github.com/highlvmami/Tidebar/blob/main/LICENSE
ShortDescription: Windows i${c}in dinamik ada, dock ve yan paneller
Tags:
- desktop
- dock
- dynamic-island
- launcher
ReleaseNotesUrl: https://github.com/highlvmami/Tidebar/releases/tag/v$Surum
ManifestType: defaultLocale
ManifestVersion: 1.9.0
"@
    "$kimlik.locale.en-US.yaml" = @"
$ortak
PackageLocale: en-US
ShortDescription: Dynamic island, dock and side panels for Windows
ManifestType: locale
ManifestVersion: 1.9.0
"@
}
$klasor = Join-Path $Cikti $Surum
New-Item -ItemType Directory -Force $klasor | Out-Null
$klasor = (Resolve-Path $klasor).Path
foreach ($d in $dosyalar.Keys) {
    $tur = [regex]::Match($dosyalar[$d], 'ManifestType: (\w+)').Groups[1].Value
    $bas = "# yaml-language-server: `$schema=https://aka.ms/winget-manifest.$tur.1.9.0.schema.json`n`n"
    [IO.File]::WriteAllText((Join-Path $klasor $d), $bas + (($dosyalar[$d] -replace "`r`n", "`n") + "`n"))
}
"Yazildi: $klasor"
"Denetle: winget validate `"$klasor`""
