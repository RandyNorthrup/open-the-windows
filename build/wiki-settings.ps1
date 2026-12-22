# SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
# SPDX-License-Identifier: MIT

<#
.SYNOPSIS
    Writes the settings reference pages of the wiki from the catalog.

.DESCRIPTION
    The wiki has one page per category that explains every setting. The prose at
    the top of each page is written by hand; everything between the two markers

        <!-- settings:start -->
        <!-- settings:end -->

    is replaced by this script with the settings of that category, read from
    catalog/ and grouped under the same headings the app uses (parsed from
    SettingTopics.cs, so the app and the wiki cannot drift apart).

    Run it after a catalog change, in a clone of the wiki repository, then review
    the diff there:

        pwsh build/wiki-settings.ps1 -WikiPath ../open-the-windows.wiki
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string] $WikiPath
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$startMarker = '<!-- settings:start -->'
$endMarker = '<!-- settings:end -->'
$noTopic = 'Other settings'

$pages = @(
    @{ Category = 'Privacy'; File = 'Privacy-Settings.md' }
    @{ Category = 'Security'; File = 'Security-Settings.md' }
    @{ Category = 'Performance'; File = 'Performance-Settings.md' }
    @{ Category = 'Debloat'; File = 'Debloat-Settings.md' }
    @{ Category = 'Shell'; File = 'Taskbar-and-Explorer-Settings.md' }
    @{ Category = 'Updates'; File = 'Windows-Update-Settings.md' }
)

# Colored circles (green, yellow, orange, red), as code points to keep this file ASCII.
$riskMarks = @{ Safe = 0x1F7E2; Caution = 0x1F7E1; Advanced = 0x1F7E0; Breaking = 0x1F534 }
$separator = " $([char]0x00B7) "
$hiveNames = @{ LocalMachine = 'HKLM'; User = 'HKCU' }

# The topic table of the app: one row per heading, in display order.
function Read-TopicTable {
    $source = Get-Content -Raw -Path (Join-Path $repoRoot 'src/OpenTheWindows.App/Resources/SettingTopics.cs')
    $rows = [regex]::Matches($source, '\(Category\.(\w+), "([^"]+)", \[([^\]]+)\]\)')
    if ($rows.Count -eq 0) {
        throw 'No topics were found in SettingTopics.cs; its format has changed.'
    }

    foreach ($row in $rows) {
        $segments = @([regex]::Matches($row.Groups[3].Value, '"([^"]+)"') | ForEach-Object { $_.Groups[1].Value })
        [pscustomobject]@{ Category = $row.Groups[1].Value; Title = $row.Groups[2].Value; Segments = $segments }
    }
}

function Read-CatalogEntry {
    $folders = 'debloat', 'performance', 'privacy', 'security', 'shell', 'updates'
    foreach ($folder in $folders) {
        $files = Get-ChildItem -Path (Join-Path $repoRoot "catalog/$folder") -Filter '*.json' | Sort-Object -Property Name
        foreach ($file in $files) {
            $document = Get-Content -Raw -Path $file.FullName | ConvertFrom-Json
            if ($document.PSObject.Properties.Name -contains 'entries') {
                $document.entries
            }
        }
    }
}

# Catalog prose is plain text; keep Markdown and HTML from reading it as markup.
function ConvertTo-MarkdownText([string] $Text) {
    $Text.Replace('\', '\\').Replace('<', '&lt;').Replace('*', '\*').Replace('_', '\_').Replace('`', '\`')
}

function Format-Value($Value) {
    if ($null -eq $Value) { return '(removed)' }
    if ($Value -is [array]) { return ($Value -join ', ') }
    if ($Value -is [string] -and $Value.Length -eq 0) { return '(empty)' }
    return [string]$Value
}

function Format-Action($Action) {
    switch ($Action.kind) {
        'Registry' {
            if (-not $hiveNames.ContainsKey($Action.hive)) { throw "The registry hive '$($Action.hive)' has no wiki text." }
            $name = if ($Action.name) { $Action.name } else { '(Default)' }
            "Registry: ``$($hiveNames[$Action.hive])\$($Action.path)``, ``$name`` = ``$(Format-Value $Action.value)`` ($($Action.type))"
        }
        'Service' { "Service: ``$($Action.name)`` set to $($Action.startType) (normally $($Action.default))" }
        'ScheduledTask' { "Scheduled task: ``$($Action.path)`` $(if ($Action.enabled) { 'on' } else { 'off' })" }
        'Appx' { "App removal: ``$($Action.packageFamilyName)``" }
        'OptionalFeature' { "Windows feature: ``$($Action.name)`` $(if ($Action.enabled) { 'on' } else { 'off' })" }
        'DefenderPreference' { "Microsoft Defender: ``$($Action.property)`` = ``$(Format-Value $Action.value)``" }
        'PowerSetting' { "Power plan: ``$($Action.settingGuid)`` = $($Action.acValue) plugged in, $($Action.dcValue) on battery" }
        'SecurityPolicy' { "Local security policy: ``$($Action.setting)`` = ``$($Action.value)``" }
        'Command' { "Command: ``$($Action.executable) $($Action.arguments -join ' ')``" }
        default { throw "The action kind '$($Action.kind)' has no wiki text." }
    }
}

function Format-Audience($Entry) {
    $limits = @()
    if ($Entry.appliesTo.editions.Count -gt 0) { $limits += $Entry.appliesTo.editions -join ', ' }
    if ($Entry.appliesTo.minBuild) { $limits += "build $($Entry.appliesTo.minBuild) or later" }
    if ($Entry.appliesTo.maxBuild) { $limits += "build $($Entry.appliesTo.maxBuild) or earlier" }
    if ($Entry.appliesTo.architectures.Count -gt 0) { $limits += $Entry.appliesTo.architectures -join ', ' }
    if ($limits.Count -eq 0) { 'every supported Windows 11 PC' } else { $limits -join '; ' }
}

function Format-Restart([string] $Requirement) {
    switch ($Requirement) {
        'None' { 'takes effect at once' }
        'ExplorerRestart' { 'needs File Explorer restarted' }
        'SignOut' { 'needs you to sign out and in' }
        'Reboot' { 'needs a restart of the PC' }
        default { throw "The restart requirement '$Requirement' has no wiki text." }
    }
}

function Format-Entry($Entry) {
    $risk = "$([char]::ConvertFromUtf32($riskMarks[$Entry.risk])) $($Entry.risk)"
    $summary = @($risk, "$($Entry.level) level", (Format-Restart $Entry.requires))
    if ($Entry.status -ne 'Verified') { $summary += "**$($Entry.status)**" }
    "#### $(ConvertTo-MarkdownText $Entry.title)"
    ''
    $summary -join $separator
    ''
    ConvertTo-MarkdownText $Entry.description
    ''
    "- **Why you might want it:** $(ConvertTo-MarkdownText $Entry.rationale)"
    foreach ($effect in $Entry.sideEffects) {
        "- **Watch out for:** $(ConvertTo-MarkdownText $effect)"
    }

    $removal = $Entry.actions | Where-Object { $_.kind -eq 'Appx' } | Select-Object -First 1
    if ($removal) {
        "- **How to get it back:** $(ConvertTo-MarkdownText $removal.reinstallHint)"
    }

    ''
    '<details><summary>Technical details</summary>'
    ''
    "- Id: ``$($Entry.id)``"
    "- Changes: $(if ($Entry.scope -eq 'User') { "the signed-in user's own settings" } else { 'the whole PC' })"
    "- For: $(Format-Audience $Entry)"
    foreach ($action in $Entry.actions) {
        "- $(Format-Action $action)"
    }

    foreach ($source in $Entry.sources) {
        "- Source: <$source>"
    }

    ''
    '</details>'
    ''
}

function Get-Topic($Entry, $Topics) {
    $segment = ($Entry.id -split '\.')[1]
    $match = $Topics | Where-Object { $_.Category -eq $Entry.category -and $_.Segments -contains $segment } | Select-Object -First 1
    if ($match) { $match.Title } else { $noTopic }
}

function Format-CategoryBody([string] $Category, $Entries, $Topics) {
    $titles = @($Topics | Where-Object { $_.Category -eq $Category } | ForEach-Object { $_.Title }) + $noTopic
    $groups = $Entries | Where-Object { $_.category -eq $Category } | Group-Object -Property { Get-Topic -Entry $_ -Topics $Topics } -AsHashTable -AsString

    '| Topic | Settings |'
    '| --- | --- |'
    foreach ($title in $titles | Where-Object { $groups.ContainsKey($_) }) {
        $anchor = $title.ToLowerInvariant() -replace '[^a-z0-9 -]', '' -replace ' ', '-'
        "| [$title](#$anchor) | $($groups[$title].Count) |"
    }

    ''
    foreach ($title in $titles | Where-Object { $groups.ContainsKey($_) }) {
        "### $title"
        ''
        foreach ($entry in $groups[$title]) {
            Format-Entry -Entry $entry
        }
    }
}

$topics = @(Read-TopicTable)
$entries = @(Read-CatalogEntry)
foreach ($target in $pages) {
    $category = $target.Category
    $path = Join-Path $WikiPath $target.File
    $page = Get-Content -Raw -Path $path
    $start = $page.IndexOf($startMarker, [StringComparison]::Ordinal)
    $end = $page.IndexOf($endMarker, [StringComparison]::Ordinal)
    if ($start -lt 0 -or $end -lt $start) {
        throw "$path has no '$startMarker' ... '$endMarker' block to fill."
    }

    $body = (Format-CategoryBody -Category $category -Entries $entries -Topics $topics) -join "`n"
    $before = $page.Substring(0, $start + $startMarker.Length)
    $updated = "$before`n`n$body$($page.Substring($end))"
    Set-Content -Path $path -Value $updated -NoNewline -Encoding utf8NoBOM
    $count = @($entries | Where-Object { $_.category -eq $category }).Count
    Write-Host ('{0,-40} {1,4} settings' -f $target.File, $count)
}
