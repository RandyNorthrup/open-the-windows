// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using OpenTheWindows.App.Navigation;
using OpenTheWindows.Core.Model;

namespace OpenTheWindows.App.Tests.Navigation;

/// <summary>Every category maps to its settings page and is shown once.</summary>
public sealed class CategoryPagesTests
{
    [Theory]
    [InlineData(Category.Privacy, PageKeys.Privacy)]
    [InlineData(Category.Updates, PageKeys.UpdateSettings)]
    [InlineData(Category.Security, PageKeys.Security)]
    [InlineData(Category.Performance, PageKeys.Performance)]
    [InlineData(Category.Debloat, PageKeys.Debloat)]
    [InlineData(Category.Shell, PageKeys.Shell)]
    public void Maps_each_category_to_its_page(Category category, string expectedKey)
    {
        Assert.Equal(expectedKey, CategoryPages.KeyFor(category));
        Assert.Equal(expectedKey, CategoryPages.PageFor(category).Key);
    }

    [Fact]
    public void The_display_order_names_every_category_once()
        => Assert.Equal(Enum.GetValues<Category>().Order(), CategoryPages.DisplayOrder.Order());
}
