param(
    [string]$GameDir = "C:\Program Files (x86)\Steam\steamapps\common\People Playground",
    [string]$ModTargetDir = "",
    [string]$DistSshTarget = $env:PPGT_DIST_SSH_TARGET,
    [switch]$SkipServerPublish,
    [switch]$SkipDeploy,
    [switch]$SkipDistUpload,
    [switch]$SkipTests,
    [switch]$BundleLocalMods
)

$ErrorActionPreference = 'Stop'
$Root = $PSScriptRoot
$GameManaged = Join-Path $GameDir "People Playground_Data\Managed"

if ([string]::IsNullOrWhiteSpace($ModTargetDir)) {
    $ModTargetDir = Join-Path $GameDir "Mods\PPG Together"
}

function Find-MSBuild {
    $candidates = @(
        "C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\MSBuild.exe",
        "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe",
        "C:\Program Files\Microsoft Visual Studio\2022\Professional\MSBuild\Current\Bin\MSBuild.exe",
        "C:\Program Files\Microsoft Visual Studio\2022\Enterprise\MSBuild\Current\Bin\MSBuild.exe"
    )
    foreach ($c in $candidates) {
        if (Test-Path $c) { return $c }
    }
    $cmd = Get-Command msbuild -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    throw "MSBuild.exe not found. Install Visual Studio Build Tools 2022."
}

function Get-Sha256Hex([string]$Path) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try {
        $bytes = [System.IO.File]::ReadAllBytes($Path)
        return ([BitConverter]::ToString($sha.ComputeHash($bytes))).Replace("-", "").ToLowerInvariant()
    } finally {
        $sha.Dispose()
    }
}

Write-Host "`n=== 1. PREPARE DEPENDENCIES ===" -ForegroundColor Cyan
if (-not (Test-Path $GameManaged)) {
    throw "Game Managed folder not found: $GameManaged"
}
$LibsDir = Join-Path $Root "libs"
$HarmonyDll = Join-Path $LibsDir "0Harmony.dll"
if (-not (Test-Path $HarmonyDll)) {
    New-Item -ItemType Directory -Force -Path $LibsDir | Out-Null
    $HarmonyBytes = Join-Path $Root "0Harmony.bytes"
    if (Test-Path $HarmonyBytes) {
        $hb = [System.IO.File]::ReadAllBytes($HarmonyBytes)
        for ($i = 0; $i -lt $hb.Length; $i++) { $hb[$i] = $hb[$i] -bxor 0x42 }
        [System.IO.File]::WriteAllBytes($HarmonyDll, $hb)
        Write-Host "Extracted libs\0Harmony.dll"
    } else {
        Write-Host "Downloading Lib.Harmony (0Harmony.dll) from NuGet..." -ForegroundColor Yellow
        $nupkg = Join-Path $env:TEMP "Lib.Harmony.2.2.2.zip"
        $extractDir = Join-Path $env:TEMP "Lib.Harmony.2.2.2"
        Invoke-WebRequest -Uri "https://www.nuget.org/api/v2/package/Lib.Harmony/2.2.2" -OutFile $nupkg -UseBasicParsing
        if (Test-Path $extractDir) { Remove-Item $extractDir -Recurse -Force }
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        [System.IO.Compression.ZipFile]::ExtractToDirectory($nupkg, $extractDir)
        $srcHarmony = Join-Path $extractDir "lib\net472\0Harmony.dll"
        if (-not (Test-Path $srcHarmony)) { throw "0Harmony.dll not found in downloaded NuGet package." }
        Copy-Item $srcHarmony $HarmonyDll -Force
        Remove-Item $nupkg, $extractDir -Recurse -Force -ErrorAction SilentlyContinue
        Write-Host "Downloaded libs\0Harmony.dll" -ForegroundColor Green
    }
}

Write-Host "`n=== 2. BUILD MOD CLIENT (PPGT.dll) ===" -ForegroundColor Cyan
$msbuild = Find-MSBuild
& $msbuild (Join-Path $Root "PPGT_Source\PPGT.csproj") `
    /p:Configuration=Release `
    /p:GameManagedDir="$GameManaged" `
    /p:FrameworkPathOverride="$GameManaged" `
    /v:m /nologo
if ($LASTEXITCODE -ne 0) { throw "PPGT_Source build failed with exit code $LASTEXITCODE" }

$BuiltPpgtDll = Join-Path $Root "PPGT_Source\bin\Release\PPGT.dll"
if (-not (Test-Path $BuiltPpgtDll)) { throw "Built PPGT.dll not found at $BuiltPpgtDll" }
Copy-Item $BuiltPpgtDll (Join-Path $Root "PPGT.dll") -Force

Write-Host "`n=== 2B. BUILD BEPINEX LOADER (PPGT.BepInEx.dll) ===" -ForegroundColor Cyan
$BepInExVendor = Join-Path $Root "vendor\BepInEx"
if (-not (Test-Path (Join-Path $BepInExVendor "BepInEx\core\BepInEx.dll"))) {
    Write-Host "Downloading BepInEx 5 (x64) to vendor\BepInEx..." -ForegroundColor Yellow
    New-Item -ItemType Directory -Force -Path $BepInExVendor | Out-Null
    $bepZip = Join-Path $env:TEMP "BepInEx_win_x64_5.4.23.2.zip"
    Invoke-WebRequest -Uri "https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.2/BepInEx_win_x64_5.4.23.2.zip" -OutFile $bepZip -UseBasicParsing
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [System.IO.Compression.ZipFile]::ExtractToDirectory($bepZip, $BepInExVendor)
    Remove-Item $bepZip -Force -ErrorAction SilentlyContinue
    if (-not (Test-Path (Join-Path $BepInExVendor "BepInEx\core\BepInEx.dll"))) {
        throw "BepInEx 5 download/extraction failed in $BepInExVendor"
    }
    Write-Host "Downloaded BepInEx 5 to vendor\BepInEx" -ForegroundColor Green
}
dotnet build (Join-Path $Root "BepInExLoader\PPGT.BepInEx.csproj") -c Release -p:GameDir="$GameDir" --nologo
if ($LASTEXITCODE -ne 0) { throw "PPGT.BepInEx build failed with exit code $LASTEXITCODE" }
$BuiltBepInExDll = Join-Path $Root "dist\BepInExStaging\PPGT.BepInEx.dll"
if (-not (Test-Path $BuiltBepInExDll)) { throw "Built PPGT.BepInEx.dll not found at $BuiltBepInExDll" }

Write-Host "`n=== 3. STAGE MOD DISTRIBUTION (dist\PPG Together) ===" -ForegroundColor Cyan
$ModDist = Join-Path $Root "dist\PPG Together"
New-Item -ItemType Directory -Force -Path $ModDist | Out-Null
New-Item -ItemType Directory -Force -Path (Join-Path $ModDist "Resources\Sprites") | Out-Null

Copy-Item (Join-Path $Root "Mod.cs") $ModDist -Force
Copy-Item (Join-Path $Root "mod.json") $ModDist -Force
Copy-Item (Join-Path $Root "thumb.png") $ModDist -Force
Copy-Item (Join-Path $Root "theme.json") $ModDist -Force
Copy-Item $HarmonyDll (Join-Path $ModDist "0Harmony.dll") -Force
Copy-Item $BuiltPpgtDll (Join-Path $ModDist "PPGT.dll") -Force
Copy-Item (Join-Path $Root "Resources\Sprites\*.png") (Join-Path $ModDist "Resources\Sprites") -Force

$hHash = Get-Sha256Hex (Join-Path $ModDist "0Harmony.dll")
$pHash = Get-Sha256Hex (Join-Path $ModDist "PPGT.dll")
Set-Content -Path (Join-Path $ModDist "hashes.txt") -Value @($hHash, $pHash) -Encoding UTF8
Write-Host "Staged mod in $ModDist"
Write-Host "  0Harmony.dll SHA256: $hHash"
Write-Host "  PPGT.dll     SHA256: $pHash"

Write-Host "`n=== 3B. STAGE BEPINEX + FRIEND INSTALLER ===" -ForegroundColor Cyan
$InstallerDist = Join-Path $Root "dist\PPGT-Friend-Installer"
$InstallerPayload = Join-Path $InstallerDist "Payload"
$PluginPayload = Join-Path $InstallerPayload "BepInEx\plugins\PPGT"
if (Test-Path $InstallerDist) { Remove-Item $InstallerDist -Recurse -Force }
New-Item -ItemType Directory -Force -Path $InstallerPayload | Out-Null
New-Item -ItemType Directory -Force -Path $PluginPayload | Out-Null
New-Item -ItemType Directory -Force -Path (Join-Path $PluginPayload "Resources\Sprites") | Out-Null

Copy-Item (Join-Path $BepInExVendor "*") $InstallerPayload -Recurse -Force
Copy-Item $BuiltBepInExDll (Join-Path $PluginPayload "PPGT.BepInEx.dll") -Force
Copy-Item $BuiltPpgtDll (Join-Path $PluginPayload "PPGT.dll") -Force
Copy-Item (Join-Path $Root "mod.json") $PluginPayload -Force
Copy-Item (Join-Path $Root "theme.json") $PluginPayload -Force
Copy-Item (Join-Path $Root "thumb.png") $PluginPayload -Force
Copy-Item (Join-Path $Root "Resources\Sprites\*.png") (Join-Path $PluginPayload "Resources\Sprites") -Force
Copy-Item (Join-Path $Root "Installer\install.bat") $InstallerDist -Force
Copy-Item (Join-Path $Root "Installer\install.ps1") $InstallerDist -Force

# Bundle verified working legacy mods only when -BundleLocalMods is explicitly passed
if ($BundleLocalMods) {
$LegacyCompiledSrc = Join-Path $GameDir "CompiledModAssemblies"
$LegacyModsSrc = Join-Path $GameDir "Mods\1118200"
$SteamWorkshopSrc = [System.IO.Path]::GetFullPath((Join-Path $GameDir "..\..\workshop\content\1118200"))
$FailedLegacyNames = @(
    "Item Plus"
)
if (Test-Path $LegacyCompiledSrc) {
    $CompiledOut = Join-Path $InstallerPayload "CompiledModAssemblies"
    $ModsOut = Join-Path $InstallerPayload "Mods\1118200"
    New-Item -ItemType Directory -Force -Path $CompiledOut | Out-Null
    New-Item -ItemType Directory -Force -Path $ModsOut | Out-Null
    $LocalFolderOverrides = @{
        "kortl-COMBAT Props Pack-local"   = "2137926802"
        "JUMBLR-TTW United Kingdom-local" = "3411634619"
        "Juancarlos-Hezbollah Mod-local"  = "3073992193"
    }
    $bundledCount = 0
    Get-ChildItem $LegacyCompiledSrc -Filter "*.dll" | ForEach-Object {
        $bn = $_.BaseName
        if ($bn -match "PPG Together|2951381040") { return }
        if ($FailedLegacyNames -contains $bn) { return }
        $id = $null
        if ($bn -match "-(\d+)$") {
            $id = $Matches[1]
        } elseif ($LocalFolderOverrides.ContainsKey($bn)) {
            $id = $LocalFolderOverrides[$bn]
        }
        if ($id) {
            $m1 = Join-Path $LegacyModsSrc "$id\mod.json"
            $m2 = Join-Path $SteamWorkshopSrc "$id\mod.json"
            $assetFolder = if (Test-Path $m1) { Split-Path $m1 } elseif (Test-Path $m2) { Split-Path $m2 } else { $null }
            if (-not $assetFolder) { return }
            $meta = Get-Content (Join-Path $assetFolder "mod.json") -Raw | ConvertFrom-Json
            if ($FailedLegacyNames -contains $meta.Name) { return }
            Copy-Item $_.FullName $CompiledOut -Force
            Copy-Item $assetFolder (Join-Path $ModsOut $id) -Recurse -Force
            $bundledCount++
        }
    }
    Write-Host "Bundled $bundledCount working legacy mods into Friend Installer" -ForegroundColor Green
}
}

$InstallerZip = Join-Path $Root "dist\PPGT-Friend-Installer.zip"
if (Test-Path $InstallerZip) { Remove-Item $InstallerZip -Force }
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($InstallerDist, $InstallerZip, [System.IO.Compression.CompressionLevel]::Optimal, $false)
Copy-Item $InstallerZip (Join-Path $Root "PPGT-Friend-Installer.zip") -Force
Write-Host "Staged Friend Installer: $InstallerZip (and root PPGT-Friend-Installer.zip)" -ForegroundColor Green

if (-not $SkipDistUpload -and -not [string]::IsNullOrWhiteSpace($DistSshTarget)) {
    Write-Host "`n=== 3C. UPLOAD INSTALLER TO SERVER ($DistSshTarget) ===" -ForegroundColor Cyan
    & scp -o BatchMode=yes -o StrictHostKeyChecking=accept-new -o ConnectTimeout=10 $InstallerZip "$DistSshTarget"
    if ($LASTEXITCODE -ne 0) { Write-Warning "Failed to upload installer to $DistSshTarget" }
    else { Write-Host "Uploaded PPGT-Friend-Installer.zip to $DistSshTarget" -ForegroundColor Green }
}

if (-not $SkipDeploy) {
    Write-Host "`n=== 4. DEPLOY BEPINEX + MOD TO PEOPLE PLAYGROUND ===" -ForegroundColor Cyan
    Copy-Item (Join-Path $InstallerPayload "*") $GameDir -Recurse -Force
    Write-Host "Deployed BepInEx + PPGT plugin to $GameDir" -ForegroundColor Green

    New-Item -ItemType Directory -Force -Path $ModTargetDir | Out-Null
    New-Item -ItemType Directory -Force -Path (Join-Path $ModTargetDir "Resources\Sprites") | Out-Null

    # Remove legacy .bytes files from target mod folder if present
    foreach ($legacy in @("0Harmony.bytes", "PPGT.bytes")) {
        $legacyPath = Join-Path $ModTargetDir $legacy
        if (Test-Path $legacyPath) { Remove-Item $legacyPath -Force }
    }

    Copy-Item (Join-Path $ModDist "Mod.cs") $ModTargetDir -Force
    Copy-Item (Join-Path $ModDist "mod.json") $ModTargetDir -Force
    Copy-Item (Join-Path $ModDist "thumb.png") $ModTargetDir -Force
    Copy-Item (Join-Path $ModDist "theme.json") $ModTargetDir -Force
    Copy-Item (Join-Path $ModDist "0Harmony.dll") $ModTargetDir -Force
    Copy-Item (Join-Path $ModDist "PPGT.dll") $ModTargetDir -Force
    Copy-Item (Join-Path $ModDist "hashes.txt") $ModTargetDir -Force
    Copy-Item (Join-Path $ModDist "Resources\Sprites\*.png") (Join-Path $ModTargetDir "Resources\Sprites") -Force
    Write-Host "Deployed mod to $ModTargetDir" -ForegroundColor Green
}

if (-not $SkipServerPublish) {
    Write-Host "`n=== 5. PUBLISH LINUX SERVER (linux-x64 self-contained) ===" -ForegroundColor Cyan
    $ServerDist = Join-Path $Root "dist\server-linux-x64"
    if (Test-Path $ServerDist) { Remove-Item $ServerDist -Recurse -Force }
    dotnet publish (Join-Path $Root "Server\PPGT.Server.csproj") `
        -c Release `
        -r linux-x64 `
        --self-contained true `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -o $ServerDist `
        --nologo
    if ($LASTEXITCODE -ne 0) { throw "Server linux-x64 publish failed" }
    Copy-Item (Join-Path $Root "Server\ppgt-server.service") $ServerDist -Force
    Copy-Item (Join-Path $Root "Server\setup.sh") $ServerDist -Force
    Copy-Item (Join-Path $Root "Server\Dockerfile") $ServerDist -Force
    Copy-Item (Join-Path $Root "Server\docker-compose.yml") $ServerDist -Force
    Copy-Item (Join-Path $Root "Server\README.md") $ServerDist -Force
    $serverHash = Get-Sha256Hex (Join-Path $ServerDist "PPGT.Server")
    Set-Content -Path (Join-Path $ServerDist "PPGT.Server.sha256") -Value "$serverHash  PPGT.Server" -Encoding ASCII
    $RootLinuxServerZip = Join-Path $Root "PPGT-Server-linux-x64.zip"
    if (Test-Path $RootLinuxServerZip) { Remove-Item $RootLinuxServerZip -Force }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [System.IO.Compression.ZipFile]::CreateFromDirectory($ServerDist, $RootLinuxServerZip, [System.IO.Compression.CompressionLevel]::Optimal, $false)
    Write-Host "Published Linux server to $ServerDist (SHA256: $serverHash) (and root PPGT-Server-linux-x64.zip)" -ForegroundColor Green

    Write-Host "`n=== 5B. PUBLISH WINDOWS LOCAL SERVER CAPSULE (win-x64) ===" -ForegroundColor Cyan
    $WinServerDist = Join-Path $Root "dist\server-win-x64"
    if (Test-Path $WinServerDist) { Remove-Item $WinServerDist -Recurse -Force }
    dotnet publish (Join-Path $Root "Server\PPGT.Server.csproj") `
        -c Release `
        -r win-x64 `
        --self-contained true `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -o $WinServerDist `
        --nologo
    if ($LASTEXITCODE -ne 0) { throw "Server win-x64 publish failed" }
    Copy-Item (Join-Path $Root "Server\start-local-server.bat") $WinServerDist -Force
    Copy-Item (Join-Path $Root "Server\start-local-server.ps1") $WinServerDist -Force
    Copy-Item (Join-Path $Root "Server\README.md") $WinServerDist -Force
    $RootWinServerZip = Join-Path $Root "PPGT-Server-win-x64.zip"
    if (Test-Path $RootWinServerZip) { Remove-Item $RootWinServerZip -Force }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [System.IO.Compression.ZipFile]::CreateFromDirectory($WinServerDist, $RootWinServerZip, [System.IO.Compression.CompressionLevel]::Optimal, $false)
    Write-Host "Published Windows local server capsule to $WinServerDist (and root PPGT-Server-win-x64.zip)" -ForegroundColor Green
}

if (-not $SkipTests) {
    Write-Host "`n=== 6. RUN TESTS ===" -ForegroundColor Cyan
    dotnet test (Join-Path $Root "Tests\PPGT.SmokeTests.csproj") -c Release --nologo
    if ($LASTEXITCODE -ne 0) { throw "Tests failed" }
}

Write-Host "`nBUILD COMPLETE." -ForegroundColor Green
