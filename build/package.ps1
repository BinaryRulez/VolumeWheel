<#
.SYNOPSIS
    Prepares the release files in -OutDir:
      VolumeWheel.exe          stable name, used by install.ps1 and the in-app updater
      VolumeWheel-x.y.z.exe    same file, with the version in its name
      SHA256SUMS.txt           checksums, verified by the in-app updater
#>
param(
    [Parameter(Mandatory)] [string] $Exe,
    [Parameter(Mandatory)] [string] $Version,
    [Parameter(Mandatory)] [string] $OutDir
)

$ErrorActionPreference = 'Stop'

New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
Copy-Item $Exe (Join-Path $OutDir 'VolumeWheel.exe') -Force
Copy-Item $Exe (Join-Path $OutDir "VolumeWheel-$Version.exe") -Force

$lines = Get-ChildItem -Path $OutDir -Filter '*.exe' | Sort-Object Name | ForEach-Object {
    '{0}  {1}' -f (Get-FileHash -Path $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant(), $_.Name
}
Set-Content -Path (Join-Path $OutDir 'SHA256SUMS.txt') -Value $lines -Encoding ascii

Get-ChildItem $OutDir | Format-Table Name, Length -AutoSize | Out-String | Write-Host
