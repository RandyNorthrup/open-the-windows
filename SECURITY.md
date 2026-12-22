# Security Policy

Open the Windows runs elevated and changes operating-system state. We treat
every defect that can leave a machine less secure, less recoverable, or in a
state the user did not ask for as a security issue.

## Supported versions

Only the latest release on the `main` branch receives fixes. There are no
long-term-support branches at this stage of the project.

## Reporting a vulnerability

Please **do not** open a public issue for security reports.

- Use GitHub's private vulnerability reporting on this repository
  ("Security" tab → "Report a vulnerability"), or
- e-mail the maintainer at the address on the GitHub profile with the
  subject line `[open-the-windows] security report`.

The private report is the better choice: it is encrypted in transit, and only the
maintainer can read it.

Include: affected version or commit, Windows edition/build, exact steps or a
profile/CLI invocation that reproduces the problem, and the observed vs.
expected system state. Journals from `%ProgramData%\OpenTheWindows\journal`
are useful; redact anything you consider sensitive.

You will get an acknowledgment within 72 hours and a status update at least
every 7 days until the report is resolved. We follow coordinated disclosure:
we ask for up to 90 days to ship a fix before public disclosure, and we credit
reporters in the release notes unless they prefer otherwise.

## What counts as a security issue here

- Any tweak that weakens a security control beyond what its documented risk
  tier says (for example a "Balanced" tweak that disables a Defender feature).
- Any apply path that fails without rolling back, or a revert that does not
  restore the recorded prior state.
- Writing per-user settings into the wrong user's hive (elevation context
  confusion).
- Overriding MDM/Group Policy managed settings without the documented
  break-glass flag.
- Anything that lets a profile or catalog file (which may come from a
  network share) execute arbitrary code, escape the declared action set, or
  bypass profile signature verification.
- Supply-chain issues: dependency vulnerabilities flagged by `NuGetAudit`,
  build non-reproducibility, tampered release assets.

## Threat model

The app holds administrator rights, so the question is who could misuse them.

| Threat | What stops it |
| --- | --- |
| A profile, baseline or catalog file from someone else asks for something harmful | Files are data. They are checked against a strict schema (unknown fields are errors) and can only name a closed set of typed actions. Rules in code, not in the file, refuse protected services, tasks and registry locations. A policy can require profiles to be signed by a trusted key. Damaged files are fuzz-tested on every build. |
| A standard user plants or edits a journal, so that an undo writes values of their choice as administrator | Journals are sealed with an HMAC under a key only administrators and SYSTEM can read. The seal and the file's owner are checked before an undo, and the values must pass the same code rules. |
| A standard user replaces a file or folder the elevated app uses | `%ProgramData%\OpenTheWindows` is owned and writable by administrators only, and links planted there are removed. A scheduled task is refused if `otw.exe` sits where a standard user can change it. |
| A command is injected through a setting | One component starts processes. It takes a fixed list of Windows tools from `System32`, passes arguments as a list, and never uses a shell. |
| Per-user settings land in the wrong account | The signed-in user's registry hive is addressed by SID; the API for "current user" is banned in the build. |
| A crash or power cut leaves the PC half-changed | The state from before is written to disk before the first change; the next run settles an interrupted one. |
| A tampered download or build | Signed programs and installers, SHA-256 sums, an SBOM and build provenance; actions, packages and tools pinned by hash; releases and their tags cannot be changed. |
| A malicious or vulnerable dependency | Lock files, `NuGetAudit`, Dependabot alerts, and a seven-day wait before routine updates. |

**Not covered:** someone who already is an administrator on the PC, malware that runs as SYSTEM,
and flaws in Windows itself. An administrator can do everything this app does without it.

## What the project does to stay safe

- The catalog is data validated by schema and tests; only a closed set of
  typed actions can execute.
- Every apply is journaled first and verified after; failures roll back.
- No telemetry, no network access unless the user explicitly enables the
  update check.
- Releases after v0.2.0 are Authenticode-signed with Azure Artifact Signing
  (formerly Trusted Signing): `otw.exe`, `OpenTheWindows.exe`, the
  `OpenTheWindows` assemblies and the MSIs, each with an RFC 3161 timestamp.
  The publisher is **Randy Northrup**
  (`CN=Randy Northrup, O=Randy Northrup, L=Ventura, S=California, C=US`). The
  .NET runtime and third-party libraries in the bundles keep their own
  publishers' signatures. v0.2.0 and earlier are not signed. Every release also
  carries SHA-256 sums, a CycloneDX SBOM, and GitHub build-provenance
  attestations. Verify before running:

  ```powershell
  (Get-AuthenticodeSignature .\OpenTheWindows-<version>-win-x64.msi).Status                    # Valid
  (Get-AuthenticodeSignature .\OpenTheWindows-<version>-win-x64.msi).SignerCertificate.Subject # CN=Randy Northrup, ...
  Get-FileHash .\OpenTheWindows-<version>-win-x64.zip -Algorithm SHA256
  gh attestation verify .\OpenTheWindows-<version>-win-x64.zip --repo randynorthrup/open-the-windows
  ```

  Windows SmartScreen can still warn about a newly signed release until the
  publisher builds up a reputation.
- The release workflow stores no signing password, certificate or client
  secret. Azure accepts its GitHub OIDC token only from the repository's
  `release` environment, which only `v*` tags can use, and that identity may
  only sign with the one certificate profile.

- Continuous checks: analyzers at maximum severity, `NuGetAudit` (all,
  low), `gitleaks` on history and working tree, `semgrep`, `jscpd`, CodeQL
  (security and quality queries) and the full test suite on every push, plus a
  weekly CodeQL and [OpenSSF Scorecard](https://scorecard.dev/viewer/?uri=github.com/RandyNorthrup/open-the-windows)
  run. GitHub secret scanning blocks a push that contains a credential.
