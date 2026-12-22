// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Globalization;
using OpenTheWindows.Core.Catalog;
using OpenTheWindows.Core.Model;
using OpenTheWindows.Core.Startup;
using OpenTheWindows.Core.Updates;

namespace OpenTheWindows.App.Resources;

/// <summary>
/// Turns the profile label a run was journaled under into a title a person recognizes:
/// <c>only:privacy.ads.disable-language-list</c> becomes the setting's own title,
/// <c>GUI Privacy</c> becomes "Privacy settings". A label with no known form is shown as is.
/// </summary>
internal static class RunTitles
{
    /// <summary>The prefix of a run this app started from a settings page; the page title follows it.</summary>
    public const string SettingsPagePrefix = "GUI ";

    /// <summary>The prefix of a run this app started from the Profiles page; the profile id follows it.</summary>
    public const string ProfilePrefix = "profile ";

    private const string SingleEntryPrefix = "only:";

    /// <summary>The title for a run journaled as <paramref name="profile"/>.</summary>
    public static string For(string profile, TweakCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(catalog);
        if (profile.StartsWith(SingleEntryPrefix, StringComparison.Ordinal))
        {
            return EntryTitle(profile[SingleEntryPrefix.Length..], catalog);
        }

        if (profile.StartsWith(SettingsPagePrefix, StringComparison.Ordinal))
        {
            return string.Create(CultureInfo.CurrentCulture, $"{profile[SettingsPagePrefix.Length..]} settings");
        }

        if (profile.StartsWith(ProfilePrefix, StringComparison.Ordinal))
        {
            return string.Create(CultureInfo.CurrentCulture, $"{Words(profile[ProfilePrefix.Length..])} profile");
        }

        return profile switch
        {
            StartupAppsService.ProfileName => "Startup app turned on or off",
            UpdateControlService.PauseProfileName => "Windows Update paused",
            UpdateControlService.ResumeProfileName => "Windows Update resumed",
            UpdateTargetService.TargetProfileName => "Windows release held",
            _ => Enum.TryParse(profile, ignoreCase: true, out Level level) && Enum.IsDefined(level)
                ? string.Create(CultureInfo.CurrentCulture, $"{DisplayLabels.For(level)} level")
                : profile,
        };
    }

    /// <summary>The title of the entry <paramref name="id"/>, or the id itself when the catalog does not have it.</summary>
    public static string EntryTitle(string id, TweakCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        return TweakId.IsValid(id) && catalog.TryGet(new TweakId(id), out TweakDefinition? entry) ? entry.Title : id;
    }

    // "power-user" → "Power User".
    private static string Words(string id) => CultureInfo.CurrentCulture.TextInfo.ToTitleCase(id.Replace('-', ' '));
}
