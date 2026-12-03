# README ve site için ekran görüntüleri. Program ekran dışında açılır, kendini çizer ve kapanır.
#   ./tools/capture.ps1
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$exe = Join-Path $root 'bin\Fanatic.exe'
$assets = Join-Path $root 'assets'
# FANATIC_LANG=tr ise README.tr.md'nin tr- önekli dosyaları yazılır (İngilizceler ezilmez).
$prefix = if ($env:FANATIC_LANG -eq 'tr') { 'tr-' } else { '' }
Start-Process $exe -ArgumentList '--capture', "`"$assets\${prefix}screenshot.png`"", 'fan', '20' -Wait
Start-Process $exe -ArgumentList '--capture', "`"$assets\${prefix}screenshot-updates.png`"", 'updates', '12' -Wait
Start-Process $exe -ArgumentList '--capture', "`"$assets\${prefix}screenshot-system.png`"", 'system', '4' -Wait
Start-Process $exe -ArgumentList '--capture', "`"$assets\${prefix}screenshot-power.png`"", 'power', '3' -Wait
Start-Process $exe -ArgumentList '--capture', "`"$assets\${prefix}screenshot-light.png`"", 'light', '3' -Wait
Write-Host 'assets/screenshot.png ve assets/screenshot-updates.png güncellendi.'
