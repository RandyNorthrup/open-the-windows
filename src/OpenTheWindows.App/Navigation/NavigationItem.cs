// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

namespace OpenTheWindows.App.Navigation;

/// <summary>
/// One page of the shell: the <paramref name="Key"/> the
/// <see cref="Services.INavigationService"/> navigates to, and what the navigation rail and
/// the page's own heading show for it.
/// </summary>
/// <param name="Key">A <see cref="PageKeys"/> value.</param>
/// <param name="Title">The label shown in the navigation list and as the page heading.</param>
/// <param name="Group">The heading the page is listed under in the navigation list.</param>
/// <param name="Glyph">The page's icon (a <see cref="Resources.Glyphs"/> value).</param>
/// <param name="Summary">One sentence saying what the page is for.</param>
internal sealed record NavigationItem(string Key, string Title, string Group, string Glyph, string Summary)
{
    /// <summary>Spoken by screen readers for the list item.</summary>
    public override string ToString() => Title;
}
