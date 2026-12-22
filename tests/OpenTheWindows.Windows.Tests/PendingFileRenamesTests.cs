// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

namespace OpenTheWindows.Windows.Tests;

/// <summary>
/// Files that apps queue for the next restart do not block an apply; a file waiting to be
/// replaced, moved or deleted in the Windows folder does.
/// </summary>
public sealed class PendingFileRenamesTests
{
    [Fact]
    public void An_empty_queue_needs_no_restart()
        => Assert.False(PendingFileRenames.RequireReboot([]));

    [Fact]
    public void Temporary_files_queued_for_deletion_need_no_restart()
    {
        string[] queue =
        [
            @"*1\??\C:\Users\technician\AppData\Local\Temp\~nsu1.tmp", string.Empty,
            @"\??\C:\Users\technician\AppData\Local\Temp\~nsu1.tmp\Un.exe", string.Empty,
            @"\??\C:\WINDOWS\TEMP\setup.log", string.Empty,
            @"\??\C:\Windows\SystemTemp\x.dat", string.Empty,
            @"\??\C:\Windows\System32\config\systemprofile\AppData\Local\Temp\y.tmp", string.Empty,
            string.Empty, string.Empty,
        ];

        Assert.False(PendingFileRenames.RequireReboot(queue));
    }

    [Fact]
    public void Files_of_apps_need_no_restart()
    {
        string[] queue =
        [
            @"\??\C:\Program Files\Browser\Application\old_browser.exe", string.Empty,
            @"\??\C:\Users\technician\AppData\Local\Temp\new.dll", @"!\??\C:\Program Files\App\in-use.dll",
            @"\??\C:\Users\technician\AppData\Local\Sync\25.1\Sync.dll", string.Empty,
            @"\??\C:\WindowsApps\old.exe", string.Empty,
        ];

        Assert.False(PendingFileRenames.RequireReboot(queue));
    }

    [Theory]
    [InlineData(@"\??\C:\Windows\System32\drivers\old.sys", "")]
    [InlineData(@"\??\c:\WINDOWS\explorer.exe", "")]
    [InlineData(@"\??\C:\Users\technician\AppData\Local\Temp\new.dll", @"!\??\C:\Windows\System32\in-use.dll")]
    [InlineData(@"\??\C:\Windows\System32\moved.dll", @"\??\C:\Backup\moved.dll")]
    [InlineData(@"\??\C:\Windows\Temp\..\System32\hidden.dll", "")]
    [InlineData(@"\??\C:\Program Files\App\..\..\Windows\System32\hidden.dll", "")]
    [InlineData(@"\??\Volume{00000000-0000-0000-0000-000000000000}\Windows\System32\a.dll", "")]
    [InlineData(@"\SystemRoot\System32\a.dll", "")]
    public void A_change_in_the_Windows_folder_or_an_unknown_path_needs_a_restart(string source, string destination)
        => Assert.True(PendingFileRenames.RequireReboot([@"\??\C:\Windows\Temp\a.tmp", string.Empty, source, destination]));

    [Fact]
    public void A_trailing_source_without_its_destination_still_counts()
        => Assert.True(PendingFileRenames.RequireReboot([@"\??\C:\Windows\System32\old.exe"]));

    [Fact]
    public void A_missing_queue_is_refused()
        => Assert.Throws<ArgumentNullException>(() => PendingFileRenames.RequireReboot(null!));
}
