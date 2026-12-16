<#
.SYNOPSIS
    Removes every trace of Deskband Controls (32-bit and 64-bit) so that an installation from scratch can be tested.

.DESCRIPTION
    Removes:
      - the foo_deskband_controls component from the foobar2000 profiles
      - the COM registration of the deskband
      - the program folder %ProgramFiles%\DeskbandControls
      - the settings in %APPDATA%\DeskbandControls (a backup is created first)
      - Explorer's cached list of deskbands (Windows rebuilds it)
    Explorer is restarted. Run it as your normal user: elevation is requested when needed.

.PARAMETER FoobarPath
    Folder of foobar2000.exe. Only needed for a portable installation.

.PARAMETER KeepSettings
    Keeps %APPDATA%\DeskbandControls.

.PARAMETER Force
    Does not ask for confirmation.

.EXAMPLE
    .\clean_uninstall.ps1 -WhatIf
    Lists what would be removed without changing anything.
#>
[CmdletBinding(SupportsShouldProcess = $true)]
param(
    [string]$FoobarPath,
    [switch]$KeepSettings,
    [switch]$Force,
    [switch]$MachineOnly # internal: elevated part
)

$ErrorActionPreference = 'Stop'

$clsid = '{9690ED28-CD24-4534-B380-77103A4E7774}'
$componentName = 'foo_deskband_controls'
$programDirs = @(@($env:ProgramW6432, $env:ProgramFiles, ${env:ProgramFiles(x86)}) |
    Where-Object { $_ } | Select-Object -Unique | ForEach-Object { Join-Path $_ 'DeskbandControls' })
$registryKeys = @(
    "HKLM:\SOFTWARE\Classes\CLSID\$clsid"
    "HKLM:\SOFTWARE\Classes\WOW6432Node\CLSID\$clsid"
    'HKLM:\SOFTWARE\Classes\Deskband.Band'
)

function Test-Admin {
    $principal = New-Object Security.Principal.WindowsPrincipal ([Security.Principal.WindowsIdentity]::GetCurrent())
    $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
}

function Remove-Trace([string]$Path) {
    if (-not (Test-Path -LiteralPath $Path)) { return }
    if (-not $PSCmdlet.ShouldProcess($Path, 'Remove')) { return }
    # Files can stay locked for a moment after Explorer has been stopped
    for ($try = 1; ; $try++) {
        try {
            Remove-Item -LiteralPath $Path -Recurse -Force -Confirm:$false
            Write-Host "Removed: $Path"
            return
        }
        catch {
            if ($try -ge 10) { throw }
            Start-Sleep -Milliseconds 500
        }
    }
}

function Stop-Explorer {
    $session = (Get-Process -Id $PID).SessionId
    Get-Process explorer -ErrorAction SilentlyContinue |
        Where-Object { $_.SessionId -eq $session } |
        Stop-Process -Force -Confirm:$false
}

function Remove-MachineTraces {
    # Unregister first: if Windows restarts Explorer by itself, it must not load the DLL again
    foreach ($key in $registryKeys) { Remove-Trace $key }
    if ($programDirs | Where-Object { Test-Path -LiteralPath $_ }) {
        if ($PSCmdlet.ShouldProcess('explorer.exe', 'Stop')) { Stop-Explorer }
    }
    foreach ($dir in $programDirs) { Remove-Trace $dir }
}

if ($MachineOnly) {
    try { Remove-MachineTraces; exit 0 }
    catch { Write-Host "ERROR: $_" -ForegroundColor Red; Start-Sleep -Seconds 8; exit 1 }
}

if ((Get-Process foobar2000 -ErrorAction SilentlyContinue) -and -not $WhatIfPreference) {
    Write-Host 'foobar2000 is running. Close it and run this script again.' -ForegroundColor Yellow
    exit 1
}

# Component folders
$profiles = @("$env:APPDATA\foobar2000", "$env:APPDATA\foobar2000-v2")
$componentPaths = @()
if ($FoobarPath) {
    $profiles += (Join-Path $FoobarPath 'profile'), $FoobarPath
    $componentPaths += Join-Path $FoobarPath "components\$componentName.dll"
}
foreach ($profileDir in $profiles) {
    foreach ($sub in 'user-components', 'user-components-x64') {
        $componentPaths += Join-Path $profileDir "$sub\$componentName"
    }
}

$settingsDir = "$env:APPDATA\DeskbandControls"
$categoryCache = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Discardable\PostSetup'
$userPaths = $componentPaths + @(
    "$categoryCache\Component Categories\{00021492-0000-0000-C000-000000000046}"
    "$categoryCache\Component Categories64\{00021492-0000-0000-C000-000000000046}"
)

Write-Host 'Deskband Controls - complete removal'
Write-Host 'Items found:'
$candidates = $userPaths + $registryKeys + $programDirs
if (-not $KeepSettings) { $candidates += $settingsDir }
$found = @($candidates | Where-Object { Test-Path -LiteralPath $_ })
if ($found.Count -eq 0) { Write-Host '  nothing, the system is already clean.'; exit 0 }
$found | ForEach-Object { Write-Host "  $_" }

if (-not $Force -and -not $WhatIfPreference) {
    Write-Host ''
    Write-Host 'Explorer will be restarted: open folder windows will be closed.'
    if ((Read-Host 'Remove these items? (y/N)') -notmatch '^(y|yes|o|oui)$') { Write-Host 'Cancelled.'; exit 1 }
}

$failed = $false
try {
    if ((Test-Admin) -or $WhatIfPreference) {
        Remove-MachineTraces
    }
    elseif (($registryKeys + $programDirs) | Where-Object { Test-Path -LiteralPath $_ }) {
        $arguments = "-NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`" -MachineOnly"
        $process = Start-Process powershell.exe -ArgumentList $arguments -Verb RunAs -Wait -PassThru
        if ($process.ExitCode -ne 0) { throw 'The elevated part of the removal failed.' }
    }

    foreach ($path in $userPaths) { Remove-Trace $path }

    if (-not $KeepSettings -and (Test-Path -LiteralPath $settingsDir)) {
        $backup = "$settingsDir.backup-$(Get-Date -Format yyyyMMdd-HHmmss)"
        if ($PSCmdlet.ShouldProcess($settingsDir, "Move to $backup")) {
            Move-Item -LiteralPath $settingsDir -Destination $backup -Confirm:$false
            Write-Host "Settings moved to: $backup"
        }
    }
}
catch {
    $failed = $true
    Write-Host "ERROR: $_" -ForegroundColor Red
}
finally {
    if (-not $WhatIfPreference) {
        Start-Sleep -Seconds 2
        $session = (Get-Process -Id $PID).SessionId
        if (-not (Get-Process explorer -ErrorAction SilentlyContinue | Where-Object { $_.SessionId -eq $session })) {
            Start-Process explorer.exe
        }
    }
}

if ($WhatIfPreference) { exit 0 }
$left = @($candidates | Where-Object { $_ -notlike "$categoryCache*" -and (Test-Path -LiteralPath $_) })
if ($failed -or $left.Count) {
    Write-Host 'Removal incomplete. Remaining items:' -ForegroundColor Yellow
    $left | ForEach-Object { Write-Host "  $_" }
    exit 1
}
Write-Host 'Deskband Controls has been completely removed.' -ForegroundColor Green
