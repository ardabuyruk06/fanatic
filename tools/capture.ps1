# README ve site için ekran görüntüleri. Program ekran dışında açılır, kendini çizer ve kapanır.
#   ./tools/capture.ps1
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$exe = Join-Path $root 'bin\Pervane.exe'
$assets = Join-Path $root 'assets'
Start-Process $exe -ArgumentList '--capture', "`"$assets\screenshot.png`"", 'fan', '20' -Wait
Start-Process $exe -ArgumentList '--capture', "`"$assets\screenshot-updates.png`"", 'updates', '12' -Wait
Write-Host 'assets/screenshot.png ve assets/screenshot-updates.png güncellendi.'
