// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Windows;
using System.Windows.Controls;

namespace OpenTheWindows.App.Controls;

/// <summary>
/// A small rounded badge: an optional icon and a short label, colored by <see cref="Tone"/>.
/// The label always says what the color says. Its look is in <c>Resources/Controls.xaml</c>.
/// </summary>
internal sealed class Pill : Control
{
    /// <summary>Identifies <see cref="Text"/>.</summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text), typeof(string), typeof(Pill), new FrameworkPropertyMetadata(string.Empty));

    /// <summary>Identifies <see cref="Glyph"/>.</summary>
    public static readonly DependencyProperty GlyphProperty = DependencyProperty.Register(
        nameof(Glyph), typeof(string), typeof(Pill), new FrameworkPropertyMetadata(string.Empty));

    /// <summary>Identifies <see cref="Tone"/>.</summary>
    public static readonly DependencyProperty ToneProperty = DependencyProperty.Register(
        nameof(Tone), typeof(Tone), typeof(Pill), new FrameworkPropertyMetadata(Tone.Neutral));

    /// <summary>The label.</summary>
    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>The icon (a <see cref="Resources.Glyphs"/> value), or empty for none.</summary>
    public string Glyph
    {
        get => (string)GetValue(GlyphProperty);
        set => SetValue(GlyphProperty, value);
    }

    /// <summary>What the badge means.</summary>
    public Tone Tone
    {
        get => (Tone)GetValue(ToneProperty);
        set => SetValue(ToneProperty, value);
    }
}
