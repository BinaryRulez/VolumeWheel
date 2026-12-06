<#
.SYNOPSIS
    End-to-end check of the installer on a real Windows machine (used by CI).

.DESCRIPTION
    1. Installs -Exe with --install --silent --no-launch (skipped when -Exe is omitted:
       the app must then already be installed, e.g. by install.ps1).
    2. Checks the files, the "Installed apps" entry, the autostart entry and the shortcut.
    3. Starts the installed app and checks that it keeps running.
    4. Uninstalls with --uninstall --silent and checks that everything is gone.
#>
param(
    [string] $Exe,
    [Parameter(Mandatory)] [string] $ExpectedVersion
)

$ErrorActionPreference = 'Stop'

$installDir   = Join-Path $env:LOCALAPPDATA 'Programs\VolumeWheel'
$installedExe = Join-Path $installDir 'VolumeWheel.exe'
$uninstallKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\VolumeWheel'
$runKey       = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$settingsKey  = 'HKCU:\Software\VolumeWheel'
$shortcut     = Join-Path ([Environment]::GetFolderPath('Programs')) 'VolumeWheel.lnk'

function Assert-True([bool] $condition, [string] $message) {
    if (-not $condition) { throw "FAILED: $message" }
    Write-Host "ok - $message"
}

function Invoke-AndWait([string] $path, [string[]] $arguments) {
    $process = Start-Process -FilePath $path -ArgumentList $arguments -PassThru
    $null = $process.Handle # keeps the exit code available after exit
    if (-not $process.WaitForExit(90000)) {
        $process.Kill()
        throw "Timed out: $path $arguments"
    }
    return $process.ExitCode
}

function Get-RunValue {
    $values = Get-ItemProperty -Path $runKey -ErrorAction SilentlyContinue
    if ($values) { return $values.VolumeWheel }
    return $null
}

# ---------------------------------------------------------------- install
if ($Exe) {
    $code = Invoke-AndWait (Resolve-Path $Exe).Path @('--install', '--silent', '--no-launch')
    Assert-True ($code -eq 0) "installer exits with 0 (got $code)"
}

Assert-True (Test-Path $installedExe) "exe installed in $installDir"
Assert-True ((Get-Item $installedExe).VersionInfo.FileVersion -like "$ExpectedVersion*") "installed exe is version $ExpectedVersion"

$entry = Get-ItemProperty -Path $uninstallKey
Assert-True ($entry.DisplayName -eq 'VolumeWheel') 'Installed apps entry: name'
Assert-True ($entry.DisplayVersion -eq $ExpectedVersion) "Installed apps entry: version $ExpectedVersion"
Assert-True ($entry.UninstallString -like '*VolumeWheel.exe*--uninstall*') 'Installed apps entry: uninstall command'
Assert-True ((Get-RunValue) -like '*VolumeWheel.exe*--autostart*') 'starts with the session'
Assert-True (Test-Path $shortcut) 'Start menu shortcut'

# ---------------------------------------------------------------- start
Start-Process -FilePath $installedExe
Start-Sleep -Seconds 6
Assert-True ($null -ne (Get-Process -Name VolumeWheel -ErrorAction SilentlyContinue)) 'app is still running 6 s after start'

# ---------------------------------------------------------------- uninstall (also closes the running app)
$code = Invoke-AndWait $installedExe @('--uninstall', '--silent')
Assert-True ($code -eq 0) "uninstaller exits with 0 (got $code)"

$deadline = (Get-Date).AddSeconds(30)
while ((Test-Path $installDir) -and (Get-Date) -lt $deadline) { Start-Sleep -Milliseconds 500 }

Assert-True ($null -eq (Get-Process -Name VolumeWheel -ErrorAction SilentlyContinue)) 'app stopped'
Assert-True (-not (Test-Path $installDir)) 'install folder removed'
Assert-True (-not (Test-Path $uninstallKey)) 'Installed apps entry removed'
Assert-True ($null -eq (Get-RunValue)) 'autostart removed'
Assert-True (-not (Test-Path $shortcut)) 'shortcut removed'
Assert-True (-not (Test-Path $settingsKey)) 'settings removed'

Write-Host 'Smoke test passed.'
