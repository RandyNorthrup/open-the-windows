// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Windows;
using System.Windows.Media;
using OpenTheWindows.Core.Model;

namespace OpenTheWindows.App.Controls;

/// <summary>Four rising bars that show how far up the level dial a category or profile sits.</summary>
internal sealed class LevelMeter : FrameworkElement
{
    private const int BarCount = (int)Level.Paranoid;
    private const double GapPixels = 2;
    private const double CornerRadius = 1;

    /// <summary>Identifies <see cref="Level"/>.</summary>
    public static readonly DependencyProperty LevelProperty = Register(nameof(Level), Level.Off);

    /// <summary>Identifies <see cref="FilledBrush"/>.</summary>
    public static readonly DependencyProperty FilledBrushProperty = Register<Brush?>(nameof(FilledBrush), null);

    /// <summary>Identifies <see cref="EmptyBrush"/>.</summary>
    public static readonly DependencyProperty EmptyBrushProperty = Register<Brush?>(nameof(EmptyBrush), null);

    /// <summary>The level to show: Off fills no bar, Paranoid fills all four.</summary>
    public Level Level
    {
        get => (Level)GetValue(LevelProperty);
        set => SetValue(LevelProperty, value);
    }

    /// <summary>The brush of the bars up to the level.</summary>
    public Brush? FilledBrush
    {
        get => (Brush?)GetValue(FilledBrushProperty);
        set => SetValue(FilledBrushProperty, value);
    }

    /// <summary>The brush of the bars above the level.</summary>
    public Brush? EmptyBrush
    {
        get => (Brush?)GetValue(EmptyBrushProperty);
        set => SetValue(EmptyBrushProperty, value);
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        base.OnRender(drawingContext);
        double width = (ActualWidth - (GapPixels * (BarCount - 1))) / BarCount;
        if (width <= 0)
        {
            return;
        }

        for (int bar = 1; bar <= BarCount; bar++)
        {
            double height = ActualHeight * bar / BarCount;
            var bounds = new Rect((bar - 1) * (width + GapPixels), ActualHeight - height, width, height);
            drawingContext.DrawRoundedRectangle(bar <= (int)Level ? FilledBrush : EmptyBrush, null, bounds, CornerRadius, CornerRadius);
        }
    }

    private static DependencyProperty Register<T>(string name, T defaultValue) => DependencyProperty.Register(
        name, typeof(T), typeof(LevelMeter), new FrameworkPropertyMetadata(defaultValue, FrameworkPropertyMetadataOptions.AffectsRender));
}
