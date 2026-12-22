// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using OpenTheWindows.App.Resources;
using OpenTheWindows.Core.Catalog;

namespace OpenTheWindows.App.Tests.Resources;

/// <summary>Every setting is listed under a plain-language topic of its own category.</summary>
public sealed class SettingTopicsTests
{
    private static readonly TweakCatalog Catalog = CatalogLoader.LoadBuiltIn().Catalog!;

    [Fact]
    public void Every_built_in_setting_has_a_topic()
        => Assert.DoesNotContain(Catalog.Entries, e => string.Equals(SettingTopics.TitleOf(e), SettingTopics.Other, StringComparison.Ordinal));

    [Fact]
    public void Settings_with_one_topic_title_sort_together()
        => Assert.All(
            Catalog.Entries.GroupBy(e => (e.Category, Title: SettingTopics.TitleOf(e))),
            group => Assert.Single(group.Select(SettingTopics.OrderOf).Distinct()));

    [Fact]
    public void A_setting_without_a_known_topic_comes_last()
    {
        TweakDefinition known = Catalog.Entries[0];
        TweakDefinition unknown = known with { Id = new("privacy.not-a-topic.example") };

        Assert.Equal(SettingTopics.Other, SettingTopics.TitleOf(unknown));
        Assert.All(Catalog.Entries, e => Assert.True(SettingTopics.OrderOf(e) < SettingTopics.OrderOf(unknown)));
    }
}
