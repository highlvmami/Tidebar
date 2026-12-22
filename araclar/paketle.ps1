# Kurulum dosyasını ve güncelleme paketlerini üretir.
param(
    [string]$Cikti = (Join-Path $PSScriptRoot '..\yayin'),
    # Yalnızca güncelleme denemesi: kaynağı yerel klasör olan, kısayol oluşturmayan paket.
    [switch]$Deneme,
    [string]$Surum
)
$ErrorActionPreference = 'Stop'
$kok = Split-Path $PSScriptRoot
if (-not $Surum) { $Surum = ([xml](Get-Content -Raw (Join-Path $kok 'Directory.Build.props'))).Project.PropertyGroup.Version }
$dosyalar = Join-Path $kok "artifacts\$Surum"
if (Test-Path $dosyalar) { Remove-Item $dosyalar -Recurse -Force }
New-Item -ItemType Directory -Force $Cikti, $dosyalar | Out-Null
Push-Location $kok
try {
    dotnet tool restore
    if ($LASTEXITCODE) { throw 'Araçlar kurulamadı.' }
    dotnet publish src/Tidebar.App -c Release -r win-x64 --no-self-contained -o $dosyalar "-p:Version=$Surum" -p:DebugType=none "-p:PathMap=$kok=/_/" "-p:YerelGuncelleme=$($Deneme.ToString().ToLower())"
    if ($LASTEXITCODE) { throw 'Derleme başarısız.' }
    Copy-Item LICENSE, THIRD-PARTY-NOTICES.md $dosyalar
    $vpk = @('pack', '--packId', 'Tidebar', '--packTitle', 'Tidebar', '--packAuthors', 'Muhammet Oruçoğlu', '--packVersion', $Surum,
        '--packDir', $dosyalar, '--mainExe', 'TidebarApp.exe', '--icon', 'assets/logo.ico', '--framework', 'net10.0-x64-desktop', '--outputDir', $Cikti)
    if ($Deneme) { $vpk += '--shortcuts', '""' }
    else {
        $not = Join-Path $dosyalar '..\notlar.md'
        & "$PSScriptRoot\notlar.ps1" $Surum | Out-File $not -Encoding utf8
        $vpk += '--releaseNotes', $not
    }
    dotnet vpk @vpk
    if ($LASTEXITCODE) { throw 'Paketleme başarısız.' }
}
finally { Pop-Location }
