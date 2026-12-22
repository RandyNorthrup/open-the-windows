// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Globalization;
using OpenTheWindows.App.Navigation;
using OpenTheWindows.App.Resources;
using OpenTheWindows.Core;
using OpenTheWindows.Core.Model;

namespace OpenTheWindows.App.ViewModels;

/// <summary>What a profile does in one category: how far up the level dial it goes and how many settings that selects here.</summary>
/// <param name="Category">The category.</param>
/// <param name="Level">The profile's level for it.</param>
/// <param name="Count">How many settings the profile selects in it on this PC.</param>
internal sealed record ProfileCategoryViewModel(Category Category, Level Level, int Count)
{
    /// <summary>The page that lists the category's settings.</summary>
    public NavigationItem Page => CategoryPages.PageFor(Category);

    /// <summary>The level's name.</summary>
    public string LevelLabel => DisplayLabels.For(Level);

    /// <summary>What the level means.</summary>
    public string LevelDescription => DisplayLabels.Explain(Level);

    /// <summary>The count in words.</summary>
    public string CountLabel => Count == 0 ? "No changes" : Quantity.Of(Count, "change");

    /// <summary>Spoken by screen readers for the row.</summary>
    public override string ToString() => string.Create(CultureInfo.CurrentCulture, $"{Page.Title}, {LevelLabel}, {CountLabel}");
}
