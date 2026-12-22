# Yeni sürüm hazırlar: numarayı Directory.Build.props'a yazar, "Yayımlanmadı" notlarını o sürüme taşır.
# Etiket atmaz ve pushlamaz. Kullanım: ./araclar/surum.ps1 0.2.0
param([Parameter(Mandatory)][ValidatePattern('^\d+\.\d+\.\d+(-beta\.\d+)?$')][string]$Surum)
$ErrorActionPreference = 'Stop'
$utf8 = New-Object Text.UTF8Encoding $false
$kok = Split-Path $PSScriptRoot
$props = Join-Path $kok 'Directory.Build.props'
$log = Join-Path $kok 'CHANGELOG.md'
$p = [IO.File]::ReadAllText($props)
$c = [IO.File]::ReadAllText($log)
if ($c.Contains("## [$Surum]")) { throw "$Surum zaten CHANGELOG.md içinde var." }
$baslik = "## [Yay$([char]0x131)mlanmad$([char]0x131)]"
if (-not $c.Contains($baslik)) { throw 'CHANGELOG.md içinde yayımlanmamış bölüm yok.' }
$nl = if ($c.Contains("`r`n")) { "`r`n" } else { "`n" }
[IO.File]::WriteAllText($props, ($p -replace '<Version>[^<]*</Version>', "<Version>$Surum</Version>"), $utf8)
[IO.File]::WriteAllText($log, $c.Replace($baslik, "$baslik$nl$nl## [$Surum] - $(Get-Date -Format yyyy-MM-dd)"), $utf8)
"$Surum hazır. Değişiklikleri gözden geçir, commit at, sonra v$Surum etiketini pushla."
