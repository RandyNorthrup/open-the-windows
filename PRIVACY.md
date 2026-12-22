# Privacy

Open the Windows collects nothing about you. It has no telemetry, no account, no ads, and no
server of its own.

## Network use

The app and `otw` make a network request in two cases, both only when you ask for it:

| When | Who is contacted | What is sent |
| --- | --- | --- |
| You check for a new version (**About**, or `otw check-update`) | GitHub (`api.github.com`) | One HTTPS request with the app's name and version. GitHub sees your IP address, as with any web request. |
| You list, hide or show an update, or resume updates | Windows Update, through Windows' own update agent | What Windows itself sends when it looks for updates |

Links in the app open in your browser. Nothing is checked or sent in the background, and the
scheduled task you can set up to keep a PC on its profile makes no request to this project.

## What is stored on your PC

| What | Where |
| --- | --- |
| Journals: what each run changed, and the values from before, so it can be undone | `%ProgramData%\OpenTheWindows\journal` |
| Audit trail | `%ProgramData%\OpenTheWindows\audit` and the Windows Event Log `OpenTheWindows` |
| Reports of scheduled runs, copied profiles, trusted signing keys, the journal key and saved state | Other folders in `%ProgramData%\OpenTheWindows` |
| App preferences, and a log of unexpected app errors | `%LocalAppData%\OpenTheWindows` |

Journals and audit lines include the name of the account that ran the change. Standard users of
the PC can read journals, but not change them. Nothing leaves the PC unless you copy it.

**App access** and the startup pages show records that Windows already keeps. The app reads them
when you open the page and does not send them anywhere.

## Reports you share

Reports you export, and journals you attach to an issue, can hold your user name, PC name and
installed apps. Read them before you publish them.

## Deleting it

Uninstalling the app leaves the journals in place, because they are what makes a change
undoable. Undo what you want undone first. Then you can delete both `OpenTheWindows` folders.
