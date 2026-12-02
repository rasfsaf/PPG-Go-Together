param(
    [int]$Port = 7777,
    [int]$MaxRooms = 64,
    [switch]$NoVersionCheck,
    [switch]$DryRun
)

$ErrorActionPreference = 'Stop'
$ScriptDir = $PSScriptRoot
$VpnPattern = 'Radmin|ZeroTier|Tailscale|Hamachi|WireGuard|happ-xray|sing-box|v2ray|Clash|Wintun|OpenVPN|VPN|TAP|TUN'

function Get-PhysicalLanIPv4 {
    try {
        $routes = Get-NetRoute -DestinationPrefix '0.0.0.0/0' -AddressFamily IPv4 -ErrorAction Stop |
            Sort-Object RouteMetric, InterfaceMetric
        foreach ($r in $routes) {
            $iface = Get-NetIPInterface -InterfaceIndex $r.InterfaceIndex -AddressFamily IPv4 -ErrorAction SilentlyContinue
            if ($iface -and $iface.InterfaceAlias -notmatch $VpnPattern) {
                $ip = Get-NetIPAddress -InterfaceIndex $r.InterfaceIndex -AddressFamily IPv4 -ErrorAction SilentlyContinue |
                    Where-Object { $_.IPAddress -notlike '127.*' -and $_.IPAddress -notlike '169.254.*' -and $_.AddressState -eq 'Preferred' } |
                    Select-Object -First 1 -ExpandProperty IPAddress
                if ($ip) { return @{ Ip = $ip; Alias = $iface.InterfaceAlias } }
            }
        }
        $fallback = Get-NetIPAddress -AddressFamily IPv4 -ErrorAction Stop |
            Where-Object {
                $_.IPAddress -notlike '127.*' -and
                $_.IPAddress -notlike '169.254.*' -and
                $_.AddressState -eq 'Preferred' -and
                $_.InterfaceAlias -notmatch $VpnPattern
            } | Select-Object -First 1
        if ($fallback) { return @{ Ip = $fallback.IPAddress; Alias = $fallback.InterfaceAlias } }
    } catch { }
    return $null
}

function Get-ActiveTunnelVpns {
    $vpns = New-Object System.Collections.Generic.List[string]
    try {
        $addrs = Get-NetIPAddress -AddressFamily IPv4 -ErrorAction Stop |
            Where-Object {
                $_.IPAddress -notlike '127.*' -and
                $_.IPAddress -notlike '169.254.*' -and
                $_.AddressState -eq 'Preferred' -and
                $_.InterfaceAlias -match 'happ-xray|sing-box|v2ray|Clash|Wintun|OpenVPN|WireGuard|TUN|TAP'
            }
        foreach ($a in $addrs) { $vpns.Add("$($a.InterfaceAlias) ($($a.IPAddress))") }
    } catch { }
    return $vpns
}

function Get-MeshVpnIPv4List {
    $list = New-Object System.Collections.Generic.List[string]
    try {
        $addrs = Get-NetIPAddress -AddressFamily IPv4 -ErrorAction Stop |
            Where-Object {
                $_.IPAddress -notlike '127.*' -and
                $_.IPAddress -notlike '169.254.*' -and
                $_.AddressState -eq 'Preferred' -and
                $_.InterfaceAlias -match 'Radmin|ZeroTier|Tailscale|Hamachi'
            }
        foreach ($a in $addrs) { $list.Add("$($a.IPAddress):$Port  (Mesh VPN: $($a.InterfaceAlias))") }
    } catch { }
    return $list
}

function Get-PublicIPv4([string]$BindIp) {
    $urls = @(
        'https://api.ipify.org',
        'https://ifconfig.me/ip',
        'https://icanhazip.com'
    )
    $curl = Get-Command curl.exe -ErrorAction SilentlyContinue
    if ($curl -and $BindIp) {
        foreach ($u in $urls) {
            try {
                $resp = (& $curl.Source -4 -s --max-time 4 --noproxy "*" --interface $BindIp $u 2>$null)
                if ($resp) {
                    $clean = $resp.ToString().Trim()
                    if ($clean -match '^(\d{1,3}\.){3}\d{1,3}$') { return $clean }
                }
            } catch { }
        }
    }
    foreach ($u in $urls) {
        try {
            $resp = (Invoke-RestMethod -Uri $u -TimeoutSec 3 -UseBasicParsing).ToString().Trim()
            if ($resp -match '^(\d{1,3}\.){3}\d{1,3}$') { return $resp }
        } catch { }
    }
    return $null
}

function Ensure-FirewallRule([int]$TargetPort) {
    $ruleTcp = "GoTogether-Server-TCP-$TargetPort"
    $ruleUdp = "GoTogether-Server-UDP-$TargetPort"
    $isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
    if (-not $isAdmin) {
        return "Not Admin (allow port $TargetPort TCP+UDP in Windows Firewall or run as Admin once)"
    }
    try {
        if (-not (Get-NetFirewallRule -DisplayName $ruleTcp -ErrorAction SilentlyContinue)) {
            New-NetFirewallRule -DisplayName $ruleTcp -Direction Inbound -Action Allow -Protocol TCP -LocalPort $TargetPort | Out-Null
        }
        if (-not (Get-NetFirewallRule -DisplayName $ruleUdp -ErrorAction SilentlyContinue)) {
            New-NetFirewallRule -DisplayName $ruleUdp -Direction Inbound -Action Allow -Protocol UDP -LocalPort $TargetPort | Out-Null
        }
        return "OK (ports $TargetPort TCP + UDP allowed)"
    } catch {
        return "Skipped ($($_.Exception.Message))"
    }
}

Write-Host "[*] Detecting physical network (bypassing tunnel VPNs)..." -ForegroundColor Cyan
$physLan = Get-PhysicalLanIPv4
$tunnelVpns = Get-ActiveTunnelVpns
$meshVpns = Get-MeshVpnIPv4List
$publicIp = Get-PublicIPv4 -BindIp $(if ($physLan) { $physLan.Ip } else { $null })
$fwStatus = Ensure-FirewallRule -TargetPort $Port

# If a tunnel VPN (e.g. happ-xray) is active, bind directly to physical LAN IP to avoid asymmetric VPN routing
$bindAddr = if ($tunnelVpns.Count -gt 0 -and $physLan) { $physLan.Ip } else { "0.0.0.0" }
$selfAddr = if ($bindAddr -eq "0.0.0.0") { "127.0.0.1:$Port" } else { "${bindAddr}:$Port" }

Write-Host ""
Write-Host "==========================================================" -ForegroundColor Green
Write-Host "  Go Together - Local Server" -ForegroundColor Green
Write-Host "  Bind: $bindAddr | Port: $Port (TCP+UDP) | Firewall: $fwStatus" -ForegroundColor Gray
if ($tunnelVpns.Count -gt 0) {
    Write-Host "  Tunnel VPN detected: $($tunnelVpns -join ', ') -> bound to physical LAN ($bindAddr)" -ForegroundColor DarkYellow
}
Write-Host "----------------------------------------------------------" -ForegroundColor DarkGray
Write-Host "  1. For YOU (this PC):       $selfAddr" -ForegroundColor White
if ($physLan) {
    Write-Host "  2. For LAN friends:         $($physLan.Ip):$Port  ($($physLan.Alias))" -ForegroundColor Cyan
}
if ($meshVpns.Count -gt 0) {
    foreach ($m in $meshVpns) {
        Write-Host "  2b. For Mesh VPN friends:   $m" -ForegroundColor Cyan
    }
    Write-Host "      [i] Friends must join your same Radmin/Mesh VPN network (no router port forwarding needed)." -ForegroundColor DarkGray
    if ($physLan) {
        Write-Host "          (Same home Wi-Fi/LAN? Option 2 is faster, though 2b works too if their Mesh VPN is on.)" -ForegroundColor DarkGray
    }
    if ($bindAddr -ne "0.0.0.0") {
        Write-Host "      [!] Note: Server is bound to $bindAddr due to Tunnel VPN; Mesh VPN IP may not be reachable." -ForegroundColor DarkYellow
    }
}
if ($publicIp) {
    $lanTarget = if ($physLan) { " -> $($physLan.Ip)" } else { "" }
    Write-Host "  3. For Internet friends:    ${publicIp}:${Port}" -ForegroundColor Yellow
    Write-Host "     [!] WARNING: Forward port $Port (TCP+UDP)$lanTarget on your router!" -ForegroundColor DarkYellow
    Write-Host "         (Windows Firewall alone is not enough; or use Radmin VPN / ZeroTier)" -ForegroundColor DarkGray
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
$serverArgs = @("--bind", $bindAddr, "--port", "$Port", "--udp-port", "$Port", "--max-rooms", "$MaxRooms")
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
