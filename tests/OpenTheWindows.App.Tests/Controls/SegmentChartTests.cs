// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using OpenTheWindows.App.Controls;

namespace OpenTheWindows.App.Tests.Controls;

/// <summary>The charts lay their parts out end to end in proportion to their size.</summary>
public sealed class SegmentChartTests
{
    [Fact]
    public void Parts_fill_the_track_in_order_and_in_proportion()
    {
        IReadOnlyList<(double Start, double Length, Tone Tone)> slices = SegmentChart.Layout(
            [new(1, Tone.Positive, "a"), new(0, Tone.Caution, "b"), new(3, Tone.Critical, "c")]);

        Assert.Equal([(0, 0.25, Tone.Positive), (0.25, 0.75, Tone.Critical)], slices);
    }

    [Fact]
    public void A_chart_with_nothing_to_show_has_no_parts()
    {
        Assert.Empty(SegmentChart.Layout([]));
        Assert.Empty(SegmentChart.Layout([new(0, Tone.Positive, "a"), new(-2, Tone.Caution, "b")]));
        Assert.Throws<ArgumentNullException>(() => SegmentChart.Layout(null!));
    }
}
