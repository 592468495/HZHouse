<#
.SYNOPSIS
  Optional performance settings for the HZHouse child-session desktop on Windows 10/11.

.DESCRIPTION
  Sets three Windows settings that the open-source Annex project also uses for its
  child-session desktop:
    - DWMFRAMEINTERVAL = 8        (raise the child session frame interval to ~125 fps)
    - RemoteDesktop_SuppressWhenMinimized = 2 (HKCU; keep the viewer responsive when minimized)
    - bEnumerateHWBeforeSW = 1    (policy: prefer hardware graphics adapters for RDP sessions;
                                   important on Windows 10 to avoid slow CPU rendering)
  Previous values are saved under %LOCALAPPDATA%\HZHouse\perf-backup.json.
  Run with -Undo to restore them.

  This script does NOT enable RDP, change firewall rules, enable child sessions, or install
  any third-party software. It needs administrator approval only for the two HKLM values.
  Reconnect the child session (Disconnect -> Connect) after applying; a Windows sign-out /
  reboot may be needed for the hardware-graphics policy to take effect.
#>
param([switch]$Undo)
$ErrorActionPreference = 'Stop'
$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    Write-Host 'Requesting administrator approval (needed for HKLM performance settings)...'
    $argsList = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', "`"$PSCommandPath`"")
    if ($Undo) { $argsList += '-Undo' }
    $p = Start-Process -FilePath 'powershell.exe' -ArgumentList $argsList -Verb RunAs -Wait -PassThru
    exit $p.ExitCode
}
$backupDir = Join-Path $env:LOCALAPPDATA 'HZHouse'
$backupPath = Join-Path $backupDir 'perf-backup.json'
$keys = @(
    @{ Key = 'HKLM:\SYSTEM\CurrentControlSet\Control\Terminal Server\WinStations'; Name = 'DWMFRAMEINTERVAL'; Value = 8 },
    @{ Key = 'HKLM:\SOFTWARE\Policies\Microsoft\Windows NT\Terminal Services'; Name = 'bEnumerateHWBeforeSW'; Value = 1 },
    @{ Key = 'HKCU:\Software\Microsoft\Terminal Server Client'; Name = 'RemoteDesktop_SuppressWhenMinimized'; Value = 2 }
)
if ($Undo) {
    if (-not (Test-Path -LiteralPath $backupPath)) { Write-Host 'No backup file; nothing to restore.'; exit 0 }
    $backup = Get-Content -LiteralPath $backupPath -Raw | ConvertFrom-Json
    foreach ($k in $keys) {
        $old = $backup.($k.Name)
        if ($null -ne $old) {
            if (-not (Test-Path -LiteralPath $k.Key)) { New-Item -Path $k.Key -Force | Out-Null }
            Set-ItemProperty -LiteralPath $k.Key -Name $k.Name -Value ([int]$old) -Type DWord
            Write-Host "Restored $($k.Name) = $old"
        } else {
            Remove-ItemProperty -LiteralPath $k.Key -Name $k.Name -ErrorAction SilentlyContinue
            Write-Host "Removed $($k.Name)"
        }
    }
    Remove-Item -LiteralPath $backupPath -ErrorAction SilentlyContinue
    Write-Host 'Performance settings restored. Disconnect/reconnect the child session.'
    exit 0
}
New-Item -ItemType Directory -Force -Path $backupDir | Out-Null
$backup = [ordered]@{}
foreach ($k in $keys) {
    $old = $null
    try { $old = (Get-ItemProperty -LiteralPath $k.Key -Name $k.Name -ErrorAction SilentlyContinue).($k.Name) } catch { }
    $backup[$k.Name] = $old
}
$backup | ConvertTo-Json | Set-Content -LiteralPath $backupPath -Encoding UTF8
foreach ($k in $keys) {
    if (-not (Test-Path -LiteralPath $k.Key)) { New-Item -Path $k.Key -Force | Out-Null }
    Set-ItemProperty -LiteralPath $k.Key -Name $k.Name -Value ([int]$k.Value) -Type DWord
    Write-Host "Set $($k.Name) = $($k.Value)"
}
Write-Host ''
Write-Host 'Done. Disconnect and reconnect the child session (or sign out / restart Windows if Windows 10 still renders slowly).'
Write-Host 'To undo: run this script again with -Undo.'
