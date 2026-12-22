// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using OpenTheWindows.Core.Model;

namespace OpenTheWindows.App.Navigation;

/// <summary>
/// Maps the domain <see cref="Category"/> to the shell page that lists its settings. The
/// pages share <c>CategoryPageViewModel</c>. <see cref="Category.Updates"/> maps to the update
/// settings; pausing, holding and repairing updates is the separate Windows Update page.
/// </summary>
internal static class CategoryPages
{
    /// <summary>The categories in the order the app shows them.</summary>
    public static IReadOnlyList<Category> DisplayOrder { get; } =
        [Category.Privacy, Category.Security, Category.Performance, Category.Debloat, Category.Shell, Category.Updates];

    /// <summary>The page key for a category.</summary>
    public static string KeyFor(Category category) => category switch
    {
        Category.Privacy => PageKeys.Privacy,
        Category.Updates => PageKeys.UpdateSettings,
        Category.Security => PageKeys.Security,
        Category.Performance => PageKeys.Performance,
        Category.Debloat => PageKeys.Debloat,
        Category.Shell => PageKeys.Shell,
        _ => throw new ArgumentOutOfRangeException(nameof(category), category, "No page for this category."),
    };

    /// <summary>The page that lists a category's settings.</summary>
    public static NavigationItem PageFor(Category category) => ShellNavigation.Find(KeyFor(category));
}
