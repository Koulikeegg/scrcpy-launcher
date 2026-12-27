# Build ScrcpyLauncher.exe with the .NET Framework C# compiler that ships with Windows.
# No Visual Studio or SDK is required. Keep this file ASCII-only so Windows PowerShell 5.1 reads it correctly.
$ErrorActionPreference = 'Stop'
$dir = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) {
    throw "csc.exe not found: $csc (Windows .NET Framework 4.x is required)"
}
$out = Join-Path $dir 'ScrcpyLauncher.exe'
$manifest = Join-Path $dir 'app.manifest'
$icon = Join-Path $dir 'app.ico'
$sources = @('Program.cs', 'Theme.cs', 'Controls.cs', 'PhoneOps.cs', 'LauncherForm.cs', 'ThemeEditorForm.cs', 'FileTransferForm.cs', 'NetworkDiagForm.cs') | ForEach-Object { Join-Path $dir $_ }
$argsList = @(
    '/nologo',
    '/target:winexe',
    '/optimize+',
    '/codepage:65001',
    "/win32manifest:$manifest",
    "/win32icon:$icon",
    "/out:$out",
    '/r:System.dll',
    '/r:System.Core.dll',
    '/r:System.Drawing.dll',
    '/r:System.Windows.Forms.dll'
) + $sources
& $csc @argsList
if ($LASTEXITCODE -ne 0) {
    throw "Build failed, csc exit code $LASTEXITCODE"
}
Write-Host "Built: $out"
