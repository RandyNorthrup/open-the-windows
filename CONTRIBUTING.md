# Contributing

Thanks for helping make Windows 11 quieter and safer. This project holds itself
to a high bar because it runs elevated on other people's machines. `README.md`
is the product/user-facing document; everything a developer needs is here.

## Requirements (to build)

- .NET SDK 10.0.405 (pinned in `global.json`), Node 22 (repo tooling only),
  PowerShell 7.4+, Git.
- Optional for the full gate set: Python 3.9+ (semgrep) and gitleaks
  (`winget install Gitleaks.Gitleaks`).
- Optional for signed builds: the Windows SDK (`signtool.exe`), a .NET 8 or later
  x64 runtime and the Azure CLI (see [Code signing](#code-signing)).
- Visual Studio 2022 cannot load SDK 10.0.405 solutions; use the CLI, VS Code
  or Visual Studio 2026.

## Build and run

```powershell
git clone https://github.com/RandyNorthrup/open-the-windows.git
cd open-the-windows
npm ci                                  # repo tooling (jscpd, markdownlint)
dotnet tool restore                     # reportgenerator, CycloneDX
dotnet restore OpenTheWindows.slnx
dotnet build OpenTheWindows.slnx -c Release
dotnet test OpenTheWindows.slnx -c Release --no-build
```

Run the CLI and the GUI from the build output:

```powershell
artifacts\bin\OpenTheWindows.Cli\release\otw.exe doctor
artifacts\bin\OpenTheWindows.App\release\OpenTheWindows.exe   # elevates (UAC)
```

Publish a single-file trimmed CLI plus the self-contained app, with an SBOM and
hashes:

```powershell
pwsh build/publish.ps1 -Runtime win-x64        # or omit -Runtime for x64 + arm64
```

Build every release artifact (portable ZIPs, the framework-dependent ZIP, MSIs,
SBOM, `SHA256SUMS.txt`) into `artifacts/publish/`:

```powershell
pwsh build/package.ps1 -Runtime win-x64        # unsigned; needs no Azure access
pwsh build/package.ps1 -Runtime win-x64 -Sign  # Authenticode-signed (see below)
```

## Code signing

Releases are Authenticode-signed with
[Azure Artifact Signing](https://learn.microsoft.com/azure/artifact-signing/)
(formerly Trusted Signing): account `scnetsolutions` (West US,
`https://wus.codesigning.azure.net/`, resource group `SAK`), public-trust
certificate profile `SAKUtility`, publisher
`CN=Randy Northrup, O=Randy Northrup, L=Ventura, S=California, C=US`.

`build/sign.ps1` signs with `signtool.exe` from the Windows SDK (never from
`PATH`) and the `Microsoft.ArtifactSigning.Client` dlib, pinned by version and by
the SHA-512 nuget.org records, downloaded once into `artifacts/tools/`. Each file
gets a SHA-256 digest and an RFC 3161 timestamp from
`http://timestamp.acs.microsoft.com`, then must pass `signtool verify /pa`, carry
a timestamp, and name the publisher `Randy Northrup`. The script refuses a file
that is already signed, so a runtime or third-party DLL is never re-signed.
`package.ps1 -Sign` signs `otw.exe`, `OpenTheWindows.exe` and the
`OpenTheWindows` assemblies in each publish folder before it is zipped or packed
into an MSI, then signs the MSIs, before it writes the SBOM and the sums.

To sign locally you need an account with the **Artifact Signing Certificate
Profile Signer** role on the `SAKUtility` profile (or on the account). The Azure
CLI is the only credential the dlib may use:

```powershell
az login
pwsh build/sign.ps1 -CheckAccess                  # prerequisites and sign-in only
pwsh build/package.ps1 -Runtime win-x64 -Sign     # signed release build
./build/sign.ps1 -Path .\file.exe, .\file.msi    # sign and verify given files (in pwsh)
```

The release workflow signs the same way, signed in with GitHub OIDC; no
password, certificate or client secret is stored:

- **Entra app registration** `Open the Windows release signing (GitHub Actions)`,
  client ID `0a8415be-eb5f-4b1a-8370-501b41cf1e4c`, with no secrets or
  certificates.
- **Federated credential** for the subject
  `repo:RandyNorthrup@122551425/open-the-windows@1336415585:environment:release`.
  The repository uses GitHub's immutable OIDC subject (owner and repository IDs),
  so a renamed or re-created repository does not inherit it.
- **Role** `Artifact Signing Certificate Profile Signer`, scoped to the
  `SAKUtility` certificate profile only.
- **GitHub environment** `release`, deployable from `v*` tags only. It holds the
  `AZURE_CLIENT_ID` and `AZURE_TENANT_ID` secrets, which identify the app but do
  not authenticate it.

To retry a release run that failed before publishing, start the Release workflow
from its tag ("Use workflow from") with the matching version.

## Architecture

.NET 10 (LTS) · WPF (Fluent) · System.CommandLine 2.0 · xunit.v3 on
Microsoft.Testing.Platform · Windows 11 21H2+ (x64, ARM64).

Layering: `OpenTheWindows.Core` (pure .NET, all logic) → `OpenTheWindows.Windows`
(the only project that touches the OS) → `OpenTheWindows.Cli` / `OpenTheWindows.App`.

## Ground rules

1. **Gates are the contract.** `pwsh build/quality.ps1` must pass before you
   open a pull request; `pwsh build/quality.ps1 -Ci` runs them in locked-restore mode.
2. **No placeholder code.** No mock data outside tests, no silent fallbacks, no
   "TODO: implement". A function that cannot do its job throws or returns an
   explicit error.
3. **No magic literals.** Named constants, enums or configuration; idiomatic
   `0`, `1`, `-1`, empty collections and booleans in direct conditions are fine.
4. **No dead code.** Unused members, files, exports, packages and stale config
   are build errors; delete rather than comment out.
5. **Never suppress without asking.** Fix the finding. Do not add a
   `[SuppressMessage]`, `#pragma warning`, `NoWarn`, or `.editorconfig` severity
   change without explicit maintainer approval, ever.
6. **Never disable functionality to pass.** Do not remove or weaken an existing
   feature to make a build, test or gate go green; fix the root cause.
7. **Every tweak is data.** New tweaks are catalog entries with sources,
   revert path, risk, level, `appliesTo` and `verifiedOn` — never ad-hoc code.
   New *action kinds* are code and need tests.
8. **Prove gates and tests can fail.** A new test must have a case that would
   fail without the change; a new gate must be shown failing on a broken input.
9. **Docs stay honest.** README commands must have been run; `CHANGELOG.md` gets
   an entry for every meaningful change.

## Proposing a change

1. For anything larger than a fix, open an issue first, so that nobody writes code the
   project cannot take. [ROADMAP.md](ROADMAP.md) lists what is wanted and what is refused.
2. Fork, make one logical change per pull request, and fill in the checklist.
3. Every check must pass, and the maintainer reviews every pull request. The review looks
   at safety first (what can this do to a PC, and how is it undone), then correctness,
   tests, and clarity.

Contributions are accepted under the [MIT license](LICENSE) of the project. Sign off your
commits (`git commit -s`) to certify that you may contribute the code, as described in the
[Developer Certificate of Origin](https://developercertificate.org/). Everyone taking part
follows the [code of conduct](CODE_OF_CONDUCT.md).

New source files start with the two license lines every other file has. For C# files the build
checks this (IDE0073), and `dotnet format` adds them.

## Quality gates

One command runs everything and fails on any blocking issue:

```powershell
pwsh build/quality.ps1            # all gates
pwsh build/quality.ps1 -Ci        # locked restore (what CI runs)
pwsh build/quality.ps1 -Only test # a single gate
```

| Gate | Command | What makes it a gate |
| ------ | --------- | ---------------------- |
| restore | `dotnet restore OpenTheWindows.slnx [--locked-mode]` | `NuGetAudit` (all, low) + `TreatWarningsAsErrors` → vulnerable/deprecated packages fail restore |
| format | `dotnet format OpenTheWindows.slnx --verify-no-changes` | exit 2 on any whitespace/style drift |
| build | `dotnet build OpenTheWindows.slnx -c Release` | `TreatWarningsAsErrors`, `AnalysisLevel latest-all`, `EnforceCodeStyleInBuild`, Roslynator + Sonar + Meziantou + IDisposable + VS-Threading analyzers, banned APIs (`BannedSymbols.txt`), unused references (ReferenceTrimmer), dead code (IDE0051/52/59/60/005) |
| test | `dotnet test OpenTheWindows.slnx -c Release --coverage --coverage-output-format cobertura --results-directory artifacts/coverage` | xunit.v3 on Microsoft.Testing.Platform |
| coverage | `dotnet reportgenerator … minimumCoverageThresholds:lineCoverage=90 minimumCoverageThresholds:branchCoverage=80` | exit 1 below threshold (bare token syntax; `-settings:` forms are silently ignored) |
| catalog | built `otw.exe catalog validate` on the embedded catalog | non-zero fails; proven to reject `tests/fixtures/catalog-bad` (exit 4) so it is not decorative |
| secrets | `gitleaks git … && gitleaks dir …` with `.gitleaks.toml` | `--exit-code 1`; history + working tree; custom rules for VM-inventory passwords and OpenSSH keys |
| sast | `semgrep scan --config p/csharp --config p/secrets --config p/github-actions --error` | exit 1 on findings; first proves that it reports `tests/fixtures/sast-bad` |
| duplication | `npx jscpd --config .jscpd.json .` | `threshold: 0`, `exitCode: 1` |
| markdown | `npx markdownlint-cli2` | default rules, 120-col |
| powershell | `Invoke-ScriptAnalyzer -Path build -Recurse -Settings PSScriptAnalyzerSettings.psd1` | runner fails on **any** record (not `-EnableExit`, which a wrapper can mask) |

Every gate above has been observed to fail on a deliberately broken input before
being trusted.

Mutation testing is separate, because it takes about two minutes and only reports:
`pwsh build/quality.ps1 -Only mutation` writes an HTML report to `artifacts/mutation`. It shows
which deliberate changes to the engine, reports and policy code no test notices.

GitHub runs more checks that need no local setup:

| Workflow | When | What it does |
| --- | --- | --- |
| CI | every push and pull request | the gates above, plus actionlint, a published build and a CLI smoke test; on pull requests also a review of new dependencies |
| CodeQL | every push and pull request, weekly | security and quality queries over the C# code and the workflows |
| OpenSSF Scorecard | every push to `main`, weekly | rates the supply-chain practices of the repository |
| Release | `v*` tags | builds, signs, attests and publishes |

Findings are listed in the repository's Security tab. Fix them like any other finding: a
dismissal needs the maintainer's approval, like a suppression.

## Environment variables

The product reads none. Developer helpers read `OTW_VM_HOST`, `OTW_VM_USER` and
`OTW_VM_KEY` for the lab VM (see [.env.example](.env.example) and `build/vm.ps1`).

## Project structure

```text
OpenTheWindows.slnx          solution (slnx)
Directory.Build.props        compiler + analyzer gates for every project
Directory.Build.targets      exe-only relaxations, BannedSymbols wiring
Directory.Packages.props     ALL package versions (central package management)
global.json                  SDK 10.0.405 + Microsoft.Testing.Platform runner
BannedSymbols.txt            banned APIs for src/ (RS0030)
.editorconfig                style + analyzer severities
src/OpenTheWindows.Core      domain model, engine, catalog, audit, journal
src/OpenTheWindows.Windows   OS adapters (registry, services, elevation)
src/OpenTheWindows.Cli       otw.exe (System.CommandLine)
src/OpenTheWindows.App       WPF GUI (DesktopApp, MainWindow, pages, controls, view models)
tests/OpenTheWindows.TestSupport   shared fakes
tests/*.Tests                one test project per shipping project
catalog/                     tweak catalog (JSON) + schema + profiles + baselines
admx/                        Group Policy ADMX/ADML templates
build/                       quality.ps1, publish.ps1, package.ps1, sign.ps1, vm.ps1, wiki-settings.ps1, smoke harnesses
installer/                   WiX MSI project
```

Build output goes to `artifacts/` (gitignored) via `UseArtifactsOutput`.

## Where things live

- Package versions: `Directory.Packages.props` only.
- Analyzer severities: `.editorconfig`; analyzer packages:
  `Directory.Packages.props` (`GlobalPackageReference`).
- Banned APIs: `BannedSymbols.txt`.
- Tool versions: `.config/dotnet-tools.json`, `package.json`,
  `build/requirements-tools.txt`.

## The wiki

The user guide is the [GitHub wiki](https://github.com/RandyNorthrup/open-the-windows/wiki), a
repository of its own. Its six settings pages list every catalog entry; that part is generated, so
regenerate it after a catalog change instead of editing it:

```powershell
git clone https://github.com/RandyNorthrup/open-the-windows.wiki.git ../open-the-windows.wiki
pwsh build/wiki-settings.ps1 -WikiPath ../open-the-windows.wiki
```

The script fills the text between `<!-- settings:start -->` and `<!-- settings:end -->`. The
introduction above it is written by hand. When a page, button or label of the app changes, update
the wiki page that describes it and the screenshot in `assets/screenshots/`.

## Commit style

Conventional Commits (`feat`, `fix`, `docs`, `test`, `build`, `ci`,
`refactor`, `chore`) with a scope (`core`, `windows`, `cli`, `app`, `catalog`,
`build`).

## Troubleshooting

- **`dotnet --list-sdks` shows nothing / SDK not found**: on some machines the
  x86 host `C:\Program Files (x86)\dotnet` precedes the x64 host on `PATH`.
  Put `C:\Program Files\dotnet\` first (machine PATH) and open a new shell.
  `build/*.ps1` call the x64 host explicitly.
- **`dotnet test` says "Testing with VSTest target is no longer supported"**:
  `global.json` must contain `"test": { "runner": "Microsoft.Testing.Platform" }`
  (it does); do not add `Microsoft.NET.Test.Sdk`.
- **`Invoke-ScriptAnalyzer` throws NullReferenceException**: a non-existent
  compatibility profile name in `PSScriptAnalyzerSettings.psd1`; PSSA 1.25 ships
  `core-6.1.0-windows` as the newest core profile.
- **The GUI does not appear in front**: it runs elevated; unelevated tools
  cannot bring it to the foreground (UIPI). `build/smoke-gui.ps1` self-elevates.
- **SSH key "bad permissions" (Windows OpenSSH)**:
  `icacls <key> /inheritance:r /grant:r "$env:USERNAME:F"`.

## Reporting security issues

See [SECURITY.md](SECURITY.md). Please do not open public issues for
vulnerabilities.
