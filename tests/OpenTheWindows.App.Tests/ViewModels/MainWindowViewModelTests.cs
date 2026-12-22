// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using OpenTheWindows.App.Navigation;
using OpenTheWindows.App.Tests.Fakes;
using OpenTheWindows.App.ViewModels;
using OpenTheWindows.Core;

namespace OpenTheWindows.App.Tests.ViewModels;

/// <summary>Shell navigation behavior, driven with a fake navigation service (no UI thread).</summary>
public sealed class MainWindowViewModelTests
{
    private static readonly IReadOnlyList<NavigationItem> Pages =
    [
        ShellNavigation.Find(PageKeys.Dashboard),
        ShellNavigation.Find(PageKeys.About),
    ];

    [Fact]
    public void Selects_and_navigates_to_the_first_page_on_construction()
    {
        FakeNavigationService navigation = new();

        MainWindowViewModel shell = new(navigation, Pages);

        Assert.Equal(Pages[0], shell.SelectedItem);
        Assert.Equal([PageKeys.Dashboard], navigation.Navigations);
    }

    [Fact]
    public void Changing_the_selection_navigates_to_that_page()
    {
        FakeNavigationService navigation = new();
        MainWindowViewModel shell = new(navigation, Pages);
        Assert.Equal(Pages[0], shell.SelectedItem);

        shell.SelectedItem = Pages[1];

        Assert.Equal([PageKeys.Dashboard, PageKeys.About], navigation.Navigations);
    }

    [Fact]
    public void CurrentPage_changes_are_raised_as_property_changes()
    {
        FakeNavigationService navigation = new();
        MainWindowViewModel shell = new(navigation, Pages);
        List<string?> changed = [];
        shell.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        navigation.SetCurrentPage(new object());

        Assert.Contains(nameof(MainWindowViewModel.CurrentPage), changed, StringComparer.Ordinal);
    }

    [Fact]
    public void A_programmatic_navigation_moves_the_rail_selection_to_the_shown_page()
    {
        FakeNavigationService navigation = new();
        MainWindowViewModel shell = new(navigation, Pages);
        Assert.Equal(Pages[0], shell.SelectedItem);

        // A quick action (or any code path) navigates without touching the rail.
        navigation.NavigateTo(PageKeys.About);

        // The rail follows, so the highlight matches the page and clicking it works.
        Assert.Equal(Pages[1], shell.SelectedItem);
        // The sync must not navigate a second time.
        Assert.Equal([PageKeys.Dashboard, PageKeys.About], navigation.Navigations);
    }

    [Fact]
    public void Exposes_product_identity()
    {
        Assert.Equal(AppInfo.Title, MainWindowViewModel.Title);
        Assert.StartsWith(AppInfo.Title, MainWindowViewModel.WindowTitle, StringComparison.Ordinal);
        Assert.Equal(AppInfo.Version, MainWindowViewModel.Version);
    }

    [Fact]
    public void Rejects_null_dependencies()
    {
        Assert.Throws<ArgumentNullException>(() => new MainWindowViewModel(null!, Pages));
        Assert.Throws<ArgumentNullException>(() => new MainWindowViewModel(new FakeNavigationService(), null!));
    }
}
