# README ve site için ekran görüntüleri. Program ekran dışında açılır, kendini çizer ve kapanır.
#   ./tools/capture.ps1
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$exe = Join-Path $root 'bin\Fanatic.exe'
$assets = Join-Path $root 'assets'
Start-Process $exe -ArgumentList '--capture', "`"$assets\screenshot.png`"", 'fan', '20' -Wait
Start-Process $exe -ArgumentList '--capture', "`"$assets\screenshot-updates.png`"", 'updates', '12' -Wait
Start-Process $exe -ArgumentList '--capture', "`"$assets\screenshot-system.png`"", 'system', '4' -Wait
Start-Process $exe -ArgumentList '--capture', "`"$assets\screenshot-power.png`"", 'power', '3' -Wait
Start-Process $exe -ArgumentList '--capture', "`"$assets\screenshot-light.png`"", 'light', '3' -Wait
Write-Host 'assets/screenshot.png ve assets/screenshot-updates.png güncellendi.'
