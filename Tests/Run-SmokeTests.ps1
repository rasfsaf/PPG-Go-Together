# PPGT Together - Smoke Tests (PowerShell)
$ErrorActionPreference = 'Stop'
$script:Passed = 0
$script:Failed = 0
$script:ModRoot = Split-Path -Parent $PSScriptRoot

function Assert-True($condition, $name) {
    if ($condition) {
        Write-Host "  [PASS] $name" -ForegroundColor Green
        $script:Passed++
    } else {
        Write-Host "  [FAIL] $name" -ForegroundColor Red
        $script:Failed++
    }
}

function Assert-Equal($expected, $actual, $name) {
    if ($expected -eq $actual) {
        Write-Host "  [PASS] $name" -ForegroundColor Green
        $script:Passed++
    } else {
        Write-Host "  [FAIL] $name (expected: $expected, got: $actual)" -ForegroundColor Red
        $script:Failed++
    }
}

Write-Host "`n=== 1. MOD & SERVER STRUCTURE ===" -ForegroundColor Cyan
Assert-True (Test-Path "$ModRoot\mod.json") "mod.json exists"
Assert-True (Test-Path "$ModRoot\Mod.cs") "Mod.cs exists"
Assert-True (Test-Path "$ModRoot\PPGT.dll") "PPGT.dll exists"
Assert-True (Test-Path "$ModRoot\libs\0Harmony.dll") "libs\0Harmony.dll exists"
Assert-True (Test-Path "$ModRoot\Shared\Protocol.cs") "Shared\Protocol.cs exists"
Assert-True (Test-Path "$ModRoot\Server\PPGT.Server.csproj") "Server\PPGT.Server.csproj exists"
Assert-True (Test-Path "$ModRoot\dist\PPG Together\PPGT.dll") "dist\PPG Together\PPGT.dll exists"
Assert-True (Test-Path "$ModRoot\dist\PPG Together\0Harmony.dll") "dist\PPG Together\0Harmony.dll exists"
Assert-True (Test-Path "$ModRoot\dist\PPG Together\hashes.txt") "dist\PPG Together\hashes.txt exists"
Assert-True (Test-Path "$ModRoot\dist\server-linux-x64\PPGT.Server") "dist\server-linux-x64\PPGT.Server exists"
Assert-True (Test-Path "$ModRoot\Resources\Sprites") "Resources/Sprites dir exists"

$sprites = Get-ChildItem "$ModRoot\Resources\Sprites\*.png"
Assert-True ($sprites.Count -ge 10) "At least 10 sprites (found $($sprites.Count))"

Write-Host "`n=== 2. MOD.JSON VALIDITY ===" -ForegroundColor Cyan
$modJson = Get-Content "$ModRoot\mod.json" -Raw | ConvertFrom-Json
Assert-Equal "PPG Together" $modJson.Name "mod.json Name"
Assert-Equal "PPGT.Mod" $modJson.EntryPoint "mod.json EntryPoint"
Assert-True ($modJson.Scripts -contains "Mod.cs") "mod.json Scripts contains Mod.cs"
Assert-True ($modJson.Active -eq $true) "mod.json Active is true"

Write-Host "`n=== 3. SHA256 INTEGRITY (hashes.txt) ===" -ForegroundColor Cyan
$hashes = Get-Content "$ModRoot\dist\PPG Together\hashes.txt"
$sha = [System.Security.Cryptography.SHA256]::Create()
$hActual = ([BitConverter]::ToString($sha.ComputeHash([System.IO.File]::ReadAllBytes("$ModRoot\dist\PPG Together\0Harmony.dll")))).Replace("-", "").ToLowerInvariant()
$pActual = ([BitConverter]::ToString($sha.ComputeHash([System.IO.File]::ReadAllBytes("$ModRoot\dist\PPG Together\PPGT.dll")))).Replace("-", "").ToLowerInvariant()
$sha.Dispose()
Assert-Equal $hashes[0].Trim() $hActual "0Harmony.dll SHA256 matches hashes.txt"
Assert-Equal $hashes[1].Trim() $pActual "PPGT.dll SHA256 matches hashes.txt"

Write-Host "`n=== 4. MOD.CS & STEAM REMOVAL CHECK ===" -ForegroundColor Cyan
$modCs = Get-Content "$ModRoot\Mod.cs" -Raw
Assert-True ($modCs -match 'namespace PPGT') "Mod.cs has namespace PPGT"
Assert-True ($modCs -match 'public static void OnLoad') "Mod.cs has OnLoad entrypoint"
Assert-True ($modCs -match '0Harmony\.dll') "Mod.cs loads 0Harmony.dll"
Assert-True ($modCs -match 'PPGT\.dll') "Mod.cs loads PPGT.dll"
Assert-True (-not ($modCs -match 'PPGTHotfix')) "Mod.cs has no runtime PPGTHotfix hacks"
Assert-True (-not ($modCs -match 'SteamNetworking')) "Mod.cs has no SteamNetworking references"

Write-Host "`n=== 5. xUNIT INTEGRATION TESTS ===" -ForegroundColor Cyan
dotnet test "$ModRoot\Tests\PPGT.SmokeTests.csproj" -c Release --no-build --nologo
Assert-Equal 0 $LASTEXITCODE "dotnet test exited with code 0"

Write-Host "`n========================================" -ForegroundColor White
Write-Host " RESULTS: $script:Passed passed, $script:Failed failed" -ForegroundColor $(if ($script:Failed -eq 0) { 'Green' } else { 'Red' })
Write-Host "========================================`n" -ForegroundColor White

if ($script:Failed -gt 0) { exit 1 } else { exit 0 }
