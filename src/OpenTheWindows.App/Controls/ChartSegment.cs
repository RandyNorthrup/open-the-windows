// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

namespace OpenTheWindows.App.Controls;

/// <summary>One part of a <see cref="SegmentRing"/> or <see cref="SegmentBar"/>.</summary>
/// <param name="Value">The part's size; parts are drawn in proportion to the total.</param>
/// <param name="Tone">What the part means, which picks its color.</param>
/// <param name="Label">The part's name, shown in the legend beside the chart.</param>
internal sealed record ChartSegment(double Value, Tone Tone, string Label);
