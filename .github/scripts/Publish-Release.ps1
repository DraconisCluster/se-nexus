<#
.SYNOPSIS
    Uploads the plugin zip to torchapi.com and the controller zip to the release server over SSH.

.DESCRIPTION
    Settings come from environment variables so secrets never appear in the workflow file or on a command line:

      TORCH_API_USERNAME     torchapi.com plugin author name
      TORCH_API_SECRET       torchapi.com upload secret                      (secret)
      NEXUS_SSH_HOST         release server host name
      NEXUS_SSH_USER         SSH user
      NEXUS_RELEASE_PATH     folder on the server for controller zips
      NEXUS_SSH_KEY          private key for NEXUS_SSH_USER, OpenSSH format  (secret)
        or NEXUS_SSH_KEY_FILE  path to that key on the runner, e.g. one already on the build server
      NEXUS_SSH_KNOWN_HOSTS  known_hosts line(s) for the server; the host key is checked strictly

    The key and secret are written to files under RUNNER_TEMP for the duration of the upload and deleted afterwards.
#>
param(
    [Parameter(Mandatory)] [string] $PluginZip,
    [Parameter(Mandatory)] [string] $ControllerZip,
    [string] $UpdateNote = 'Automated upload from GitHub Actions'
)

$ErrorActionPreference = 'Stop'

if (-not $env:NEXUS_SSH_KEY -and -not $env:NEXUS_SSH_KEY_FILE) { throw 'Set NEXUS_SSH_KEY (key text) or NEXUS_SSH_KEY_FILE (path to a key on the runner).' }
foreach ($name in 'TORCH_API_USERNAME', 'TORCH_API_SECRET', 'NEXUS_SSH_HOST', 'NEXUS_SSH_USER', 'NEXUS_RELEASE_PATH', 'NEXUS_SSH_KNOWN_HOSTS') {
    if (-not [Environment]::GetEnvironmentVariable($name)) { throw "Environment variable $name is not set." }
}
foreach ($f in $PluginZip, $ControllerZip) { if (-not (Test-Path $f)) { throw "$f not found." } }

$tempRoot = if ($env:RUNNER_TEMP) { $env:RUNNER_TEMP } else { [IO.Path]::GetTempPath() }
$work = Join-Path $tempRoot ("publish-" + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory $work | Out-Null

function Write-PrivateFile([string] $Path, [string] $Content) {
    # LF line endings and no BOM; OpenSSH rejects keys with CRLF or a BOM.
    [IO.File]::WriteAllText($Path, ($Content.Trim() -replace "`r`n", "`n") + "`n", (New-Object Text.UTF8Encoding($false)))
    Set-OwnerOnly $Path
}

function Set-OwnerOnly([string] $Path) {
    # Only the current account may read it; OpenSSH refuses private keys other accounts can read.
    # Grant by SID: a runner service running as Local System or Network Service reports a machine
    # account name (e.g. "HOST$") that icacls cannot resolve.
    $sid = [Security.Principal.WindowsIdentity]::GetCurrent().User.Value
    $out = icacls $Path /inheritance:r /grant:r "*$($sid):F" 2>&1
    if ($LASTEXITCODE -ne 0) { throw "Could not restrict permissions on ${Path}: $out" }
}

$summary = @()
$failed = $false
$pluginStatus = 'not run'
$controllerStatus = 'not run'
$pluginMessage = ''
try {
    # ---------------- torchapi.com ----------------
    $secretFile = Join-Path $work 'torch-secret.txt'
    [IO.File]::WriteAllText($secretFile, $env:TORCH_API_SECRET.Trim(), (New-Object Text.UTF8Encoding($false)))
    Set-OwnerOnly $secretFile
    $responseFile = Join-Path $work 'torch-response.txt'

    Write-Host "Uploading $(Split-Path $PluginZip -Leaf) to torchapi.com"
    # --form-string sends values literally; "secret=<file" reads the value from a file so it is not on the command line.
    $status = & "$env:SystemRoot\System32\curl.exe" -sS -o $responseFile -w '%{http_code}' `
        -F "uploadZip=@$PluginZip;type=application/zip" `
        --form-string "updateNote=$UpdateNote" `
        --form-string "username=$env:TORCH_API_USERNAME" `
        --form-string 'action=update' `
        -F "secret=<$secretFile" `
        'https://torchapi.com/api/plugins/upload'
    $body = if (Test-Path $responseFile) { (Get-Content $responseFile -Raw) } else { '' }
    $errorMessage = ''
    try { $errorMessage = [string](($body | ConvertFrom-Json).error_message) } catch { $errorMessage = ($body -replace '\s+', ' ').Trim() }
    Write-Host "torchapi.com HTTP $status $errorMessage"

    if ($status -match '^2' -and $errorMessage -match 'not greater than current version') {
        # This plugin version is already on torchapi.com; bump the version in manifest.xml to publish a new one.
        $pluginStatus = 'skipped'; $pluginMessage = $errorMessage
        $summary += "- Plugin ``$(Split-Path $PluginZip -Leaf)`` already on torchapi.com, skipped ($errorMessage)"
    } elseif ($status -notmatch '^2' -or $errorMessage.Trim()) {
        $failed = $true
        $pluginStatus = 'failed'; $pluginMessage = "HTTP $status $errorMessage"
        $summary += "- Plugin upload to torchapi.com **failed** (HTTP $status): $errorMessage"
    } else {
        $pluginStatus = 'uploaded'
        $summary += "- Plugin uploaded to torchapi.com: ``$(Split-Path $PluginZip -Leaf)``"
    }

    # ---------------- Release server (SSH) ----------------
    if ($env:NEXUS_SSH_KEY) {
        $keyFile = Join-Path $work 'id_release'
        Write-PrivateFile $keyFile $env:NEXUS_SSH_KEY
    } else {
        $keyFile = $env:NEXUS_SSH_KEY_FILE
        if (-not (Test-Path $keyFile)) { throw "SSH key file $keyFile not found on the runner." }
    }
    $knownHosts = Join-Path $work 'known_hosts'
    Write-PrivateFile $knownHosts $env:NEXUS_SSH_KNOWN_HOSTS

    # Host keys are public, so list what was provided to make a wrong or partial NEXUS_SSH_KNOWN_HOSTS easy to spot.
    $hostLines = @(Get-Content $knownHosts | Where-Object { $_ -and -not $_.StartsWith('#') })
    Write-Host "NEXUS_SSH_KNOWN_HOSTS has $($hostLines.Count) key line(s):"
    $hostLines | ForEach-Object { $p = $_ -split '\s+'; Write-Host "  host=$($p[0]) type=$($p[1])" }
    $hostNames = $hostLines | ForEach-Object { ($_ -split '\s+')[0] -split ',' }
    $hashed = @($hostNames | Where-Object { $_.StartsWith('|1|') }).Count -gt 0
    if (-not $hashed -and $hostNames -notcontains $env:NEXUS_SSH_HOST -and $hostNames -notcontains "[$($env:NEXUS_SSH_HOST)]:22") {
        throw "NEXUS_SSH_KNOWN_HOSTS has no line for '$($env:NEXUS_SSH_HOST)'. Set it to the full output of: ssh-keyscan $($env:NEXUS_SSH_HOST)"
    }

    $sshOpts = @('-i', $keyFile, '-o', "UserKnownHostsFile=$knownHosts", '-o', 'StrictHostKeyChecking=yes', '-o', 'BatchMode=yes', '-o', 'IdentitiesOnly=yes')
    $target = "$($env:NEXUS_SSH_USER)@$($env:NEXUS_SSH_HOST)"
    $remoteName = Split-Path $ControllerZip -Leaf
    $remoteFile = "$($env:NEXUS_RELEASE_PATH.TrimEnd('/'))/$remoteName"
    $ssh = "$env:SystemRoot\System32\OpenSSH\ssh.exe"
    $scp = "$env:SystemRoot\System32\OpenSSH\scp.exe"

    $exists = (& $ssh @sshOpts $target "test -f '$remoteFile' && echo exists || echo missing" | Out-String).Trim()
    if ($LASTEXITCODE -ne 0) { throw "SSH connection to $target failed (exit $LASTEXITCODE)." }

    if ($exists -eq 'exists') {
        Write-Host "$remoteFile already exists on the server, skipping upload."
        $controllerStatus = 'skipped'
        $summary += "- Controller ``$remoteName`` already on $($env:NEXUS_SSH_HOST), skipped"
    } else {
        Write-Host "Uploading $remoteName to ${target}:$($env:NEXUS_RELEASE_PATH)"
        & $scp @sshOpts $ControllerZip "${target}:$remoteFile"
        if ($LASTEXITCODE -ne 0) { throw "scp failed (exit $LASTEXITCODE)." }
        $controllerStatus = 'uploaded'
        $summary += "- Controller uploaded to $($env:NEXUS_SSH_HOST): ``$remoteName``"
    }
}
catch {
    $failed = $true
    if ($controllerStatus -eq 'not run') { $controllerStatus = 'failed' }
    $pluginMessage = if ($pluginMessage) { $pluginMessage } else { $_.Exception.Message }
    $summary += "- **Error:** $($_.Exception.Message)"
    Write-Host "::error::$($_.Exception.Message)"
}
finally {
    Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
    if ($env:GITHUB_OUTPUT) {
        # Read by the tag step and the Discord notification.
        @("plugin_status=$pluginStatus", "controller_status=$controllerStatus", "message=$($pluginMessage -replace '[\r\n]+', ' ')") |
            Out-File -FilePath $env:GITHUB_OUTPUT -Append -Encoding utf8
    }
    if ($env:GITHUB_STEP_SUMMARY) { (@('### Publish') + $summary) | Out-File $env:GITHUB_STEP_SUMMARY -Append -Encoding utf8 }
    $summary | Write-Host
}

if ($failed) { exit 1 }
