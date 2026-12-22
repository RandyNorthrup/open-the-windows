# Governance

Open the Windows is run by a single maintainer, listed in [MAINTAINERS.md](MAINTAINERS.md).
This page says who decides what, and what protects users from one person's mistakes.

## Roles

| Role | Who | What they do |
| --- | --- | --- |
| **Maintainer** | Randy Northrup ([@RandyNorthrup](https://github.com/RandyNorthrup)) | Decides on scope and design, reviews and merges pull requests, answers security reports, publishes releases, enforces the [code of conduct](CODE_OF_CONDUCT.md) |
| **Contributors** | Anyone who opens an issue or a pull request | Follow [CONTRIBUTING.md](CONTRIBUTING.md) and the code of conduct |
| **Security reporters** | Anyone who finds a vulnerability | Report it privately, as described in [SECURITY.md](SECURITY.md) |

## How decisions are made

- Changes are proposed in public, in issues and pull requests. The maintainer decides, and
  writes down the reason when a proposal is turned down.
- What the project will never do is fixed in [ROADMAP.md](ROADMAP.md#what-it-will-not-do) and
  [AGENTS.md](AGENTS.md). Changing one of those rules needs an issue first.
- A change to what the app may do to a PC (a new kind of action, a new network request, a
  looser safety check) needs an issue that covers the risk and the way back.
- Security fixes are prepared in a private advisory and published with the fixed release.

## What protects the project

- `main` cannot be deleted or force-pushed. A pull request needs every check to pass (build,
  tests, coverage, secret scan, static analysis, CodeQL) and the maintainer's approval.
- The maintainer can push to `main` directly. The same checks then run on the pushed commit,
  and a red check is fixed before anything else. With one maintainer nobody else can approve
  their changes; once there are two, each change needs the other's approval.
- Release tags (`v*`) cannot be moved or deleted, and a published release cannot be changed.
- A release is built, signed and attested by GitHub Actions from its tag, not on a
  personal computer.

## Becoming a co-maintainer

Someone with several merged pull requests and helpful reviews, who follows the code of
conduct, can be invited by the maintainer or ask in an issue. A co-maintainer gets write
access and access to security reports. After 12 months without activity the access is
removed; the credit stays.

## If the maintainer is not available

The project is MIT-licensed and builds from public source with the steps in
[CONTRIBUTING.md](CONTRIBUTING.md), so anyone can fork it and carry on. The app does not
depend on a server of the project: an installed version keeps working, and can undo its
changes, without any of this.

## Versions

Releases follow [Semantic Versioning](https://semver.org/) and are described in
[CHANGELOG.md](CHANGELOG.md). Only the latest release gets fixes.
