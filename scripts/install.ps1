# Installs dsm (Windows x64 and Arm64) into ~\.local\bin, no admin rights needed.
#   irm https://raw.githubusercontent.com/andre-mateus/dotnet-secrets-manager/main/scripts/install.ps1 | iex
# Piped like that, set options first with environment variables: $env:DSM_VERSION = '0.3.0'; $env:DSM_INSTALL_DIR = 'C:\tools'
# Saved as a file, you can also pass -Version, -Dir or -From <archive.zip>.
# It never edits your PATH: if the folder is not on it, it prints the command to run.
param(
    [string]$Version = $env:DSM_VERSION,
    [string]$Dir = $(if ($env:DSM_INSTALL_DIR) { $env:DSM_INSTALL_DIR } else { Join-Path $HOME '.local\bin' }),
    [string]$From
)

$ErrorActionPreference = 'Stop'
[Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
$Repo = 'andre-mateus/dotnet-secrets-manager'

function Fail($msg) { Write-Error "dsm install: $msg"; exit 1 }

# The release name for this machine, or $null when there is no build.
function Get-Rid {
    switch ([System.Runtime.InteropServices.RuntimeInformation]::OSArchitecture.ToString()) {
        'X64'   { 'win-x64' }
        'Arm64' { 'win-arm64' }
        default { $null }
    }
}

# Is the folder an entry of a PATH-style string (a trailing slash does not matter)?
function Test-OnPath([string]$PathValue, [string]$Folder) {
    $want = $Folder.TrimEnd('\')
    foreach ($entry in ($PathValue -split ';')) {
        if ($entry.TrimEnd('\') -ieq $want) { return $true }
    }
    return $false
}

function Install-Dsm {
    $rid = Get-Rid
    if (-not $rid) { Fail "no dsm build for this CPU. Builds exist for Windows x64 and Arm64." }

    $work = Join-Path ([IO.Path]::GetTempPath()) ('dsm-install-' + [Guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $work | Out-Null
    try {
        if ($From) {
            if (-not (Test-Path $From)) { Fail "archive not found: $From" }
            $archive = (Resolve-Path $From).Path
        } else {
            if (-not $Version) {
                Write-Host 'Looking up the latest release...'
                $latest = Invoke-RestMethod "https://api.github.com/repos/$Repo/releases/latest" -UseBasicParsing
                $Version = $latest.tag_name.TrimStart('v')
            }
            $name = "dsm-$Version-$rid.zip"
            $base = "https://github.com/$Repo/releases/download/v$Version"
            Write-Host "Downloading $name ..."
            $archive = Join-Path $work $name
            try { Invoke-WebRequest "$base/$name" -OutFile $archive -UseBasicParsing }
            catch { Fail "no $rid build in version $Version (older releases only have linux-x64, osx-arm64 and win-x64)" }
            Invoke-WebRequest "$base/SHA256SUMS" -OutFile (Join-Path $work 'SHA256SUMS') -UseBasicParsing
            $line = Get-Content (Join-Path $work 'SHA256SUMS') | Where-Object { $_ -match "\s$([regex]::Escape($name))$" } | Select-Object -First 1
            if (-not $line) { Fail "$name is not in SHA256SUMS" }
            if ((Get-FileHash $archive -Algorithm SHA256).Hash -ne ($line -split '\s+')[0].ToUpper()) {
                Fail "checksum mismatch for $name; nothing was installed"
            }
            Write-Host 'Checksum OK.'
        }

        Expand-Archive -Path $archive -DestinationPath (Join-Path $work 'x')
        if (-not (Test-Path (Join-Path $work 'x\dsm.exe'))) { Fail "the archive has no 'dsm.exe'" }
        New-Item -ItemType Directory -Path $Dir -Force | Out-Null
        foreach ($f in Get-ChildItem (Join-Path $work 'x') -File | Where-Object { $_.Name -eq 'dsm.exe' -or $_.Name -like 'libonigwrap.*' }) {
            try { Copy-Item $f.FullName (Join-Path $Dir $f.Name) -Force }
            catch { Fail "could not replace $($f.Name): is dsm still running? Close it and run this again." }
        }
        Write-Host "Installed to $Dir"
    } finally {
        Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
    }

    $ver = & (Join-Path $Dir 'dsm.exe') --version 2>&1
    if ($LASTEXITCODE -eq 0) { Write-Host "dsm $ver is ready." } else { Write-Host "Installed, but 'dsm --version' failed:"; Write-Host $ver }

    $userPath = [Environment]::GetEnvironmentVariable('Path', 'User')
    if (-not (Test-OnPath $userPath $Dir) -and -not (Test-OnPath $env:Path $Dir)) {
        Write-Host ''
        Write-Host "$Dir is not on your PATH, so typing 'dsm' won't find it yet."
        Write-Host 'To add it for all new terminals, run this (it changes your user PATH only):'
        Write-Host ''
        Write-Host "  [Environment]::SetEnvironmentVariable('Path', [Environment]::GetEnvironmentVariable('Path','User') + ';$Dir', 'User')"
        Write-Host ''
        Write-Host 'Then open a new terminal. To use it in this window right away:'
        Write-Host ''
        Write-Host "  `$env:Path += ';$Dir'"
    }
}

Install-Dsm
