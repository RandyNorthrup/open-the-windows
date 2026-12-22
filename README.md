# Open the Windows

![Open the Windows](assets/open-the-windows-logo.png#gh-light-mode-only)
![Open the Windows](assets/open-the-windows-logo-dark.png#gh-dark-mode-only)

**Take back control of Windows 11.** Every change is journaled, verified and reversible.

[![Latest release](https://img.shields.io/github/v/release/RandyNorthrup/open-the-windows?style=flat-square&color=1E88E5)](https://github.com/RandyNorthrup/open-the-windows/releases)
[![Downloads](https://img.shields.io/github/downloads/RandyNorthrup/open-the-windows/total?style=flat-square&label=downloads&color=2EA043)](https://github.com/RandyNorthrup/open-the-windows/releases)
[![GitHub stars](https://img.shields.io/github/stars/RandyNorthrup/open-the-windows?style=flat-square&label=stars&color=E3B341)](https://github.com/RandyNorthrup/open-the-windows/stargazers)
[![CI](https://img.shields.io/github/actions/workflow/status/RandyNorthrup/open-the-windows/ci.yml?branch=main&style=flat-square&label=CI)](https://github.com/RandyNorthrup/open-the-windows/actions/workflows/ci.yml)
[![CodeQL](https://img.shields.io/github/actions/workflow/status/RandyNorthrup/open-the-windows/codeql.yml?branch=main&style=flat-square&label=CodeQL)](https://github.com/RandyNorthrup/open-the-windows/actions/workflows/codeql.yml)
[![OpenSSF Scorecard](https://img.shields.io/ossf-scorecard/github.com/RandyNorthrup/open-the-windows?style=flat-square&label=openssf%20scorecard)](https://scorecard.dev/viewer/?uri=github.com/RandyNorthrup/open-the-windows)
[![License: MIT](https://img.shields.io/badge/license-MIT-0C3A78?style=flat-square)](LICENSE)
[![Windows 11](https://img.shields.io/badge/Windows-11-1E88E5?style=flat-square)](#requirements)
[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?style=flat-square)](https://dotnet.microsoft.com/)
[![Documentation](https://img.shields.io/badge/docs-wiki-4FC3F7?style=flat-square)](https://github.com/RandyNorthrup/open-the-windows/wiki)
[![Sponsor on GitHub](https://img.shields.io/badge/sponsor-GitHub-DB61A2?style=flat-square&logo=githubsponsors&logoColor=white)](https://github.com/sponsors/RandyNorthrup)

![The Privacy page: a scan shows which settings this PC already has, with the selected setting explained on the right](assets/screenshots/privacy.png)

Free, open-source (MIT), enterprise-grade Windows 11 control panel for
**privacy**, **Windows Update**, **security hardening**, **performance** and
**debloat** — with levels per category, per-tweak risk badges, full
reversibility, drift detection and remediation, and an audit trail. GUI
(WPF) and CLI (`otw.exe`) over one shared engine.

> The catalog ships **455 entries** across privacy, Windows Update, security,
> performance, debloat and the taskbar and File Explorer; the app and the CLI scan,
> apply, undo and show history, audit against security baselines (STIG/CIS/Microsoft), and pause/resume
> Windows Update. The **429** entries confirmed on Windows 11 25H2 are marked
> `Verified`; the other **26** ship as `Draft` and are not applied unless you ask for
> them.

## What it does (and what it never does)

- Turn off telemetry/diagnostic data, ads, activity history, Recall/Copilot
  features, and similar tracking — selectively, by level.
- Pause / hold / defer / target Windows Update with guardrails: 35-day pause
  by default, an extended pause (Advanced tier, with warnings and a
  configurable ceiling), end-of-servicing warnings, per-update hide, and a
  one-click "resume now".
- Apply security hardening mapped to the Microsoft Security Baseline, DISA STIG
  and CIS section IDs; read-only compliance scoring.
- Apply measurable performance tweaks and remove inbox bloat safely
  (with the exact "how it comes back" knowledge for each package).
- Journal every change first, verify after, roll back on failure, revert on
  demand; detect drift and remediate on a schedule; write to the Windows Event
  Log.
- **Never** permanently break Windows Update (no `WaaSMedicSvc`/`wuauserv`
  ACL hacks or Disabled start types — Windows reverts them and they break the
  Store and Defender), never disable Defender, UAC or protected services;
  never hosts-block Microsoft endpoints; never fight MDM/GPO managed settings
  without an explicit break-glass flag; never ship placebo tweaks.

## Requirements

Windows 11 (build 22000+), client editions (Home, Pro, Enterprise, Education).
Windows Server is refused. x64 and ARM64.

## Install

Current release: **v0.4.0**, on the GitHub **Releases** page. Download the
per-machine **MSI** or a self-contained **portable ZIP** (x64 or ARM64); a
smaller framework-dependent `-fdd` ZIP is also published for machines that
already have the .NET 10 Desktop Runtime.

```powershell
msiexec /i OpenTheWindows-0.4.0-win-x64.msi /qn   # silent, per-machine
```

From v0.3.0 on, the programs, their own DLLs and the MSIs are
Authenticode-signed with Azure Artifact Signing; the publisher shown by Windows
is **Randy Northrup**. v0.2.0 and earlier are not signed, so their first run shows
a SmartScreen prompt (**More info → Run anyway**), and SmartScreen can still warn
about a newly signed release until the publisher builds up a reputation. Every
release carries SHA-256 sums, a CycloneDX SBOM and GitHub build-provenance
attestations you can verify with `gh attestation verify` (see
[SECURITY.md](SECURITY.md)). To build from source, see
[CONTRIBUTING.md](CONTRIBUTING.md).

## The app

`OpenTheWindows.exe` is the desktop app. It works in four steps: **look** (check this
PC, which only reads), **choose** (a ready-made profile, or settings one by one),
**review and apply** (see exactly what will change, then confirm), and **undo** any
time from History. Windows cannot put a removed app back by itself; each app says how
to get it back.

| Page | What it is for |
| --- | --- |
| **Dashboard** | A health check in plain words, how many settings are in place, and scores against security baselines |
| **Profiles** | Set up a whole PC in one go, or capture, import and export profiles |
| **Privacy**, **Security**, **Performance**, **Debloat**, **Taskbar & Explorer** | Pick settings by level or one by one. Each says what it does, why you might want it, what to watch out for and how to undo it. |
| **All settings** | Search every setting at once |
| **Windows Update** | Pause updates, stay on a Windows release, hide one update, or repair stuck updates |
| **Update settings** | Lasting rules for updates, such as deferrals and restarts |
| **Startup apps** | Turn apps that start at sign-in on or off, and find out what adds itself |
| **App access** | See which apps used the camera, microphone or location |
| **History** | Every change, with undo for one setting, one run, or everything |
| **Settings**, **How it works**, **About** | Restore points and theme; what every badge and level means; the version and an update check you start yourself |

Coming from v0.3.0? Some pages and buttons have new names; the wiki
[lists them](https://github.com/RandyNorthrup/open-the-windows/wiki/Desktop-App#if-you-use-v030).

### Screenshots

| | |
| --- | --- |
| ![Dashboard after a check: what is worth a look, and how many settings are in place](assets/screenshots/dashboard.png) | ![Profiles: how far the selected profile goes in each category](assets/screenshots/profiles.png) |
| **Dashboard**: what is worth a look, and how many settings are in place. | **Profiles**: ready-made sets, with how far each one goes. |
| ![Security: settings filtered to one published baseline](assets/screenshots/security.png) | ![Review and apply: every setting that will change, before anything happens](assets/screenshots/apply-review.png) |
| **Security**: filter by level, risk or published baseline. | **Review & apply**: see every change before it happens. |
| ![Windows Update: pause, stay on a release, repair and hide updates](assets/screenshots/updates.png) | ![Startup apps: apps that start at sign-in, and what was added since a baseline](assets/screenshots/startup.png) |
| **Windows Update**: pause, stay on a release, repair, or hide one update. | **Startup apps**: turn apps off at sign-in and spot new ones. |
| ![App access: which apps used the camera, microphone or location](assets/screenshots/app-access.png) | ![History: every run with its settings and undo buttons](assets/screenshots/history.png) |
| **App access**: who used the camera, microphone or location, and when. | **History**: undo one setting, one run, or everything. |

The [wiki](https://github.com/RandyNorthrup/open-the-windows/wiki)
explains every page, every setting and every command.

## Using the CLI (`otw`)

After install, `otw` is the command-line tool; the GUI drives the same engine.
Every command takes `--help` for its full options and exit codes, and most take
`--json` for scripting.

- **`otw doctor`** — report the OS, edition and build, and whether the machine is
  supported and the session elevated.
- **`otw catalog`** — browse the built-in tweak catalog: `list` (filter by
  `--category` / `--level`), `show <id>`, and `validate`.
- **`otw health`** — run the read-only machine health checks (Secure Boot, TPM,
  Defender, BitLocker, firewall and more). Nothing is changed.
- **`otw scan --profile <level|profile|file>`** — read-only drift scan showing how
  far the machine is from a level (`basic` … `paranoid`), a built-in profile
  (`home`, `enterprise-workstation`, …), or a profile file. Export the result
  with `--json`, `--csv`, `--html` or `--sarif`.
- **`otw apply --profile <…>`** — apply a profile, transactionally and elevated.
  Every prior value is journaled first and each change re-read to verify it, so a
  failed step rolls the whole run back. `--what-if` previews; a System Restore
  point is taken unless `--no-restore-point`; higher-risk entries need
  `--allow-advanced` / `--allow-breaking`. An all-users profile also reaches
  users who are logged off or added later.
- **`otw revert <runId|last>`** — restore the exact state captured before a prior
  run. It refuses a run that was already reverted, or whose settings a later run
  changed again, unless you pass `--force`; a change that cannot be undone
  automatically (a removed app) is reported as not reversible. `--entry <id>`
  reverts just one entry of a run; `otw revert --all` undoes every change the
  tool has made, newest first. `otw history` lists past apply and revert runs and
  whether each journal verifies.
- **`otw remediate --profile <…>`** — the unattended form of apply, for
  automation: it re-applies only the drifted entries, never prompting and never
  overriding a managed (MDM/GPO) setting.
- **`otw task install --profile <…>`** — register a scheduled task that runs
  `remediate` on a schedule (daily, weekly, at logon, or after a feature update)
  to keep the machine on-profile. `otw task remove` deletes it. The task runs as
  SYSTEM, so it is refused unless `otw.exe` sits in a folder only administrators
  can change (the MSI's Program Files install qualifies; a portable copy in
  Downloads does not), and a profile file is copied to a protected folder first.
  `--what-if` shows the task it would register without changing anything.
- **`otw audit run --baseline <stig|cis|microsoft|file>`** — score the machine
  against a security baseline (DISA STIG, CIS, or Microsoft), read-only, with a
  0–100 result and a Pass / Fail / Manual verdict per control. Export with
  `--json`, `--csv`, `--html` or `--sarif`.
- **`otw profile`** — inspect, validate and sign profiles: `list`, `show`,
  `validate`, `capture --out <file>` (write a profile of the settings this PC
  already has, to apply them to others), and `sign` / `verify` (detached ES256
  signatures). A machine can be
  set by policy to require signed profiles; the policy then also covers the GUI
  and any extra catalog loaded with `--catalog-dir`.
- **`otw updates`** — control Windows Update safely and reversibly: `pause --days
  <1-35>` (with an opt-in extended pause; re-pausing counts from the first day of
  the pause in force, so the limit cannot be stepped around; administrators can
  lower the extended limit by policy), `resume`, `status` (running version,
  days to end-of-servicing, and pause state; `--json` for scripts), `hidden`,
  `hide --kb <id>` and `unhide --kb <id>` (per-update hide through the Windows
  Update Agent, verified after the change), `target --version <25H2|26H2|…>` /
  `target --clear` (hold feature updates at a version while security updates keep
  installing; Pro, Enterprise and Education), and `repair` (reset a stuck update
  client: its services are stopped only for the repair and its caches set aside,
  never deleted).
- **`otw startup`** — `list` the apps Windows starts at sign-in, and `enable` /
  `disable <name>` one with the same switch Task Manager uses. The app stays
  installed; the change is journaled, revertable with `otw revert`, and takes
  effect at the next sign-in.
- **`otw access`** — read-only: which apps recently used the camera, microphone or
  location (`--all` for every capability Windows records), and which are using
  one right now.
- **`otw watch snapshot`** / **`otw watch diff`** — record every autostart
  (services and drivers, scheduled tasks, Run/RunOnce values, Startup-folder
  files) as a baseline, then list what was added, removed or changed since; `diff`
  exits with 1 when something changed. Read-only apart from the baseline file.
- **`otw check-update`** — opt-in query of GitHub Releases for a newer version
  (one HTTPS request; nothing runs on a schedule).

Exit codes are part of the contract and listed by `otw --help`: 0 success
(compliant), 1 drift, 2 error, 3 unsupported OS, 4 invalid input (including a
mistyped command line), 5 elevation required, 6 managed by policy (nothing
changed), 3010 reboot required.

## Documentation

The [wiki](https://github.com/RandyNorthrup/open-the-windows/wiki) explains what everything does and how
to use it: [getting started](https://github.com/RandyNorthrup/open-the-windows/wiki/Getting-Started),
[what should I use?](https://github.com/RandyNorthrup/open-the-windows/wiki/What-Should-I-Use),
[the desktop app](https://github.com/RandyNorthrup/open-the-windows/wiki/Desktop-App),
[every CLI command](https://github.com/RandyNorthrup/open-the-windows/wiki/Command-Line-Reference),
[levels, risk and verification](https://github.com/RandyNorthrup/open-the-windows/wiki/Levels-Risk-and-Verification),
[safety and reversibility](https://github.com/RandyNorthrup/open-the-windows/wiki/Safety-and-Reversibility)
and [enterprise deployment](https://github.com/RandyNorthrup/open-the-windows/wiki/Enterprise-Deployment).

## Contributing

Build from source, the quality gates, project layout and coding standards are in
[CONTRIBUTING.md](CONTRIBUTING.md). Also useful: [getting help](SUPPORT.md), the
[roadmap](ROADMAP.md), [how decisions are made](GOVERNANCE.md) and the
[code of conduct](CODE_OF_CONDUCT.md).

## Security

See [SECURITY.md](SECURITY.md) for reporting and the security model (closed
action set, journal-first apply, threat model), and [PRIVACY.md](PRIVACY.md) for what
the app stores and the few network requests it makes, all at your request.

## License

MIT — see [LICENSE](LICENSE). Free for everyone; no paid tier.

## Support this project

If this project saves you time, you can
[sponsor it on GitHub](https://github.com/sponsors/RandyNorthrup) or
[buy me a coffee](https://www.paypal.com/donate/?hosted_button_id=Q9VC7B42R7K82)
via PayPal. Thank you!
