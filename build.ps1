# Build AutoHideDesktopIcons.exe with the C# compiler shipped in Windows (.NET Framework)
# Usage: powershell -ExecutionPolicy Bypass -File build.ps1

$ErrorActionPreference = "Stop"

$csc64 = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$csc32 = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"

$csc = if (Test-Path $csc64) { $csc64 } elseif (Test-Path $csc32) { $csc32 } else { $null }
if (-not $csc) {
    Write-Host "ERROR: csc.exe (.NET Framework 4.x) not found." -ForegroundColor Red
    exit 1
}

$source = Join-Path $PSScriptRoot "AutoHideDesktopIcons.cs"
$icon = Join-Path $PSScriptRoot "eye.ico"
$output = Join-Path $PSScriptRoot "AutoHideDesktopIcons.exe"

& $csc /nologo /target:winexe /codepage:65001 /optimize+ /win32icon:$icon /out:$output `
    /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll $source

if ($LASTEXITCODE -eq 0) {
    Write-Host "Build OK -> $output" -ForegroundColor Green
} else {
    Write-Host "Build FAILED (exit code $LASTEXITCODE)" -ForegroundColor Red
    exit $LASTEXITCODE
}