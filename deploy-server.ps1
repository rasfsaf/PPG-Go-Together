param(
    [Parameter(Mandatory = $true)]
    [string]$SshHost,
    [string]$RemoteDir = "/opt/ppgt-server",
    [string]$ServiceName = "ppgt-server"
)

$ErrorActionPreference = 'Stop'
$Root = $PSScriptRoot
$ServerDist = Join-Path $Root "dist\server-linux-x64"
$Binary = Join-Path $ServerDist "PPGT.Server"
$ServiceFile = Join-Path $ServerDist "ppgt-server.service"

if (-not (Test-Path $Binary)) {
    throw "Linux server binary not found at $Binary. Run build.ps1 first."
}

$sshOpts = @("-o", "BatchMode=yes", "-o", "StrictHostKeyChecking=accept-new", "-o", "ConnectTimeout=10", "-o", "ServerAliveInterval=15", "-o", "ServerAliveCountMax=2")

Write-Host "Preparing $RemoteDir on $SshHost..." -ForegroundColor Cyan
& ssh @sshOpts $SshHost "sudo -n mkdir -p $RemoteDir && sudo -n chown -R server:server $RemoteDir"
if ($LASTEXITCODE -ne 0) { throw "Failed to prepare remote directory" }

Write-Host "Uploading PPGT.Server and unit file..." -ForegroundColor Cyan
& scp @sshOpts $Binary "$SshHost`:$RemoteDir/PPGT.Server.new"
if ($LASTEXITCODE -ne 0) { throw "Failed to upload PPGT.Server" }

& scp @sshOpts $ServiceFile "$SshHost`:$RemoteDir/ppgt-server.service"
if ($LASTEXITCODE -ne 0) { throw "Failed to upload service file" }

Write-Host "Installing and restarting systemd daemon $ServiceName..." -ForegroundColor Cyan
$remoteCmd = "chmod +x $RemoteDir/PPGT.Server.new && mv $RemoteDir/PPGT.Server.new $RemoteDir/PPGT.Server && sudo -n cp $RemoteDir/ppgt-server.service /etc/systemd/system/$ServiceName.service && sudo -n systemctl daemon-reload && sudo -n systemctl enable $ServiceName && sudo -n systemctl restart $ServiceName && sudo -n systemctl --no-pager status $ServiceName | head -n 20"
& ssh @sshOpts $SshHost $remoteCmd
if ($LASTEXITCODE -ne 0) { throw "Failed to restart $ServiceName" }

Write-Host "Server deployed and running on $SshHost!" -ForegroundColor Green

$DistZip = Join-Path $Root "dist\PPGT-Friend-Installer.zip"
$DistService = Join-Path $Root "Server\ppgt-dist.service"
if ((Test-Path $DistZip) -and (Test-Path $DistService)) {
    Write-Host "Deploying HTTP mod distribution daemon (port 7778)..." -ForegroundColor Cyan
    & ssh @sshOpts $SshHost "sudo -n mkdir -p /opt/ppgt-dist && sudo -n chown -R server:server /opt/ppgt-dist"
    if ($LASTEXITCODE -ne 0) { throw "Failed to prepare /opt/ppgt-dist" }
    & scp @sshOpts $DistZip "$SshHost`:/opt/ppgt-dist/PPGT-Friend-Installer.zip"
    if ($LASTEXITCODE -ne 0) { throw "Failed to upload PPGT-Friend-Installer.zip" }
    & scp @sshOpts $DistService "$SshHost`:/opt/ppgt-dist/ppgt-dist.service"
    if ($LASTEXITCODE -ne 0) { throw "Failed to upload ppgt-dist.service" }
    $distCmd = "sudo -n cp /opt/ppgt-dist/ppgt-dist.service /etc/systemd/system/ppgt-dist.service && sudo -n systemctl daemon-reload && sudo -n systemctl enable ppgt-dist && sudo -n systemctl restart ppgt-dist && sudo -n systemctl is-active ppgt-dist && LAN_IP=`$(hostname -I | awk '{print `$1}') && upnpc -a `$LAN_IP 7778 7778 TCP >/dev/null 2>&1 || true"
    & ssh @sshOpts $SshHost $distCmd
    if ($LASTEXITCODE -ne 0) { throw "Failed to start ppgt-dist" }
    Write-Host "HTTP distribution daemon active on port 7778!" -ForegroundColor Green
}
