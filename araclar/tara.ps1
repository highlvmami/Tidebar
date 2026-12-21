# Push öncesi tarama: git'e eklenmiş dosyalarda anahtar, token, parola ve kişisel yol arar.
# Kullanım: powershell -File araclar/tara.ps1
$desenler = @(
    'gh[pousr]_[A-Za-z0-9]{20,}', 'github_pat_[A-Za-z0-9_]{20,}', 'sk-[A-Za-z0-9_-]{20,}',
    'AKIA[0-9A-Z]{16}', 'AIza[0-9A-Za-z_-]{30,}', 'BEGIN [A-Z ]*PRIVATE KEY',
    '(password|parola|secret|api_?key|token) *[:=] *["''][^"'']{6,}["'']',
    '[A-Za-z]:[\\/]+Users[\\/]+[A-Za-z0-9]', '[A-Za-z0-9._-]+@(gmail|hotmail|outlook|icloud)\.com'
)
$argumanlar = @('grep', '--cached', '-nIiE')
foreach ($d in $desenler) { $argumanlar += '-e'; $argumanlar += $d.Replace('"', '\"') }
$argumanlar += @('--', '.', ':!araclar/tara.ps1')
& git @argumanlar
switch ($LASTEXITCODE) {
    0 { Write-Host 'Şüpheli satır bulundu, push yapma.'; exit 1 }
    1 { Write-Host 'Temiz.'; exit 0 }
    default { Write-Host 'Tarama çalışmadı.'; exit 2 }
}
