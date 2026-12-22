# Roadmap

What the project works on next, what it keeps up to date, and what it will not do. There are no
dates: this is a free project with one maintainer. Ideas are welcome as
[issues](https://github.com/RandyNorthrup/open-the-windows/issues/new/choose).

## Next

- **The 26 Draft settings.** 429 of the 455 catalog entries are confirmed on real hardware. The
  rest wait for something the test PC does not have, such as Windows Enterprise or Education, an
  app that has left the Store, or a component missing from Windows 11 25H2. An entry becomes
  Verified after an apply, a check, an undo and a second check on a real PC, or it is removed.
- **Windows 11 26H2.** Entries were confirmed on 25H2. They need to be confirmed again on 26H2.
- **Stronger engine tests.** Mutation testing changes the code on purpose and checks that a test
  notices. For the engine, reports and policy code, tests notice about 63% of the changes. The goal
  is 80%.

## Always

- End-of-servicing dates, security baselines (Microsoft, DISA STIG, CIS) and removable apps
  change with Windows. The catalog follows them.
- Dependencies are updated every week, after a waiting period of seven days.

## What it will not do

These are safety decisions, not gaps:

- Break Windows Update for good. Pausing, deferring and holding a release are features;
  disabling the update services is not.
- Turn off Microsoft Defender, UAC, the firewall or protected services.
- Block Microsoft's servers in the hosts file.
- Remove Edge or WebView2, which other apps depend on.
- Override settings managed by an organization without an explicit, recorded command.
- Ship settings that have no documented effect, or no way back that the app can explain.
- Collect telemetry, or charge money.
