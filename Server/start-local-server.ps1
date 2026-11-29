param(
    [int]$Port = 7777,
    [int]$MaxRooms = 64,
    [switch]$NoVersionCheck,
    [switch]$DryRun
)

$ErrorActionPreference = 'Stop'
$ScriptDir = $PSScriptRoot

function Get-PublicIPv4 {
    $urls = @(
        'https://api.ipify.org',
        'https://ifconfig.me/ip',
        'https://icanhazip.com'
    )
    foreach ($u in $urls) {
        try {
            $resp = (Invoke-RestMethod -Uri $u -TimeoutSec 3 -UseBasicParsing).ToString().Trim()
            if ($resp -match '^(\d{1,3}\.){3}\d{1,3}$') {
                return $resp
            }
        } catch { }
    }
    return $null
}

function Get-LocalIPv4List {
    $list = New-Object System.Collections.Generic.List[string]
    try {
        $addrs = Get-NetIPAddress -AddressFamily IPv4 -ErrorAction Stop |
            Where-Object {
                $_.IPAddress -notlike '127.*' -and
                $_.IPAddress -notlike '169.254.*' -and
                $_.AddressState -eq 'Preferred'
            }
        foreach ($a in $addrs) {
            $alias = $a.InterfaceAlias
            $tag = if ($alias -match 'Radmin|ZeroTier|Tailscale|Hamachi|WireGuard|VPN') { "VPN: $alias" } else { "LAN: $alias" }
            $list.Add("$($a.IPAddress):$Port  ($tag)")
        }
    } catch {
        $ips = [System.Net.Dns]::GetHostAddresses([System.Net.Dns]::GetHostName()) |
            Where-Object { $_.AddressFamily -eq [System.Net.Sockets.AddressFamily]::InterNetwork }
        foreach ($ip in $ips) {
            $s = $ip.ToString()
            if ($s -notlike '127.*') { $list.Add("${s}:${Port}") }
        }
    }
    return $list
}

function Ensure-FirewallRule([int]$TargetPort) {
    $ruleTcp = "GoTogether-Server-TCP-$TargetPort"
    $ruleUdp = "GoTogether-Server-UDP-$TargetPort"
    $isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
    if (-not $isAdmin) {
        return "Not Admin (if friends can't connect, allow port $TargetPort TCP+UDP in Windows Firewall or run as Admin once)"
    }
    try {
        if (-not (Get-NetFirewallRule -DisplayName $ruleTcp -ErrorAction SilentlyContinue)) {
            New-NetFirewallRule -DisplayName $ruleTcp -Direction Inbound -Action Allow -Protocol TCP -LocalPort $TargetPort | Out-Null
        }
        if (-not (Get-NetFirewallRule -DisplayName $ruleUdp -ErrorAction SilentlyContinue)) {
            New-NetFirewallRule -DisplayName $ruleUdp -Direction Inbound -Action Allow -Protocol UDP -LocalPort $TargetPort | Out-Null
        }
        return "OK (ports $TargetPort TCP + UDP allowed in Windows Firewall)"
    } catch {
        return "Skipped ($($_.Exception.Message))"
    }
}

Write-Host "[*] Detecting network addresses..." -ForegroundColor Cyan
$publicIp = Get-PublicIPv4
$localList = Get-LocalIPv4List
$fwStatus = Ensure-FirewallRule -TargetPort $Port

Write-Host ""
Write-Host "==========================================================" -ForegroundColor Green
Write-Host "  Go Together - Local Server" -ForegroundColor Green
Write-Host "  Port: $Port (TCP + UDP) | Firewall: $fwStatus" -ForegroundColor Gray
Write-Host "----------------------------------------------------------" -ForegroundColor DarkGray
Write-Host "  1. For YOU (this PC):       127.0.0.1:$Port" -ForegroundColor White
if ($localList.Count -gt 0) {
    foreach ($entry in $localList) {
        Write-Host "  2. For LAN / VPN friends:   $entry" -ForegroundColor Cyan
    }
}
if ($publicIp) {
    Write-Host "  3. For Internet friends:    ${publicIp}:${Port}" -ForegroundColor Yellow
    Write-Host "     (Requires port $Port TCP+UDP forwarded on your router," -ForegroundColor DarkGray
    Write-Host "      or use Radmin VPN / ZeroTier / Tailscale if behind NAT)" -ForegroundColor DarkGray
} else {
    Write-Host "  3. For Internet friends:    <PUBLIC_IP>:$Port (could not auto-detect)" -ForegroundColor DarkYellow
}
Write-Host "==========================================================" -ForegroundColor Green
Write-Host ""

if ($DryRun) {
    Write-Host "[DryRun] Skipping server launch." -ForegroundColor Yellow
    exit 0
}

$exePath = Join-Path $ScriptDir "PPGT.Server.exe"
$csprojPath = Join-Path $ScriptDir "PPGT.Server.csproj"
$serverArgs = @("--bind", "0.0.0.0", "--port", "$Port", "--udp-port", "$Port", "--max-rooms", "$MaxRooms")
if ($NoVersionCheck) { $serverArgs += "--no-version-check" }

if (Test-Path $exePath) {
    Write-Host "[*] Starting $exePath ..." -ForegroundColor Cyan
    & $exePath @serverArgs
} elseif (Test-Path $csprojPath) {
    Write-Host "[*] Starting from source ($csprojPath) ..." -ForegroundColor Cyan
    dotnet run --project $csprojPath -c Release -- @serverArgs
} else {
    throw "Neither PPGT.Server.exe nor PPGT.Server.csproj found in $ScriptDir"
}
