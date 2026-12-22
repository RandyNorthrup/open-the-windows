// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

namespace OpenTheWindows.Windows;

/// <summary>
/// Reads Session Manager's <c>PendingFileRenameOperations</c> (pairs of source and
/// destination left by <c>MoveFileEx(MOVEFILE_DELAY_UNTIL_REBOOT)</c>) for whether a
/// Windows itself is waiting for a restart. App installers and updaters (browsers,
/// Office, OneDrive) queue their own files there all the time; that changes nothing
/// about Windows, so it does not count. A file to be replaced, moved or deleted inside
/// the Windows folder does, unless it is in a temporary folder there. A path that
/// cannot be understood counts too, because it could be a file of Windows.
/// </summary>
internal static class PendingFileRenames
{
    // "\??\C:\..." is the NT path form MoveFileEx records; some writers put a marker (e.g. "*1") before it.
    private const string NtPathPrefix = @"\??\";

    private const string TempFolderName = "Temp";

    private const string SystemTempFolderName = "SystemTemp";

    private static readonly string WindowsFolder = Environment.GetFolderPath(Environment.SpecialFolder.Windows);

    // The machine's temporary folders, each ending in a separator so "...\TempX" is not taken for "...\Temp".
    private static readonly string[] MachineTemporaryFolders =
    [
        Path.Join(WindowsFolder, TempFolderName) + Path.DirectorySeparatorChar,
        Path.Join(WindowsFolder, SystemTempFolderName) + Path.DirectorySeparatorChar,
    ];

    // A profile's temporary folder, "\AppData\Local\Temp\": the profile of SYSTEM is in the Windows folder.
    private static readonly string UserTemporaryFolder =
        Path.DirectorySeparatorChar
        + Path.Join(
            Path.GetRelativePath(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)),
            TempFolderName)
        + Path.DirectorySeparatorChar;

    /// <summary>Whether the queued operations include one that changes Windows at the next restart.</summary>
    public static bool RequireReboot(IReadOnlyList<string> operations)
    {
        ArgumentNullException.ThrowIfNull(operations);
        for (int i = 0; i < operations.Count; i += 2)
        {
            string source = operations[i];
            string destination = i + 1 < operations.Count ? operations[i + 1] : string.Empty;
            if (source.Length == 0)
            {
                continue;
            }

            if (IsPartOfWindows(source) || (destination.Length > 0 && IsPartOfWindows(destination)))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsPartOfWindows(string operand)
    {
        int start = operand.IndexOf(NtPathPrefix, StringComparison.Ordinal);
        string path = start >= 0 ? operand[(start + NtPathPrefix.Length)..] : operand;
        if (!Path.IsPathFullyQualified(path))
        {
            return true;
        }

        // Resolve "..\" so a path that only passes through a folder is not taken for one inside it.
        string full = Path.GetFullPath(path);
        bool inWindows = string.Equals(full, WindowsFolder, StringComparison.OrdinalIgnoreCase)
            || full.StartsWith(WindowsFolder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        return inWindows && !IsTemporary(full);
    }

    private static bool IsTemporary(string full)
        => full.Contains(UserTemporaryFolder, StringComparison.OrdinalIgnoreCase)
            || MachineTemporaryFolders.Any(folder => full.StartsWith(folder, StringComparison.OrdinalIgnoreCase));
}
