# Builds SoundSlickKeepAlive.exe with the .NET Framework 4.x compiler that ships with 64-bit Windows 10/11.
# Usage: .\build.ps1 [-Out path\to\SoundSlickKeepAlive.exe] [-Console]
#   -Console  builds dist\SoundSlickKeepAlive-console.exe, a console version whose --status output you can see.
# If Windows blocks the script, run: powershell -ExecutionPolicy Bypass -File .\build.ps1
param([string]$Out = "", [switch]$Console)
if (-not $Out) {
  $exeName = if ($Console) { "SoundSlickKeepAlive-console.exe" } else { "SoundSlickKeepAlive.exe" }
  $Out = Join-Path $PSScriptRoot "dist\$exeName"
}
$target = if ($Console) { "exe" } else { "winexe" }
$fx  = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$csc = "$fx\csc.exe"
$refs = @(
  "$env:WINDIR\System32\WinMetadata\Windows.Media.winmd",
  "$env:WINDIR\System32\WinMetadata\Windows.Foundation.winmd",
  "$fx\System.Runtime.WindowsRuntime.dll",
  "$fx\System.Runtime.dll",
  "$fx\System.Runtime.InteropServices.WindowsRuntime.dll"
)
foreach ($f in @($csc) + $refs) {
  if (-not (Test-Path $f)) {
    throw "Missing $f. This build needs 64-bit Windows 10 or 11 with .NET Framework 4.x (built in)."
  }
}
New-Item -ItemType Directory -Force (Split-Path $Out) | Out-Null
& $csc /nologo /target:$target /platform:x64 /out:$Out `
  ($refs | ForEach-Object { "/r:$_" }) `
  "$PSScriptRoot\SoundSlickKeepAlive.cs"
if ($LASTEXITCODE -ne 0) { throw "Build failed" }
Write-Host "Built $Out"
