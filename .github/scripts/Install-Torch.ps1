<#
.SYNOPSIS
    Installs or updates Torch and the Space Engineers dedicated server in a persistent folder for CI builds.

.DESCRIPTION
    Torch: compares the installed Torch.Server.exe build (last part of its file version) with the latest
    stable build on the Torch Jenkins server, and downloads torch-server.zip only when they differ.

    Dedicated server: compares the build id in steamapps\appmanifest_298740.acf with the current public
    build id reported by SteamCMD, and runs app_update only when they differ. This uses the same install
    layout as Torch.Server.exe (app 298740 installed into the Torch folder). Torch.Server.exe itself is not
    launched because it would start the server and never exit.

    SteamCMD exit codes are unreliable (7 is common on success), so results are checked against the app manifest.
#>
param(
    [Parameter(Mandatory)] [string] $TorchDir,
    # Must not be inside TorchDir. Defaults to a "steamcmd" folder next to TorchDir.
    [string] $SteamCmdDir,
    [string] $TorchBranch = 'master',
    [switch] $ForceTorch,
    [switch] $ValidateDedicatedServer
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

$AppId = 298740
New-Item -ItemType Directory -Force $TorchDir | Out-Null
$TorchDir = (Resolve-Path $TorchDir).Path
$tempDir = if ($env:RUNNER_TEMP) { $env:RUNNER_TEMP } else { [IO.Path]::GetTempPath() }

# Builds of other repositories on this machine use the same SteamCMD and dedicated server. They hold this file
# while they build. It is released when this step ends.
$lockFile = Join-Path (Split-Path $TorchDir -Parent) 'in-use.lock'
$giveUp = (Get-Date).AddHours(1)
$lock = $null
while (-not $lock) {
    try { $lock = [IO.File]::Open($lockFile, 'OpenOrCreate', 'ReadWrite', 'None') }
    catch [IO.IOException] {
        if ((Get-Date) -gt $giveUp) { throw }
        Write-Host "Another build is using $lockFile. Waiting."
        Start-Sleep 10
    }
}

# ---------------- Torch ----------------
$torchExe = Join-Path $TorchDir 'Torch.Server.exe'
$installedTorch = $null
if (Test-Path $torchExe) {
    $installedTorch = [int]([version](Get-Item $torchExe).VersionInfo.FileVersion).Revision
}

$jobUrl = "https://build.torchapi.com/job/Torch/job/$TorchBranch/lastStableBuild"
$latestTorch = $null
try {
    $latestTorch = [int](Invoke-RestMethod -Uri "$jobUrl/api/json?tree=number" -UseBasicParsing).number
} catch {
    if (-not $installedTorch) { throw "Cannot reach Torch Jenkins and Torch is not installed: $_" }
    Write-Warning "Cannot reach Torch Jenkins, keeping installed build $installedTorch. $_"
}

if ($latestTorch -and ($ForceTorch -or $installedTorch -ne $latestTorch)) {
    Write-Host "Torch: installed build $(if ($installedTorch) { $installedTorch } else { 'none' }), latest $latestTorch. Downloading."
    $zip = Join-Path $tempDir 'torch-server.zip'
    Invoke-WebRequest -Uri "$jobUrl/artifact/bin/torch-server.zip" -OutFile $zip -UseBasicParsing
    Expand-Archive -Path $zip -DestinationPath $TorchDir -Force
    Remove-Item $zip -Force
} else {
    Write-Host "Torch: build $installedTorch is up to date."
}
if (-not (Test-Path $torchExe)) { throw "Torch.Server.exe not found in $TorchDir." }
Write-Host "Torch version: $((Get-Item $torchExe).VersionInfo.FileVersion)"

# ---------------- Dedicated server ----------------
# SteamCMD must live outside the Torch folder: when the install dir contains SteamCMD's own folder, SteamCMD
# ignores force_install_dir ("Please set the game install path to something other than the Steam install folder")
# and installs into steamcmd\steamapps\common instead.
if (-not $SteamCmdDir) { $SteamCmdDir = Join-Path (Split-Path $TorchDir -Parent) 'steamcmd' }
$steamCmdDir = $SteamCmdDir
$steamCmd = Join-Path $steamCmdDir 'steamcmd.exe'

# One-time migration from the old layout (SteamCMD inside the Torch folder): move the already downloaded
# server files into the Torch folder so they are not downloaded again, then drop the nested SteamCMD.
$nestedSteamCmd = Join-Path $TorchDir 'steamcmd'
$strayInstall = Join-Path $nestedSteamCmd 'steamapps\common\SpaceEngineersDedicatedServer'
if ((Test-Path $strayInstall) -and -not (Test-Path (Join-Path $TorchDir 'DedicatedServer64'))) {
    Write-Host "Moving dedicated server files from $strayInstall to $TorchDir"
    Get-ChildItem $strayInstall -Force | ForEach-Object {
        $target = Join-Path $TorchDir $_.Name
        if (-not (Test-Path $target)) { Move-Item -LiteralPath $_.FullName -Destination $target }
    }
}
if ((Test-Path $nestedSteamCmd) -and ($nestedSteamCmd -ne $steamCmdDir)) {
    Write-Host "Removing nested SteamCMD folder $nestedSteamCmd"
    Remove-Item $nestedSteamCmd -Recurse -Force
}
if (-not (Test-Path $steamCmd)) {
    Write-Host 'Downloading SteamCMD'
    New-Item -ItemType Directory -Force $steamCmdDir | Out-Null
    $scZip = Join-Path $steamCmdDir 'steamcmd.zip'
    Invoke-WebRequest -Uri 'https://steamcdn-a.akamaihd.net/client/installer/steamcmd.zip' -OutFile $scZip -UseBasicParsing
    Expand-Archive -Path $scZip -DestinationPath $steamCmdDir -Force
    Remove-Item $scZip -Force
}

function Get-InstalledBuild {
    $manifest = Join-Path $TorchDir "steamapps\appmanifest_$AppId.acf"
    $dll = Join-Path $TorchDir 'DedicatedServer64\Sandbox.Game.dll'
    if (-not (Test-Path $manifest) -or -not (Test-Path $dll)) { return $null }
    $text = Get-Content $manifest -Raw
    # StateFlags 4 = fully installed; anything else means a partial or pending update.
    if ($text -notmatch '"StateFlags"\s+"4"') { return $null }
    if ($text -match '"buildid"\s+"(\d+)"') { return $Matches[1] }
    return $null
}

function Get-LatestBuild {
    # The first run after downloading SteamCMD only updates SteamCMD itself, so allow a second try.
    for ($i = 1; $i -le 2; $i++) {
        $out = & $steamCmd +login anonymous +app_info_update 1 +app_info_print $AppId +quit | Out-String
        if ($out -match '"branches"\s*\{\s*"public"\s*\{\s*"buildid"\s+"(\d+)"') { return $Matches[1] }
    }
    return $null
}

$installedBuild = Get-InstalledBuild
$latestBuild = Get-LatestBuild
if (-not $latestBuild) {
    if (-not $installedBuild) { throw 'Could not read the latest dedicated server build from Steam, and none is installed.' }
    Write-Warning "Could not read the latest dedicated server build from Steam, keeping installed build $installedBuild."
}

if ($latestBuild -and ($ValidateDedicatedServer -or $installedBuild -ne $latestBuild)) {
    Write-Host "Dedicated server: installed build $(if ($installedBuild) { $installedBuild } else { 'none' }), latest $latestBuild. Updating."
    $cmdArgs = @('+force_install_dir', $TorchDir, '+login', 'anonymous', '+app_update', $AppId)
    if ($ValidateDedicatedServer) { $cmdArgs += 'validate' }
    & $steamCmd @cmdArgs +quit
    Write-Host "SteamCMD exited with $LASTEXITCODE"

    $installedBuild = Get-InstalledBuild
    if ($installedBuild -ne $latestBuild) {
        Write-Host "---- Diagnostics: $TorchDir ----"
        Get-ChildItem $TorchDir -Force | Format-Table Mode, Name -AutoSize | Out-String | Write-Host
        $manifest = Join-Path $TorchDir "steamapps\appmanifest_$AppId.acf"
        if (Test-Path $manifest) { Get-Content $manifest | Select-Object -First 15 | Write-Host } else { Write-Host "No manifest at $manifest" }
        $ds = Join-Path $TorchDir 'DedicatedServer64'
        if (Test-Path $ds) { Write-Host "DedicatedServer64 has $((Get-ChildItem $ds).Count) entries; Sandbox.Game.dll present: $(Test-Path (Join-Path $ds 'Sandbox.Game.dll'))" }
        Get-ChildItem $TorchDir -Recurse -Filter 'Sandbox.Game.dll' -ErrorAction SilentlyContinue | ForEach-Object { Write-Host "Found: $($_.FullName)" }
        throw "Dedicated server update failed: manifest build is '$installedBuild', expected '$latestBuild'."
    }
} else {
    Write-Host "Dedicated server: build $installedBuild is up to date."
}

Write-Host "Torch and dedicated server (build $installedBuild) ready in $TorchDir"

if ($env:GITHUB_OUTPUT) {
    # Shown in the Discord notification.
    @(
        "torch_version=$((Get-Item $torchExe).VersionInfo.FileVersion)"
        "game_build=$installedBuild"
    ) | Out-File -FilePath $env:GITHUB_OUTPUT -Append -Encoding utf8
}
exit 0
