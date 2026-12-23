<#
.SYNOPSIS
    Installs and starts Veyra.Web.Api.exe as a persistent Windows service
    (via NSSM if available) or falls back to a boot-time Scheduled Task.

.DESCRIPTION
    Binds the API strictly to http://127.0.0.1:5080 so only the local Nginx
    reverse proxy can reach it. Run this script in an elevated PowerShell prompt.

.PARAMETER ExePath
    Full path to Veyra.Web.Api.exe (default: C:\www\play-veyra\api\Veyra.Web.Api.exe).

.PARAMETER ServiceName
    Windows service / scheduled task name (default: VeyraWebApi).

.PARAMETER ListenUrl
    ASP.NET Core binding URL (default: http://127.0.0.1:5080).

.PARAMETER LogDir
    Directory for stdout/stderr service logs (default: C:\www\play-veyra\logs).

.PARAMETER Uninstall
    Removes the existing service or scheduled task instead of installing it.
#>
[CmdletBinding()]
param(
    [string]$ExePath     = "C:\www\play-veyra\api\Veyra.Web.Api.exe",
    [string]$ServiceName = "VeyraWebApi",
    [string]$ListenUrl   = "http://127.0.0.1:5080",
    [string]$LogDir      = "C:\www\play-veyra\logs",
    [string]$NssmPath    = "C:\tools\nssm\nssm.exe",
    [switch]$Uninstall
)

$ErrorActionPreference = "Stop"

# Verify Administrator privileges
$currentPrincipal = New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
if (-not $currentPrincipal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw "This script must be run as Administrator."
}

function Find-Nssm {
    if (Test-Path -LiteralPath $NssmPath) { return $NssmPath }
    $cmd = Get-Command nssm.exe -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    return $null
}

$nssm = Find-Nssm

if ($Uninstall) {
    $svc = Get-Service -Name $ServiceName -ErrorAction SilentlyContinue
    if ($svc) {
        if ($svc.Status -ne "Stopped") {
            Stop-Service -Name $ServiceName -Force
        }
        if ($nssm) {
            & $nssm remove $ServiceName confirm
        } else {
            & sc.exe delete $ServiceName | Out-Host
        }
        Write-Host "[OK] Removed service '$ServiceName'." -ForegroundColor Green
    }
    $task = Get-ScheduledTask -TaskName $ServiceName -ErrorAction SilentlyContinue
    if ($task) {
        Stop-ScheduledTask -TaskName $ServiceName -ErrorAction SilentlyContinue
        Unregister-ScheduledTask -TaskName $ServiceName -Confirm:$false
        Write-Host "[OK] Removed scheduled task '$ServiceName'." -ForegroundColor Green
    }
    exit 0
}

if (-not (Test-Path -LiteralPath $ExePath)) {
    throw "Veyra.Web.Api.exe not found at '$ExePath'. Publish the API there first or pass -ExePath."
}

$appDir = Split-Path -Parent $ExePath
New-Item -ItemType Directory -Force -Path $LogDir | Out-Null

$arguments = "--urls $ListenUrl"

if ($nssm) {
    Write-Host "[INFO] Installing '$ServiceName' via NSSM ($nssm)..." -ForegroundColor Cyan

    $existing = Get-Service -Name $ServiceName -ErrorAction SilentlyContinue
    if ($existing) {
        Write-Host "[INFO] Stopping and replacing existing service '$ServiceName'..."
        Stop-Service -Name $ServiceName -Force -ErrorAction SilentlyContinue
        & $nssm remove $ServiceName confirm | Out-Null
    }

    & $nssm install $ServiceName $ExePath $arguments
    & $nssm set $ServiceName AppDirectory $appDir
    & $nssm set $ServiceName AppEnvironmentExtra "ASPNETCORE_ENVIRONMENT=Production" "ASPNETCORE_URLS=$ListenUrl"
    & $nssm set $ServiceName DisplayName "Veyra Online Web API"
    & $nssm set $ServiceName Description "Backend REST API for play-veyra.online (bound to $ListenUrl)"
    & $nssm set $ServiceName Start SERVICE_AUTO_START
    & $nssm set $ServiceName AppStdout (Join-Path $LogDir "api-stdout.log")
    & $nssm set $ServiceName AppStderr (Join-Path $LogDir "api-stderr.log")
    & $nssm set $ServiceName AppRotateFiles 1
    & $nssm set $ServiceName AppRotateOnline 1
    & $nssm set $ServiceName AppRotateSeconds 86400
    & $nssm set $ServiceName AppRotateBytes 10485760
    & $nssm set $ServiceName AppExit Default Restart
    & $nssm set $ServiceName AppRestartDelay 5000

    Start-Service -Name $ServiceName
    Start-Sleep -Seconds 2
    Get-Service -Name $ServiceName | Format-Table -AutoSize
    Write-Host "[OK] Service '$ServiceName' is running on $ListenUrl." -ForegroundColor Green
} else {
    Write-Warning "NSSM not found (checked '$NssmPath' and PATH). Falling back to a SYSTEM boot-time Scheduled Task."
    Write-Warning "For full Windows service management and log rotation, install NSSM (https://nssm.cc)."

    $existingTask = Get-ScheduledTask -TaskName $ServiceName -ErrorAction SilentlyContinue
    if ($existingTask) {
        Stop-ScheduledTask -TaskName $ServiceName -ErrorAction SilentlyContinue
        Unregister-ScheduledTask -TaskName $ServiceName -Confirm:$false
    }

    # Wrap in cmd.exe so stdout/stderr redirect to log files and ASPNETCORE env vars are set
    $stdoutLog = Join-Path $LogDir "api-stdout.log"
    $cmdLine = "/c set ASPNETCORE_ENVIRONMENT=Production&& set ASPNETCORE_URLS=$ListenUrl&& `"$ExePath`" $arguments >> `"$stdoutLog`" 2>&1"
    $action = New-ScheduledTaskAction -Execute "cmd.exe" -Argument $cmdLine -WorkingDirectory $appDir
    $trigger = New-ScheduledTaskTrigger -AtStartup
    $principal = New-ScheduledTaskPrincipal -UserId "SYSTEM" -LogonType ServiceAccount -RunLevel Highest
    $settings = New-ScheduledTaskSettingsSet `
        -AllowStartIfOnBatteries `
        -DontStopIfGoingOnBatteries `
        -StartWhenAvailable `
        -RestartCount 999 `
        -RestartInterval (New-TimeSpan -Minutes 1) `
        -ExecutionTimeLimit ([TimeSpan]::Zero)

    Register-ScheduledTask -TaskName $ServiceName -Action $action -Trigger $trigger -Principal $principal -Settings $settings | Out-Null
    Start-ScheduledTask -TaskName $ServiceName
    Start-Sleep -Seconds 2
    Get-ScheduledTask -TaskName $ServiceName | Select-Object TaskName, State | Format-Table -AutoSize
    Write-Host "[OK] Scheduled task '$ServiceName' started (bound to $ListenUrl)." -ForegroundColor Green
}

Write-Host "[INFO] Verify local loopback listener (do NOT open port 5080 in firewall):" -ForegroundColor Cyan
Write-Host "       Invoke-WebRequest http://127.0.0.1:5080/health -UseBasicParsing"
