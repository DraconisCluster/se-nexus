<#
.SYNOPSIS
    Posts a Discord embed about a Build workflow run: a release, a failure, or (optionally) a passing build.

.DESCRIPTION
    Runs in the workflow's "notify" job after build and publish. Everything comes from environment variables:

      DISCORD_WEBHOOK_URL   webhook URL (secret). Nothing is sent when it is empty.
      DISCORD_USERNAME      optional bot name; defaults to the name set on the webhook in Discord
      DISCORD_AVATAR_URL    optional bot picture (public image URL); defaults to the webhook's picture
      NOTIFY_BUILDS         "true" to also post passing builds; failures and publishes are always posted.
      BUILD_RESULT          needs.build.result   (success, failure, cancelled, skipped)
      PUBLISH_RESULT        needs.publish.result
      PLUGIN_VERSION, CONTROLLER_VERSION, CONFIGURATION
      PLUGIN_STATUS, CONTROLLER_STATUS, PUBLISH_MESSAGE   from the publish step (uploaded, skipped, failed)
      PREV_TAG              previous release tag, start of the changelog for a release
      BEFORE_SHA            github.event.before, start of the commit list for a push
      GITHUB_TOKEN          to look up which job and step failed (needs actions: read)
    plus the standard GITHUB_* variables.

    A failure to post never fails the workflow; it is reported as a warning.
#>
$ErrorActionPreference = 'Stop'

if (-not $env:DISCORD_WEBHOOK_URL) { Write-Host 'DISCORD_WEBHOOK_URL is not set, skipping Discord notification.'; exit 0 }

$repo = $env:GITHUB_REPOSITORY
$server = $env:GITHUB_SERVER_URL
$runUrl = "$server/$repo/actions/runs/$($env:GITHUB_RUN_ID)"
$sha = $env:GITHUB_SHA
$short = $sha.Substring(0, 7)
$branch = $env:GITHUB_REF_NAME

$ProjectName = if ($env:PROJECT_NAME) { $env:PROJECT_NAME } else { 'NexusGlobal' }
$Green = 0x2ECC71; $Red = 0xE74C3C; $Blue = 0x3498DB; $Grey = 0x95A5A6

# ---------------- Decide what to post ----------------
$kind = $null
if ($env:PUBLISH_RESULT -in 'success', 'failure') {
    $kind = if ($env:PUBLISH_RESULT -eq 'failure') { 'publish-failed' }
            elseif ($env:PLUGIN_STATUS -eq 'uploaded' -or $env:CONTROLLER_STATUS -eq 'uploaded') { 'released' }
            else { 'nothing-new' }
} elseif ($env:BUILD_RESULT -eq 'failure') {
    $kind = 'build-failed'
} elseif ($env:BUILD_RESULT -eq 'success' -and $env:NOTIFY_BUILDS -eq 'true') {
    $kind = 'build-passed'
}
if (-not $kind) { Write-Host "Nothing to post (build: $($env:BUILD_RESULT), publish: $($env:PUBLISH_RESULT))."; exit 0 }

# ---------------- Commits ----------------
# git writes notices to stderr; with ErrorActionPreference Stop, Windows PowerShell 5.1 turns that into an error.
function Invoke-Git {
    $ErrorActionPreference = 'Continue'
    $out = & git @args 2>$null
    $script:GitExit = $LASTEXITCODE
    $out
}

function Get-Commits([string] $Range, [int] $Max) {
    $sep = [char]0x1f
    $lines = @(Invoke-Git log --no-merges "--format=%H$sep%h$sep%s" $Range)
    if ($script:GitExit -ne 0) { return @() }
    $lines | Where-Object { $_ } | ForEach-Object {
        $p = $_ -split $sep
        [pscustomobject]@{ Sha = $p[0]; Short = $p[1]; Subject = $p[2] }
    } | Select-Object -First $Max
}

# GitHub username of a commit's author. The git author name (user.name) is often a real name, so it is never posted.
$loginCache = @{}
function Get-GitHubLogin([string] $Sha) {
    if (-not $env:GITHUB_TOKEN) { return $null }
    if ($loginCache.ContainsKey($Sha)) { return $loginCache[$Sha] }
    $login = $null
    try {
        $c = Invoke-RestMethod -Uri "$($env:GITHUB_API_URL)/repos/$repo/commits/$Sha" -UseBasicParsing `
            -Headers @{ Authorization = "Bearer $($env:GITHUB_TOKEN)"; Accept = 'application/vnd.github+json' }
        if ($c.author -and $c.author.login) { $login = $c.author.login }
    } catch { }
    $loginCache[$Sha] = $login
    $login
}

function Format-Commits($Commits, [int] $Total) {
    if (-not $Commits) { return '_No commits._' }
    $text = ($Commits | ForEach-Object {
        $subject = $_.Subject -replace '([\\*_`~|>\[\]])', '\$1'
        if ($subject.Length -gt 90) { $subject = $subject.Substring(0, 87) + '...' }
        $login = Get-GitHubLogin $_.Sha
        "[``$($_.Short)``]($server/$repo/commit/$($_.Sha)) $subject" + $(if ($login) { " - [$login]($server/$login)" } else { '' })
    }) -join "`n"
    if ($Total -gt @($Commits).Count) { $text += "`n...and $($Total - @($Commits).Count) more" }
    $text
}

$range = $null
if ($kind -in 'released', 'nothing-new', 'publish-failed') {
    if ($env:PREV_TAG) { $range = "$($env:PREV_TAG)..$sha" }
} elseif ($env:BEFORE_SHA -and $env:BEFORE_SHA -notmatch '^0+$') {
    Invoke-Git cat-file -e "$($env:BEFORE_SHA)^{commit}" | Out-Null
    if ($script:GitExit -eq 0) { $range = "$($env:BEFORE_SHA)..$sha" }
}
if ($range) {
    $total = @(Invoke-Git rev-list --no-merges $range).Count
    $commits = @(Get-Commits -Range $range -Max 10)
} else {
    # No known starting point (first release, manual build, new branch): show the head commit, or the last 10 for a release.
    $commits = @(Get-Commits -Range $sha -Max $(if ($kind -like 'build-*') { 1 } else { 10 }))
    $total = $commits.Count
}

# ---------------- Failed jobs and steps ----------------
function Get-FailedSteps {
    if (-not $env:GITHUB_TOKEN) { return $null }
    try {
        $jobs = Invoke-RestMethod -Uri "$($env:GITHUB_API_URL)/repos/$repo/actions/runs/$($env:GITHUB_RUN_ID)/jobs" `
            -Headers @{ Authorization = "Bearer $($env:GITHUB_TOKEN)"; Accept = 'application/vnd.github+json' } -UseBasicParsing
        $failed = foreach ($j in $jobs.jobs | Where-Object conclusion -eq 'failure') {
            $steps = @($j.steps | Where-Object conclusion -eq 'failure' | ForEach-Object name)
            "[$($j.name)]($($j.html_url))" + $(if ($steps) { ': ' + ($steps -join ', ') } else { '' })
        }
        if ($failed) { return ($failed -join "`n") }
    } catch { Write-Warning "Could not read job details: $($_.Exception.Message)" }
    return $null
}

function Format-Status([string] $Status) {
    switch ($Status) {
        'uploaded' { 'Uploaded' }
        'skipped'  { 'Already published' }
        'failed'   { '**Failed**' }
        default    { 'Not run' }
    }
}

function Format-Size([string] $Bytes) {
    if (-not $Bytes) { return $null }
    $b = [double]$Bytes
    if ($b -ge 1MB) { return '{0:N1} MB' -f ($b / 1MB) }
    '{0:N0} KB' -f ($b / 1KB)
}

# Version, size and status joined by middle dots, e.g. `v3.03.26` . 4.2 MB . Uploaded; unknown parts are left out.
function Format-Product([string] $Version, [string] $Size, [string] $Status) {
    $parts = @()
    if ($Version) { $parts += "``$Version``" }
    $s = Format-Size $Size; if ($s) { $parts += $s }
    if ($Status) { $parts += (Format-Status $Status) }
    # The middle dot is built from its code point: Windows PowerShell 5.1 reads this BOM-less file as ANSI.
    if ($parts) { $parts -join " $([char]0x00B7) " } else { 'n/a' }
}

# Time from the start of this run until now, e.g. "4m 12s".
function Get-RunDuration {
    if (-not $env:GITHUB_TOKEN) { return $null }
    try {
        $run = Invoke-RestMethod -Uri "$($env:GITHUB_API_URL)/repos/$repo/actions/runs/$($env:GITHUB_RUN_ID)" -UseBasicParsing `
            -Headers @{ Authorization = "Bearer $($env:GITHUB_TOKEN)"; Accept = 'application/vnd.github+json' }
        $span = (Get-Date).ToUniversalTime() - ([datetime]$run.run_started_at).ToUniversalTime()
        if ($span.TotalHours -ge 1) { return '{0}h {1}m' -f [int][math]::Floor($span.TotalHours), $span.Minutes }
        return '{0}m {1}s' -f [int][math]::Floor($span.TotalMinutes), $span.Seconds
    } catch { Write-Warning "Could not read run start time: $($_.Exception.Message)" }
    $null
}

# ---------------- Embed ----------------
$fields = @()
$trigger = if ($env:GITHUB_EVENT_NAME -eq 'workflow_dispatch') { 'manual run' } else { $env:GITHUB_EVENT_NAME }
$footer = "$branch @ $short | $trigger"
$pluginField = @{ name = 'Plugin'; value = (Format-Product $env:PLUGIN_VERSION $env:PLUGIN_SIZE $env:PLUGIN_STATUS); inline = $true }
$controllerField = @{ name = 'Controller'; value = (Format-Product $env:CONTROLLER_VERSION $env:CONTROLLER_SIZE $env:CONTROLLER_STATUS); inline = $true }

switch ($kind) {
    'released' {
        $title = "$ProjectName released"
        $color = $Green
        $fields += $pluginField, $controllerField
        $header = if ($env:PREV_TAG) { "**Changes since ``$($env:PREV_TAG)``**" } else { '**Recent changes**' }
        $description = "$header`n$(Format-Commits $commits $total)"
    }
    'nothing-new' {
        $title = "$ProjectName publish ran, nothing new to release"
        $color = $Grey
        $fields += $pluginField, $controllerField
        $description = 'Both versions are already published. Raise the plugin version in `NGPlugin/manifest.xml` or the controller version to release.'
    }
    'publish-failed' {
        $title = "$ProjectName publish failed"
        $color = $Red
        $fields += $pluginField, $controllerField
        if ($env:PUBLISH_MESSAGE) { $fields += @{ name = 'Error'; value = "``````$($env:PUBLISH_MESSAGE)``````"; inline = $false } }
        $description = "[Open the run log]($runUrl)"
    }
    'build-failed' {
        $title = "$ProjectName build failed on $branch"
        $color = $Red
        $failedSteps = Get-FailedSteps
        if ($failedSteps) { $fields += @{ name = 'Failed'; value = $failedSteps; inline = $false } }
        $description = "$(Format-Commits $commits $total)`n`n[Open the run log]($runUrl)"
    }
    'build-passed' {
        $title = "$ProjectName build passed on $branch"
        $color = $Blue
        if ($env:PLUGIN_VERSION) { $fields += $pluginField }
        if ($env:CONTROLLER_VERSION) { $fields += $controllerField }
        $fields += @{ name = 'Configuration'; value = $env:CONFIGURATION; inline = $true }
        $description = Format-Commits $commits $total
    }
}

# Common to every message: what it was built against and how long the run took.
$builtAgainst = @()
if ($env:TORCH_VERSION) { $builtAgainst += "Torch ``$($env:TORCH_VERSION)``" }
if ($env:GAME_BUILD) { $builtAgainst += "SE DS build ``$($env:GAME_BUILD)``" }
if ($builtAgainst) { $fields += @{ name = 'Built against'; value = ($builtAgainst -join "`n"); inline = $true } }
$duration = Get-RunDuration
if ($duration) { $fields += @{ name = 'Duration'; value = $duration; inline = $true } }
if ($description.Length -gt 4000) { $description = $description.Substring(0, 3997) + '...' }

$payload = @{
    embeds   = @(@{
        author      = @{ name = $env:GITHUB_ACTOR; url = "$server/$($env:GITHUB_ACTOR)"; icon_url = "$server/$($env:GITHUB_ACTOR).png?size=64" }
        title       = $title
        url         = $runUrl
        color       = $color
        description = $description
        fields      = $fields
        footer      = @{ text = $footer }
        timestamp   = (Get-Date).ToUniversalTime().ToString('o')
    })
}

# Optional overrides; without them Discord uses the name and picture set on the webhook itself.
if ($env:DISCORD_USERNAME) { $payload.username = $env:DISCORD_USERNAME }
if ($env:DISCORD_AVATAR_URL) { $payload.avatar_url = $env:DISCORD_AVATAR_URL }

$json = $payload | ConvertTo-Json -Depth 6
try {
    Invoke-RestMethod -Uri $env:DISCORD_WEBHOOK_URL -Method Post -ContentType 'application/json; charset=utf-8' `
        -Body ([Text.Encoding]::UTF8.GetBytes($json)) -UseBasicParsing | Out-Null
    Write-Host "Posted '$title' to Discord."
} catch {
    Write-Host "::warning::Discord notification failed: $($_.Exception.Message)"
}
exit 0
