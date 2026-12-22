// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Windows;
using System.Windows.Media;

namespace OpenTheWindows.App.Controls;

/// <summary>
/// Base of the proportional charts: a list of <see cref="ChartSegment"/> drawn over a track,
/// colored by tone through theme brushes set in <c>Resources/Controls.xaml</c>. The charts are
/// decoration beside a text legend, so color is never the only signal.
/// </summary>
internal abstract class SegmentChart : FrameworkElement
{
    /// <summary>Identifies <see cref="Segments"/>.</summary>
    public static readonly DependencyProperty SegmentsProperty = Register<IReadOnlyList<ChartSegment>>(nameof(Segments), []);

    /// <summary>Identifies <see cref="TrackBrush"/>.</summary>
    public static readonly DependencyProperty TrackBrushProperty = RegisterBrush(nameof(TrackBrush));

    /// <summary>Identifies <see cref="NeutralBrush"/>.</summary>
    public static readonly DependencyProperty NeutralBrushProperty = RegisterBrush(nameof(NeutralBrush));

    /// <summary>Identifies <see cref="AccentBrush"/>.</summary>
    public static readonly DependencyProperty AccentBrushProperty = RegisterBrush(nameof(AccentBrush));

    /// <summary>Identifies <see cref="PositiveBrush"/>.</summary>
    public static readonly DependencyProperty PositiveBrushProperty = RegisterBrush(nameof(PositiveBrush));

    /// <summary>Identifies <see cref="CautionBrush"/>.</summary>
    public static readonly DependencyProperty CautionBrushProperty = RegisterBrush(nameof(CautionBrush));

    /// <summary>Identifies <see cref="CriticalBrush"/>.</summary>
    public static readonly DependencyProperty CriticalBrushProperty = RegisterBrush(nameof(CriticalBrush));

    /// <summary>The parts to draw, in order.</summary>
    public IReadOnlyList<ChartSegment> Segments
    {
        get => (IReadOnlyList<ChartSegment>)GetValue(SegmentsProperty);
        set => SetValue(SegmentsProperty, value);
    }

    /// <summary>The brush of the empty track.</summary>
    public Brush? TrackBrush
    {
        get => (Brush?)GetValue(TrackBrushProperty);
        set => SetValue(TrackBrushProperty, value);
    }

    /// <summary>The brush of <see cref="Tone.Neutral"/> parts.</summary>
    public Brush? NeutralBrush
    {
        get => (Brush?)GetValue(NeutralBrushProperty);
        set => SetValue(NeutralBrushProperty, value);
    }

    /// <summary>The brush of <see cref="Tone.Accent"/> parts.</summary>
    public Brush? AccentBrush
    {
        get => (Brush?)GetValue(AccentBrushProperty);
        set => SetValue(AccentBrushProperty, value);
    }

    /// <summary>The brush of <see cref="Tone.Positive"/> parts.</summary>
    public Brush? PositiveBrush
    {
        get => (Brush?)GetValue(PositiveBrushProperty);
        set => SetValue(PositiveBrushProperty, value);
    }

    /// <summary>The brush of <see cref="Tone.Caution"/> parts.</summary>
    public Brush? CautionBrush
    {
        get => (Brush?)GetValue(CautionBrushProperty);
        set => SetValue(CautionBrushProperty, value);
    }

    /// <summary>The brush of <see cref="Tone.Critical"/> and <see cref="Tone.CriticalStrong"/> parts.</summary>
    public Brush? CriticalBrush
    {
        get => (Brush?)GetValue(CriticalBrushProperty);
        set => SetValue(CriticalBrushProperty, value);
    }

    /// <summary>
    /// Lays the segments end to end along a track of length 1. Parts without a size are
    /// skipped, so an empty chart is just its track.
    /// </summary>
    public static IReadOnlyList<(double Start, double Length, Tone Tone)> Layout(IReadOnlyList<ChartSegment> segments)
    {
        ArgumentNullException.ThrowIfNull(segments);
        double total = segments.Sum(s => Math.Max(0, s.Value));
        List<(double Start, double Length, Tone Tone)> slices = [];
        if (total <= 0)
        {
            return slices;
        }

        double start = 0;
        foreach (ChartSegment segment in segments.Where(s => s.Value > 0))
        {
            double length = segment.Value / total;
            slices.Add((start, length, segment.Tone));
            start += length;
        }

        return slices;
    }

    /// <summary>The brush that draws <paramref name="tone"/>.</summary>
    protected Brush? BrushFor(Tone tone) => tone switch
    {
        Tone.Accent => AccentBrush,
        Tone.Positive => PositiveBrush,
        Tone.Caution => CautionBrush,
        Tone.Critical or Tone.CriticalStrong => CriticalBrush,
        _ => NeutralBrush,
    };

    private static DependencyProperty RegisterBrush(string name) => Register<Brush?>(name, null);

    private static DependencyProperty Register<T>(string name, T defaultValue) => DependencyProperty.Register(
        name, typeof(T), typeof(SegmentChart), new FrameworkPropertyMetadata(defaultValue, FrameworkPropertyMetadataOptions.AffectsRender));
}
