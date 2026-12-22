// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using OpenTheWindows.App.Resources;

namespace OpenTheWindows.App.Navigation;

/// <summary>
/// The ordered set of pages the shell shows in its navigation list. This is the
/// single source of truth for "which pages exist" and how each is introduced; each entry
/// must have a matching keyed <see cref="ViewModels.IPageViewModel"/> registration and a
/// view <c>DataTemplate</c>.
/// </summary>
internal static class ShellNavigation
{
    /// <summary>The navigation entries, in display order; pages of one group are adjacent.</summary>
    public static IReadOnlyList<NavigationItem> Pages { get; } =
    [
        new(PageKeys.Dashboard, Strings.Nav_Dashboard, Strings.Group_Overview, Glyphs.Home, Strings.Summary_Dashboard),
        new(PageKeys.Profiles, Strings.Nav_Profiles, Strings.Group_Overview, Glyphs.Checklist, Strings.Summary_Profiles),
        new(PageKeys.Privacy, Strings.Nav_Privacy, Strings.Group_Settings, Glyphs.Lock, Strings.Summary_Privacy),
        new(PageKeys.Security, Strings.Nav_Security, Strings.Group_Settings, Glyphs.Shield, Strings.Summary_Security),
        new(PageKeys.Performance, Strings.Nav_Performance, Strings.Group_Settings, Glyphs.Speed, Strings.Summary_Performance),
        new(PageKeys.Debloat, Strings.Nav_Debloat, Strings.Group_Settings, Glyphs.Broom, Strings.Summary_Debloat),
        new(PageKeys.Shell, Strings.Nav_Shell, Strings.Group_Settings, Glyphs.Taskbar, Strings.Summary_Shell),
        new(PageKeys.AllSettings, Strings.Nav_AllSettings, Strings.Group_Settings, Glyphs.Search, Strings.Summary_AllSettings),
        new(PageKeys.Updates, Strings.Nav_Updates, Strings.Group_Updates, Glyphs.Sync, Strings.Summary_Updates),
        new(PageKeys.UpdateSettings, Strings.Nav_UpdateSettings, Strings.Group_Updates, Glyphs.Calendar, Strings.Summary_UpdateSettings),
        new(PageKeys.Startup, Strings.Nav_Startup, Strings.Group_Activity, Glyphs.Power, Strings.Summary_Startup),
        new(PageKeys.Access, Strings.Nav_Access, Strings.Group_Activity, Glyphs.Eye, Strings.Summary_Access),
        new(PageKeys.History, Strings.Nav_History, Strings.Group_Activity, Glyphs.History, Strings.Summary_History),
        new(PageKeys.Settings, Strings.Nav_Settings, Strings.Group_App, Glyphs.Settings, Strings.Summary_Settings),
        new(PageKeys.Guide, Strings.Nav_Guide, Strings.Group_App, Glyphs.Book, Strings.Summary_Guide),
        new(PageKeys.About, Strings.Nav_About, Strings.Group_App, Glyphs.Info, Strings.Summary_About),
    ];

    /// <summary>The page registered under <paramref name="pageKey"/>.</summary>
    public static NavigationItem Find(string pageKey)
        => Pages.First(page => string.Equals(page.Key, pageKey, StringComparison.Ordinal));
}
