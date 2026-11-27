# Fanatic derleme betiği. Windows'taki hazır C# derleyicisini kullanır, hiçbir şey kurmaz.
#   ./build.ps1         -> bin/Fanatic.exe ve bin/Tests.exe
#   ./build.ps1 -Run    -> derler ve testleri çalıştırır
param([switch]$Run)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$bin = Join-Path $root 'bin'
New-Item -ItemType Directory -Force $bin | Out-Null

$refs = @('/r:System.dll', '/r:System.Core.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll',
          '/r:System.Management.dll', '/r:System.Web.Extensions.dll')
$common = @('/nologo', '/optimize+', '/codepage:65001') + $refs

$program = Join-Path $root 'src\Program.cs'
$lib = @(Get-ChildItem -Recurse (Join-Path $root 'src') -Filter *.cs | Where-Object { $_.FullName -ne $program } | ForEach-Object { $_.FullName })
$tests = @(Get-ChildItem (Join-Path $root 'tests') -Filter *.cs | ForEach-Object { $_.FullName })

function Invoke-Csc($argList) {
    & $csc @argList
    if ($LASTEXITCODE -ne 0) { Write-Host 'DERLEME HATASI' -ForegroundColor Red; exit 1 }
}

if (Test-Path $program) {
    $app = $common + @('/target:winexe', "/out:$bin\Fanatic.exe")
    $manifest = Join-Path $root 'app.manifest'
    $icon = Join-Path $root 'assets\fanatic.ico'
    if (Test-Path $manifest) { $app += "/win32manifest:$manifest" }
    if (Test-Path $icon) { $app += "/win32icon:$icon" }
    Invoke-Csc ($app + $lib + $program)
}

Invoke-Csc ($common + @('/target:exe', "/out:$bin\Tests.exe") + $lib + $tests)

if ($Run) {
    Push-Location $root
    try { & "$bin\Tests.exe"; $code = $LASTEXITCODE } finally { Pop-Location }
    exit $code
}
