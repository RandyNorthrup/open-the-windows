// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Windows;
using System.Windows.Media;

namespace OpenTheWindows.App.Controls;

/// <summary>A ring (donut) chart: the segments run clockwise from the top.</summary>
internal sealed class SegmentRing : SegmentChart
{
    private const double FullCircle = 2 * Math.PI;
    private const double TopAngle = -Math.PI / 2;
    private const double GapPixels = 2;

    /// <summary>Identifies <see cref="Thickness"/>.</summary>
    public static readonly DependencyProperty ThicknessProperty = DependencyProperty.Register(
        nameof(Thickness), typeof(double), typeof(SegmentRing), new FrameworkPropertyMetadata(8d, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>The width of the ring's band.</summary>
    public double Thickness
    {
        get => (double)GetValue(ThicknessProperty);
        set => SetValue(ThicknessProperty, value);
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        base.OnRender(drawingContext);
        double radius = (Math.Min(ActualWidth, ActualHeight) - Thickness) / 2;
        if (radius <= 0)
        {
            return;
        }

        var center = new Point(ActualWidth / 2, ActualHeight / 2);
        IReadOnlyList<(double Start, double Length, Tone Tone)> slices = Layout(Segments);
        if (slices.Count <= 1)
        {
            Brush? whole = slices.Count == 0 ? TrackBrush : BrushFor(slices[0].Tone);
            drawingContext.DrawEllipse(null, new Pen(whole, Thickness), center, radius, radius);
            return;
        }

        double gap = GapPixels / radius;
        foreach ((double start, double length, Tone tone) in slices)
        {
            double from = TopAngle + (start * FullCircle);
            double sweep = Math.Max((length * FullCircle) - gap, gap);
            drawingContext.DrawGeometry(null, new Pen(BrushFor(tone), Thickness), Arc(center, radius, from, sweep));
        }
    }

    private static StreamGeometry Arc(Point center, double radius, double from, double sweep)
    {
        StreamGeometry geometry = new();
        using (StreamGeometryContext context = geometry.Open())
        {
            context.BeginFigure(PointAt(center, radius, from), isFilled: false, isClosed: false);
            context.ArcTo(
                PointAt(center, radius, from + sweep), new Size(radius, radius), rotationAngle: 0,
                isLargeArc: sweep > Math.PI, SweepDirection.Clockwise, isStroked: true, isSmoothJoin: false);
        }

        geometry.Freeze();
        return geometry;
    }

    private static Point PointAt(Point center, double radius, double angle)
        => new(center.X + (radius * Math.Cos(angle)), center.Y + (radius * Math.Sin(angle)));
}
