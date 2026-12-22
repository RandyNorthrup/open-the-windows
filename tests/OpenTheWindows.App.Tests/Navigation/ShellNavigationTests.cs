// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Reflection;
using OpenTheWindows.App.Navigation;

namespace OpenTheWindows.App.Tests.Navigation;

/// <summary>The navigation list shows every page once, introduced and grouped.</summary>
public sealed class ShellNavigationTests
{
    [Fact]
    public void Every_page_key_is_listed_once()
    {
        IEnumerable<string> keys = typeof(PageKeys).GetFields(BindingFlags.Public | BindingFlags.Static).Select(f => (string)f.GetRawConstantValue()!);

        Assert.Equal(keys.Order(StringComparer.Ordinal), ShellNavigation.Pages.Select(p => p.Key).Order(StringComparer.Ordinal), StringComparer.Ordinal);
    }

    [Fact]
    public void Every_page_says_what_it_is_for()
        => Assert.All(ShellNavigation.Pages, p =>
        {
            Assert.NotEmpty(p.Title);
            Assert.NotEmpty(p.Glyph);
            Assert.EndsWith(".", p.Summary, StringComparison.Ordinal);
            Assert.Equal(p.Title, p.ToString());
        });

    [Fact]
    public void Pages_of_one_group_are_adjacent()
    {
        string[] groups = [.. ShellNavigation.Pages.Select(p => p.Group)];

        int runs = 1 + groups.Zip(groups.Skip(1)).Count(pair => !string.Equals(pair.First, pair.Second, StringComparison.Ordinal));

        Assert.Equal(groups.Distinct(StringComparer.Ordinal).Count(), runs);
    }
}
