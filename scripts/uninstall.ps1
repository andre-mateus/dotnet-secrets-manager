# Removes dsm (Windows) from ~\.local\bin.
#   irm https://raw.githubusercontent.com/andre-mateus/dotnet-secrets-manager/main/scripts/uninstall.ps1 | iex
# Piped like that, set options first with environment variables: $env:DSM_INSTALL_DIR = 'C:\tools'
# Saved as a file you can also pass -Dir <folder> and -Purge (also delete settings.json).
# It removes only dsm's own files. Your secrets are never touched, and settings.json only with -Purge.
param(
    [string]$Dir = $(if ($env:DSM_INSTALL_DIR) { $env:DSM_INSTALL_DIR } else { Join-Path $HOME '.local\bin' }),
    [switch]$Purge
)

$ErrorActionPreference = 'Stop'

$removed = $false
foreach ($f in Get-ChildItem $Dir -File -ErrorAction SilentlyContinue | Where-Object { $_.Name -eq 'dsm.exe' -or $_.Name -like 'libonigwrap.*' }) {
    try { Remove-Item $f.FullName -Force }
    catch { Write-Error "dsm uninstall: could not remove $($f.Name): is dsm still running? Close it and run this again."; exit 1 }
    Write-Host "Removed $($f.FullName)"; $removed = $true
}
if (-not $removed) { Write-Host "No dsm files in $Dir (nothing to remove)." }

# Remove the folder only if nothing else lives in it.
if ((Test-Path $Dir) -and -not (Get-ChildItem $Dir -Force)) { Remove-Item $Dir -Force; Write-Host "Removed the empty folder $Dir" }

$settings = if ($env:APPDATA) { Join-Path $env:APPDATA 'dsm' } else { Join-Path $HOME '.config/dsm' }
if (Test-Path $settings) {
    if ($Purge) { Remove-Item $settings -Recurse -Force; Write-Host "Removed your settings: $settings" }
    else { Write-Host "Kept your settings in $settings (run again with -Purge to delete them)." }
}
Write-Host 'Your user-secrets files are untouched.'
Write-Host "If you added $Dir to your PATH for dsm, you can remove it from your user PATH."
