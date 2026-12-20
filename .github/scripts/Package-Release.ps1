<#
.SYNOPSIS
    Zips the Release plugin and controller output with versioned names.

.DESCRIPTION
    Reads the plugin version from NexusRelease\Plugin\manifest.xml and the controller version from
    NGController.exe, then writes NexusRelease\Zipped\NGPlugin_<version>.zip and
    NexusRelease\Zipped\NexusController-v<version>.zip. In GitHub Actions the versions and zip paths are
    written to GITHUB_OUTPUT as plugin_version, controller_version, plugin_zip and controller_zip.
#>
param([string] $RepoRoot = (Get-Location).Path)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem

$pluginDir = Join-Path $RepoRoot 'NexusRelease\Plugin'
$controllerDir = Join-Path $RepoRoot 'NexusRelease\Controller\bin'
$outputDir = Join-Path $RepoRoot 'NexusRelease\Zipped'

foreach ($d in $pluginDir, $controllerDir) {
    if (-not (Test-Path $d)) { throw "$d not found. Build the solution in Release first." }
}

$pluginVersion = ([xml](Get-Content (Join-Path $pluginDir 'manifest.xml') -Raw)).PluginManifest.Version
if (-not $pluginVersion) { throw 'Plugin version missing from manifest.xml.' }
$controllerVersion = (Get-Item (Join-Path $controllerDir 'NGController.exe')).VersionInfo.FileVersion
if (-not $controllerVersion) { throw 'Controller version missing from NGController.exe.' }

if (Test-Path $outputDir) { Remove-Item $outputDir -Recurse -Force }
New-Item -ItemType Directory $outputDir | Out-Null

$pluginZip = Join-Path $outputDir "NGPlugin_$pluginVersion.zip"
$controllerZip = Join-Path $outputDir "NexusController-v$controllerVersion.zip"

# Entries are written one by one with "/" separators: Compress-Archive and ZipFile.CreateFromDirectory in
# Windows PowerShell 5.1 store "\" separators, which extract as flat files with backslashes in their names on Linux.
function New-Zip([string] $SourceDir, [string] $ZipPath) {
    $SourceDir = (Resolve-Path $SourceDir).Path.TrimEnd('\') + '\'
    $zip = [IO.Compression.ZipFile]::Open($ZipPath, [IO.Compression.ZipArchiveMode]::Create)
    try {
        Get-ChildItem $SourceDir -Recurse -File | ForEach-Object {
            $name = $_.FullName.Substring($SourceDir.Length).Replace('\', '/')
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $_.FullName, $name, [IO.Compression.CompressionLevel]::Optimal)
        }
    } finally { $zip.Dispose() }
}
New-Zip $pluginDir $pluginZip
New-Zip $controllerDir $controllerZip

Write-Host "Plugin $pluginVersion -> $pluginZip"
Write-Host "Controller $controllerVersion -> $controllerZip"

if ($env:GITHUB_OUTPUT) {
    @(
        "plugin_version=$pluginVersion"
        "controller_version=$controllerVersion"
        "plugin_zip=$pluginZip"
        "controller_zip=$controllerZip"
        "plugin_size=$((Get-Item $pluginZip).Length)"
        "controller_size=$((Get-Item $controllerZip).Length)"
    ) | Out-File -FilePath $env:GITHUB_OUTPUT -Append -Encoding utf8
}
