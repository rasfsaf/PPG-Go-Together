param(
    [string]$PayloadDir = ""
)

$ErrorActionPreference = 'Stop'

Write-Host '=============================================' -ForegroundColor Cyan
Write-Host '  PPG Go Together v2.1.0' -ForegroundColor Cyan
Write-Host '  BepInEx 5 + Mod Installer' -ForegroundColor Cyan
Write-Host '=============================================' -ForegroundColor Cyan
Write-Host ''

function Find-PeoplePlaygroundDir {
    $candidates = New-Object System.Collections.Generic.List[string]
    $candidates.Add('C:\Program Files (x86)\Steam\steamapps\common\People Playground')
    $candidates.Add('C:\Program Files\Steam\steamapps\common\People Playground')

    $steamReg = @(
        'HKCU:\Software\Valve\Steam',
        'HKLM:\SOFTWARE\WOW6432Node\Valve\Steam',
        'HKLM:\SOFTWARE\Valve\Steam'
    )
    foreach ($reg in $steamReg) {
        if (Test-Path $reg) {
            $props = Get-ItemProperty $reg -ErrorAction SilentlyContinue
            $steamPath = $props.SteamPath
            if (-not $steamPath) { $steamPath = $props.InstallPath }
            if ($steamPath) {
                $steamPath = $steamPath -replace '/', '\'
                $candidates.Add([System.IO.Path]::Combine($steamPath, 'steamapps\common\People Playground'))
                $vdf = [System.IO.Path]::Combine($steamPath, 'steamapps\libraryfolders.vdf')
                if (Test-Path $vdf) {
                    $lines = Get-Content $vdf -ErrorAction SilentlyContinue
                    foreach ($line in $lines) {
                        if ($line -match '"path"\s+"([^"]+)"') {
                            $libPath = $Matches[1] -replace '\\\\', '\'
                            $candidates.Add([System.IO.Path]::Combine($libPath, 'steamapps\common\People Playground'))
                        }
                    }
                }
            }
        }
    }

    foreach ($c in ($candidates | Select-Object -Unique)) {
        if (-not $c) { continue }
        try {
            $exePath = [System.IO.Path]::Combine($c, 'People Playground.exe')
            if (Test-Path $exePath -ErrorAction SilentlyContinue) {
                return $c
            }
        } catch { }
    }
    return $null
}

$gameDir = Find-PeoplePlaygroundDir
if (-not $gameDir) {
    Write-Host '[!] Could not auto-detect People Playground folder.' -ForegroundColor Yellow
    $gameDir = Read-Host 'Paste full path to People Playground folder (where People Playground.exe is)'
    $gameDir = $gameDir.Trim('"').Trim()
}

if (-not $gameDir -or -not (Test-Path (Join-Path $gameDir 'People Playground.exe'))) {
    throw "People Playground.exe not found in: '$gameDir'"
}

$running = Get-Process -Name 'People Playground*' -ErrorAction SilentlyContinue
if ($running) {
    Write-Host '[*] Closing running People Playground...' -ForegroundColor Yellow
    $running | Stop-Process -Force
    Start-Sleep -Seconds 2
}

$payloadDir = if (-not [string]::IsNullOrWhiteSpace($PayloadDir)) { $PayloadDir } else { Join-Path $PSScriptRoot 'Payload' }
if (-not (Test-Path $payloadDir)) {
    throw "Payload folder missing: $payloadDir. Run build.bat first or use the extracted release archive."
}

Write-Host "[*] Target game folder: $gameDir" -ForegroundColor Green
Write-Host '[*] Installing BepInEx 5 + Go Together v2.1.0...' -ForegroundColor Cyan

Copy-Item -Path (Join-Path $payloadDir '*') -Destination $gameDir -Recurse -Force

Write-Host ''
Write-Host '[OK] Installation complete!' -ForegroundColor Green
Write-Host 'Launch People Playground via Steam as usual.' -ForegroundColor White
Write-Host 'In the main menu, enter Server IP:Port and click "Play Together".' -ForegroundColor White
