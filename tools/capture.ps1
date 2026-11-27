# Pervane penceresinin ekran görüntüsünü alır (README ve site için).
#   ./tools/capture.ps1 -Out assets/screenshot.png [-Tab Updates] [-Wait 6]
param([string]$Out = 'assets/screenshot.png', [string]$Tab = 'Fan', [int]$Wait = 6)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing, System.Windows.Forms
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class Win {
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int a, out RECT r, int s);
}
'@
[Win]::SetProcessDPIAware() | Out-Null

$root = Split-Path $PSScriptRoot -Parent
$p = Start-Process (Join-Path $root 'bin\Pervane.exe') -PassThru
try {
    for ($i = 0; $i -lt 50 -and $p.MainWindowHandle -eq 0; $i++) { Start-Sleep -Milliseconds 200; $p.Refresh() }
    $h = $p.MainWindowHandle
    [Win]::SetForegroundWindow($h) | Out-Null
    if ($Tab -eq 'Updates') {
        Start-Sleep -Milliseconds 800
        $r = New-Object Win+RECT; [Win]::DwmGetWindowAttribute($h, 9, [ref]$r, 16) | Out-Null
        $scale = [System.Drawing.Graphics]::FromHwnd([IntPtr]::Zero).DpiX / 96
        [System.Windows.Forms.Cursor]::Position = New-Object System.Drawing.Point(($r.R - [int](95 * $scale)), ($r.T + [int](75 * $scale)))
        Add-Type @'
using System.Runtime.InteropServices;
public static class Mouse { [DllImport("user32.dll")] public static extern void mouse_event(int f, int x, int y, int d, int e); }
'@
        [Mouse]::mouse_event(2, 0, 0, 0, 0); [Mouse]::mouse_event(4, 0, 0, 0, 0)
    }
    Start-Sleep -Seconds $Wait
    $r = New-Object Win+RECT
    [Win]::DwmGetWindowAttribute($h, 9, [ref]$r, 16) | Out-Null
    $bmp = New-Object System.Drawing.Bitmap ($r.R - $r.L), ($r.B - $r.T)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.CopyFromScreen($r.L, $r.T, 0, 0, $bmp.Size)
    $path = Join-Path $root $Out
    New-Item -ItemType Directory -Force (Split-Path $path) | Out-Null
    $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    Write-Host "Kaydedildi: $path ($($bmp.Width)x$($bmp.Height))"
} finally {
    if (-not $p.HasExited) { $p.CloseMainWindow() | Out-Null; Start-Sleep -Milliseconds 500; if (-not $p.HasExited) { $p.Kill() } }
}
