// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using OpenTheWindows.App.Controls;
using OpenTheWindows.App.Navigation;
using OpenTheWindows.App.Services;
using OpenTheWindows.Core;
using OpenTheWindows.Core.Model;

namespace OpenTheWindows.App.ViewModels;

/// <summary>A settings category on the dashboard: what it covers, how many settings it has, and what the last check found.</summary>
internal sealed partial class CategoryTileViewModel : ObservableObject
{
    private readonly IReadOnlyList<TweakId> _ids;

    [ObservableProperty]
    private IReadOnlyList<ChartSegment> _segments = [];

    [ObservableProperty]
    private string _statusLine;

    /// <summary>Creates the tile for <paramref name="page"/> over the settings it lists.</summary>
    public CategoryTileViewModel(NavigationItem page, IReadOnlyList<TweakId> ids)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(ids);
        Page = page;
        _ids = ids;
        _statusLine = Quantity.Of(ids.Count, "setting");
    }

    /// <summary>The page the tile opens.</summary>
    public NavigationItem Page { get; }

    /// <summary>Shows what <paramref name="results"/> knows about this category.</summary>
    public void Update(ScanResults results)
    {
        ArgumentNullException.ThrowIfNull(results);
        var tally = ComplianceTally.Of(_ids.Select(results.StateOf));
        bool scanned = tally.Total > 0;
        Segments = scanned ? tally.Segments : [];
        StatusLine = scanned
            ? string.Create(CultureInfo.CurrentCulture, $"{tally.InPlace:N0} of {Quantity.Of(_ids.Count, "setting")} in place")
            : Quantity.Of(_ids.Count, "setting");
    }

    /// <summary>Spoken by screen readers for the tile.</summary>
    public override string ToString() => $"{Page.Title}, {StatusLine}. {Page.Summary}";
}
