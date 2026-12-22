# SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
# SPDX-License-Identifier: MIT

<#
.SYNOPSIS
    Runs every quality gate for Open the Windows and fails on any blocking issue.

.DESCRIPTION
    One command, same in CI and on a developer machine:

        pwsh build/quality.ps1            # everything
        pwsh build/quality.ps1 -Ci        # locked restore, no auto-fix, CI annotations
        pwsh build/quality.ps1 -Only test # a single gate (restore, format, build, test, coverage,
                                          #   catalog, secrets, sast, duplication, markdown, powershell)

    Gates (see README.md "Quality gates" for the exact command each runs):
      restore      dotnet restore (locked mode in CI) + NuGetAudit (vulnerable/deprecated packages fail restore)
      format       dotnet format --verify-no-changes
      build        dotnet build -c Release (TreatWarningsAsErrors, AnalysisLevel latest-all, style enforced,
                   dead code, banned APIs, unused references)
      test         dotnet test (Microsoft.Testing.Platform) with Cobertura coverage
      coverage     ReportGenerator merge + minimum thresholds (line/branch)
      catalog      built otw.exe validates the embedded catalog; proven to fail on tests/fixtures/catalog-bad
      secrets      gitleaks over git history and the working tree
      sast         semgrep (p/csharp, p/secrets, p/github-actions)
      duplication  jscpd
      markdown     markdownlint-cli2
      powershell   PSScriptAnalyzer over build/ scripts (fails on any record)
      mutation     Stryker.NET (opt-in only; NOT part of 'all'). Report-only; currently DEFERRED
                   because Stryker does not support Microsoft.Testing.Platform yet

    Every gate has been observed to fail on a deliberately broken input before
    being trusted.
#>
[CmdletBinding()]
param(
    [switch] $Ci,
    [ValidateSet('all', 'restore', 'format', 'build', 'test', 'coverage', 'catalog', 'secrets', 'sast', 'duplication', 'markdown', 'powershell', 'mutation')]
    [string] $Only = 'all'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
Set-Location $repoRoot

# Coverage thresholds are load-bearing. Raise them; do not lower them to make a build pass.
$minimumLineCoverage = 90
$minimumBranchCoverage = 80

# Pinned tool versions live in one place each: .config/dotnet-tools.json (dotnet tools),
# package.json (node tools), build/requirements-tools.txt (semgrep), and winget for gitleaks.
$semgrepVenv = Join-Path $repoRoot '.venv-tools'
$solution = 'OpenTheWindows.slnx'
$coverageDir = Join-Path $repoRoot 'artifacts/coverage'

$dotnetExe = 'dotnet'
if ($IsWindows -and (Test-Path 'C:\Program Files\dotnet\dotnet.exe')) {
    # This machine may have the x86 host earlier on PATH; the x64 host owns the SDK.
    $dotnetExe = 'C:\Program Files\dotnet\dotnet.exe'
}

$results = [System.Collections.Generic.List[pscustomobject]]::new()
$ciMode = [bool] $Ci
$runOnly = $Only

function Invoke-Gate {
    param(
        [Parameter(Mandatory)] [string] $Name,
        [Parameter(Mandatory)] [scriptblock] $Body
    )
    if ($runOnly -ne 'all' -and $runOnly -ne $Name) {
        return
    }
    Write-Host ''
    Write-Host "==> $Name" -ForegroundColor Cyan
    $stopwatch = [System.Diagnostics.Stopwatch]::StartNew()
    $global:LASTEXITCODE = 0
    $failed = $false
    try {
        & $Body
        if ($LASTEXITCODE -ne 0) {
            $failed = $true
        }
    }
    catch {
        Write-Host $_.Exception.Message -ForegroundColor Red
        if ($_.ScriptStackTrace) {
            Write-Host $_.ScriptStackTrace -ForegroundColor DarkGray
        }
        $failed = $true
    }
    $stopwatch.Stop()
    $status = if ($failed) { 'FAIL' } else { 'PASS' }
    $color = if ($failed) { 'Red' } else { 'Green' }
    Write-Host ("<== {0} {1} ({2:n1}s)" -f $Name, $status, $stopwatch.Elapsed.TotalSeconds) -ForegroundColor $color
    $results.Add([pscustomobject]@{ Gate = $Name; Status = $status; Seconds = [math]::Round($stopwatch.Elapsed.TotalSeconds, 1) })
}

function Get-GitleaksPath {
    $cmd = Get-Command gitleaks -ErrorAction SilentlyContinue
    if ($cmd) {
        return $cmd.Source
    }
    $wingetPkg = Join-Path $env:LOCALAPPDATA 'Microsoft\WinGet\Packages'
    if (Test-Path $wingetPkg) {
        $found = Get-ChildItem $wingetPkg -Recurse -Filter 'gitleaks.exe' -ErrorAction SilentlyContinue | Select-Object -First 1
        if ($found) {
            return $found.FullName
        }
    }
    throw 'gitleaks not found. Install: winget install Gitleaks.Gitleaks (see README.md).'
}

function Get-SemgrepPath {
    # Always the version pinned in requirements-tools.txt, never one that happens to be on PATH.
    $exe = if ($IsWindows) { Join-Path $semgrepVenv 'Scripts\semgrep.exe' } else { Join-Path $semgrepVenv 'bin/semgrep' }
    $requirements = Join-Path $repoRoot 'build/requirements-tools.txt'
    $installed = Join-Path $semgrepVenv 'installed-requirements.txt'
    $current = $false
    if ((Test-Path $exe) -and (Test-Path $installed)) {
        $current = (Get-FileHash $installed).Hash -eq (Get-FileHash $requirements).Hash
    }
    if (-not $current) {
        Write-Host "Creating semgrep virtual environment at $semgrepVenv" -ForegroundColor DarkGray
        # With the environment activated, the first Python on PATH is the one being replaced.
        $pythonName = if ($IsWindows) { 'python' } else { 'python3' }
        $python = Get-Command $pythonName -All -ErrorAction SilentlyContinue |
            Where-Object { -not $_.Source.StartsWith($semgrepVenv, [StringComparison]::OrdinalIgnoreCase) } |
            Select-Object -First 1 -ExpandProperty Source
        if (-not $python) { throw 'Python not found (Python 3.9+ required for semgrep).' }
        & $python -m venv --clear $semgrepVenv
        if ($LASTEXITCODE -ne 0) { throw 'python -m venv failed (Python 3.9+ required for semgrep).' }
        $pip = if ($IsWindows) { Join-Path $semgrepVenv 'Scripts\python.exe' } else { Join-Path $semgrepVenv 'bin/python' }
        & $pip -m pip install --quiet --disable-pip-version-check --no-deps --require-hashes -r $requirements
        if ($LASTEXITCODE -ne 0) { throw 'pip install of semgrep failed.' }
        Copy-Item $requirements $installed
    }
    return $exe
}

Invoke-Gate 'restore' {
    if ($ciMode) {
        & $dotnetExe restore $solution --locked-mode
    }
    else {
        & $dotnetExe restore $solution
    }
    if ($LASTEXITCODE -ne 0) { return }
    & $dotnetExe tool restore
    if ($LASTEXITCODE -ne 0) { return }
    if (-not (Test-Path (Join-Path $repoRoot 'node_modules/.bin'))) {
        npm ci --no-fund --no-audit --loglevel=error
    }
}

Invoke-Gate 'format' {
    & $dotnetExe format $solution --verify-no-changes --no-restore
}

Invoke-Gate 'build' {
    # WPF markup compilation spawns a temporary *_wpftmp project for its second
    # pass. A leaked or busy compiler-server node from an earlier build can hold a
    # stale / locked .baml, which makes that pass drop the generated entry point
    # (CS5001) or fail to find a .baml (BG1002 / MC1000): an SDK-level transient,
    # not a code error. Start from a clean compiler server so an accumulated node
    # cannot poison the gate, and retry once on exactly those markers (a genuine
    # compile error persists on the retry and still fails the gate).
    $markupTransient = 'CS5001|BG1002|MC1000|MC3000'
    & $dotnetExe build-server shutdown 2>&1 | Out-Null
    $output = & $dotnetExe build $solution -c Release --no-restore 2>&1
    $output | ForEach-Object { Write-Host $_ }
    if ($LASTEXITCODE -ne 0 -and (($output -join "`n") -match $markupTransient)) {
        Write-Host 'WPF markup transient detected; resetting the compiler server and retrying the build once.' -ForegroundColor Yellow
        & $dotnetExe build-server shutdown 2>&1 | Out-Null
        $output = & $dotnetExe build $solution -c Release --no-restore 2>&1
        $output | ForEach-Object { Write-Host $_ }
    }
}

Invoke-Gate 'test' {
    if (Test-Path $coverageDir) {
        Remove-Item $coverageDir -Recurse -Force
    }
    & $dotnetExe test $solution -c Release --no-build `
        --coverage --coverage-output-format cobertura --results-directory $coverageDir
}

Invoke-Gate 'coverage' {
    # NOTE: the threshold argument is a bare "minimumCoverageThresholds:..." token.
    # "-settings:..." and "settings:..." variants are silently ignored by ReportGenerator
    # (verified 2026-08-16); do not "fix" this line into one of those forms.
    & $dotnetExe reportgenerator `
        "-reports:$coverageDir/**/*.cobertura.xml" `
        "-targetdir:$coverageDir/report" `
        '-reporttypes:TextSummary;Cobertura;MarkdownSummaryGithub;HtmlInline' `
        '-assemblyfilters:-*.Tests;-OpenTheWindows.TestSupport' `
        '-classfilters:-OpenTheWindows.Windows.Writers.*;-OpenTheWindows.Windows.Interop.*;-OpenTheWindows.Windows.WindowsRestorePointService;-OpenTheWindows.Windows.WindowsExplorerRestarter;-OpenTheWindows.Windows.WindowsEventLogInstaller;-OpenTheWindows.Windows.Readers.WindowsMachineHealthProbe;-OpenTheWindows.App.Services.DialogService;-OpenTheWindows.App.Services.WpfDispatcherService;-OpenTheWindows.App.Services.ApplyFlowLauncher;-OpenTheWindows.App.Services.FileDialogService;-OpenTheWindows.App.Services.ThemeService' `
        '-filefilters:-*.g.cs;-*.g.i.cs;-*.xaml.cs' `
        '-verbosity:Warning' `
        "minimumCoverageThresholds:lineCoverage=$minimumLineCoverage" `
        "minimumCoverageThresholds:branchCoverage=$minimumBranchCoverage"
    if (Test-Path "$coverageDir/report/Summary.txt") {
        Get-Content "$coverageDir/report/Summary.txt" | Select-Object -First 16
    }
}

Invoke-Gate 'catalog' {
    # The embedded catalog must validate with the built CLI, and the gate must
    # reject a deliberately broken catalog directory so it cannot be decorative
    # (proven against tests/fixtures/catalog-bad).
    $cli = Join-Path $repoRoot 'artifacts/bin/OpenTheWindows.Cli/release/otw.dll'
    if (-not (Test-Path $cli)) {
        & $dotnetExe build (Join-Path $repoRoot 'src/OpenTheWindows.Cli/OpenTheWindows.Cli.csproj') -c Release
        if ($LASTEXITCODE -ne 0) { throw 'Building the CLI for the catalog gate failed.' }
    }

    # 1) The shipped catalog must be valid. A non-zero exit (or a terminating
    #    error from it) legitimately fails this gate.
    & $dotnetExe $cli catalog validate
    if ($LASTEXITCODE -ne 0) { throw 'The built-in catalog failed validation.' }

    # 2) The gate must reject a broken catalog. Depending on pwsh configuration
    #    a non-zero native exit may surface as a terminating error; either way a
    #    rejection is what we require, so treat a throw as a (non-zero) rejection.
    $bad = Join-Path $repoRoot 'tests/fixtures/catalog-bad'
    $rejection = 0
    try {
        & $dotnetExe $cli catalog validate --catalog-dir $bad *> $null
        $rejection = $LASTEXITCODE
    }
    catch {
        $rejection = if ($LASTEXITCODE -ne 0) { $LASTEXITCODE } else { 1 }
    }
    if ($rejection -eq 0) { throw "The catalog gate did not reject the broken fixture at $bad." }
    Write-Host "Catalog valid; broken fixture rejected (otw catalog validate exit $rejection)."

    # 3) The built-in baselines (M8) must validate against the catalog tweak ids
    #    and the health-check ids, and the gate must reject a baseline that
    #    references an unknown tweak id (proven against tests/fixtures/baselines-bad).
    & $dotnetExe $cli audit validate
    if ($LASTEXITCODE -ne 0) { throw 'The built-in baselines failed validation.' }

    $badBaselines = Join-Path $repoRoot 'tests/fixtures/baselines-bad'
    $baselineRejection = 0
    try {
        & $dotnetExe $cli audit validate --baseline-dir $badBaselines *> $null
        $baselineRejection = $LASTEXITCODE
    }
    catch {
        $baselineRejection = if ($LASTEXITCODE -ne 0) { $LASTEXITCODE } else { 1 }
    }
    if ($baselineRejection -eq 0) { throw "The catalog gate did not reject the broken baseline fixture at $badBaselines." }
    Write-Host "Baselines valid; broken baseline fixture rejected (otw audit validate exit $baselineRejection)."
    $global:LASTEXITCODE = 0
}

Invoke-Gate 'secrets' {
    $gitleaks = Get-GitleaksPath
    if (Test-Path (Join-Path $repoRoot '.git')) {
        & $gitleaks git --redact --config .gitleaks.toml --exit-code 1 .
        if ($LASTEXITCODE -ne 0) { return }
    }
    & $gitleaks dir --redact --config .gitleaks.toml --exit-code 1 .
}

Invoke-Gate 'sast' {
    $semgrep = Get-SemgrepPath

    # The gate must report code that is vulnerable on purpose, so that it cannot pass
    # because semgrep found no rules or no files. The file is named itself: semgrep skips
    # folders called tests.
    $bad = Join-Path $repoRoot 'tests/fixtures/sast-bad/InsecureDeserialization.cs'
    $rejection = 0
    try {
        & $semgrep scan --config p/csharp --error --quiet --metrics=off $bad *> $null
        $rejection = $LASTEXITCODE
    }
    catch {
        $rejection = $LASTEXITCODE
    }
    if ($rejection -ne 1) { throw "semgrep did not report the vulnerable fixture at $bad (exit $rejection)." }

    & $semgrep scan --config p/csharp --config p/secrets --config p/github-actions `
        --error --quiet --metrics=off `
        --exclude 'artifacts' --exclude 'node_modules' --exclude '.venv-tools' --exclude 'temp' --exclude 'sast-bad' .
}

Invoke-Gate 'duplication' {
    npx --no-install jscpd --config .jscpd.json .
}

Invoke-Gate 'markdown' {
    npx --no-install markdownlint-cli2
}

Invoke-Gate 'powershell' {
    if (-not (Get-Module -ListAvailable PSScriptAnalyzer)) {
        Install-Module PSScriptAnalyzer -Scope CurrentUser -Force -AcceptLicense
    }
    Import-Module PSScriptAnalyzer
    # Do NOT rely on -EnableExit here: it sets the host exit code, which this
    # runner would overwrite; a decorative pass is exactly what we must avoid.
    #
    # Invoke-ScriptAnalyzer 1.25 intermittently throws a NullReferenceException
    # from inside a compatibility rule (a tool crash, not a finding). Retry a
    # couple of times on a *thrown* exception; a real finding is a non-empty
    # result set, handled below and never retried.
    $records = $null
    for ($attempt = 1; ; $attempt++) {
        try {
            $records = @(Invoke-ScriptAnalyzer -Path (Join-Path $repoRoot 'build') -Recurse `
                    -Settings (Join-Path $repoRoot 'PSScriptAnalyzerSettings.psd1'))
            break
        }
        catch {
            if ($attempt -ge 3) { throw }
            Write-Host "PSScriptAnalyzer crashed ($($_.Exception.GetType().Name)); retry $attempt/2." -ForegroundColor DarkYellow
        }
    }
    if ($records.Count -gt 0) {
        $records | Format-Table -AutoSize | Out-String | Write-Host
        throw "PSScriptAnalyzer reported $($records.Count) finding(s)."
    }
}

# Mutation testing (Stryker.NET) is opt-in: it is slow and report-only
# (stryker-config.json sets break=0 so a low score never fails the build). It is
# therefore never part of 'all'.
#
# Known upstream block: Stryker.NET does not yet support Microsoft.Testing.Platform
# test projects (stryker-mutator/stryker-net#3094), and this repo mandates MTP
# (no VSTest packages). Until Stryker adds MTP support the step cannot run its
# tests; the gate detects exactly that condition and reports DEFERRED instead of a
# spurious failure, while any OTHER Stryker error still fails the gate. The tool,
# config and gate are wired so this activates unchanged once support lands.
if ($runOnly -eq 'mutation') {
    Invoke-Gate 'mutation' {
        & $dotnetExe tool restore
        if ($LASTEXITCODE -ne 0) { return }

        # Buildalyzer finds Visual Studio's MSBuild, which cannot resolve the .NET 10
        # SDK; point its SDK resolver at the standalone dotnet install.
        $dotnetDir = Split-Path -Parent $dotnetExe
        if ($dotnetDir) {
            $env:DOTNET_MSBUILD_SDK_RESOLVER_CLI_DIR = $dotnetDir
        }

        $strykerLog = Join-Path $coverageDir '..' 'stryker.log'
        $null = New-Item -ItemType Directory -Force -Path (Split-Path -Parent $strykerLog)
        & $dotnetExe dotnet-stryker 2>&1 | Tee-Object -FilePath $strykerLog
        $strykerExit = $LASTEXITCODE
        if ($strykerExit -ne 0 -and (Select-String -Path $strykerLog -SimpleMatch 'Microsoft.Testing.Platform which is not yet supported' -Quiet)) {
            Write-Host 'DEFERRED: Stryker.NET does not yet support Microsoft.Testing.Platform test projects (stryker-net#3094).' -ForegroundColor Yellow
            Write-Host 'Mutation testing is report-only and activates when Stryker adds MTP support.' -ForegroundColor Yellow
            $global:LASTEXITCODE = 0
        }
    }
}

Write-Host ''
Write-Host 'Quality gate summary' -ForegroundColor Cyan
$results | Format-Table -AutoSize | Out-String | Write-Host

$failures = @($results | Where-Object { $_.Status -eq 'FAIL' })
if ($failures.Count -gt 0) {
    Write-Host ("{0} gate(s) failed: {1}" -f $failures.Count, (($failures | ForEach-Object { $_.Gate }) -join ', ')) -ForegroundColor Red
    exit 1
}
Write-Host 'All gates passed.' -ForegroundColor Green
exit 0
