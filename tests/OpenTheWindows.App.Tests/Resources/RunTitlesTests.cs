// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using OpenTheWindows.App.Resources;
using OpenTheWindows.Core.Catalog;
using OpenTheWindows.Core.Startup;
using OpenTheWindows.Core.Updates;

namespace OpenTheWindows.App.Tests.Resources;

/// <summary>The labels runs are journaled under read as titles a person recognizes.</summary>
public sealed class RunTitlesTests
{
    private static readonly TweakCatalog Catalog = CatalogLoader.LoadBuiltIn().Catalog!;

    [Theory]
    [InlineData("GUI Privacy", "Privacy settings")]
    [InlineData("profile power-user", "Power User profile")]
    [InlineData("balanced", "Balanced level")]
    [InlineData(StartupAppsService.ProfileName, "Startup app turned on or off")]
    [InlineData(UpdateControlService.PauseProfileName, "Windows Update paused")]
    [InlineData(UpdateControlService.ResumeProfileName, "Windows Update resumed")]
    [InlineData(UpdateTargetService.TargetProfileName, "Windows release held")]
    [InlineData("something-else", "something-else")]
    [InlineData("7", "7")]
    [InlineData("only:not an id", "not an id")]
    [InlineData("only:privacy.gone.entry", "privacy.gone.entry")]
    public void A_label_reads_as_a_title(string profile, string title) => Assert.Equal(title, RunTitles.For(profile, Catalog));

    [Fact]
    public void A_run_of_one_setting_takes_that_settings_title()
    {
        TweakDefinition entry = Catalog.Entries[0];

        Assert.Equal(entry.Title, RunTitles.For("only:" + entry.Id.Value, Catalog));
    }

    [Fact]
    public void Rejects_null()
    {
        Assert.Throws<ArgumentNullException>(() => RunTitles.For(null!, Catalog));
        Assert.Throws<ArgumentNullException>(() => RunTitles.For("x", null!));
        Assert.Throws<ArgumentNullException>(() => RunTitles.EntryTitle("x", null!));
    }
}
