# CHANGELOG.md içinden tek bir sürümün bölümünü yazar. GitHub Release açıklaması da uygulama içi notlar da aynı bölümden gelir.
param([Parameter(Mandatory)][string]$Surum)
$ErrorActionPreference = 'Stop'
$metin = [IO.File]::ReadAllText((Join-Path $PSScriptRoot '..\CHANGELOG.md')) -replace "`r", ''
$desen = '(?ms)^## \[' + [regex]::Escape($Surum) + '\][^\n]*\n(.*?)(?=^## \[|\z)'
$e = [regex]::Match($metin, $desen)
if (-not $e.Success) { throw "CHANGELOG.md içinde $Surum bölümü yok." }
$e.Groups[1].Value.Trim()
