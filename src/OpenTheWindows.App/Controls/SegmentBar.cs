// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Windows;
using System.Windows.Media;

namespace OpenTheWindows.App.Controls;

/// <summary>A horizontal stacked bar with rounded ends.</summary>
internal sealed class SegmentBar : SegmentChart
{
    private const double GapPixels = 2;

    /// <inheritdoc />
    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        base.OnRender(drawingContext);
        double radius = ActualHeight / 2;
        var bounds = new Rect(0, 0, ActualWidth, ActualHeight);
        IReadOnlyList<(double Start, double Length, Tone Tone)> slices = Layout(Segments);
        if (slices.Count == 0)
        {
            drawingContext.DrawRoundedRectangle(TrackBrush, null, bounds, radius, radius);
            return;
        }

        drawingContext.PushClip(new RectangleGeometry(bounds, radius, radius));
        foreach ((double start, double length, Tone tone) in slices)
        {
            bool last = start + length >= 1 - double.Epsilon;
            double width = Math.Max((length * ActualWidth) - (last ? 0 : GapPixels), GapPixels);
            drawingContext.DrawRectangle(BrushFor(tone), null, new Rect(start * ActualWidth, 0, width, ActualHeight));
        }

        drawingContext.Pop();
    }
}
