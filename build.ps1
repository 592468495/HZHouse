$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) {
    throw "找不到 .NET Framework 4.x 编译器: $csc"
}
$src = Join-Path $root 'src'
$dist = Join-Path $root 'dist'
if (-not (Test-Path $dist)) { New-Item -ItemType Directory -Path $dist | Out-Null }
$files = Get-ChildItem -Path $src -Filter *.cs | Sort-Object Name | ForEach-Object { $_.FullName }
$icon = Join-Path $root 'app.ico'
if (-not (Test-Path $icon)) { $icon = Join-Path (Split-Path -Parent $root) 'app.ico' }
$manifest = Join-Path $root 'app.manifest'
$out = Join-Path $dist 'HZHouse.exe'
$cscArgs = @(
    '/nologo',
    '/target:winexe',
    '/platform:x64',
    '/optimize+',
    '/debug-',
    '/r:System.dll',
    '/r:System.Core.dll',
    '/r:System.Drawing.dll',
    '/r:System.Windows.Forms.dll',
    '/r:System.Security.dll',
    '/r:System.ServiceProcess.dll',
    '/r:Microsoft.CSharp.dll',
    "/win32manifest:$manifest",
    "/win32icon:$icon",
    "/out:$out"
) + $files
& $csc @cscArgs
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Write-Host ("构建成功: $out ({0:N0} 字节)" -f (Get-Item $out).Length)
