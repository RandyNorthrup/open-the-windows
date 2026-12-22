// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

namespace OpenTheWindows.Core.Reports;

/// <summary>One counted outcome on an HTML report: a tile, and a part of the bar when <paramref name="InBar"/> is set.</summary>
/// <param name="Label">What was counted.</param>
/// <param name="Count">How many.</param>
/// <param name="CssClass">The outcome's color class.</param>
/// <param name="InBar">False for counts that say nothing about the result, such as rules that do not apply.</param>
internal sealed record HtmlReportCount(string Label, int Count, string CssClass, bool InBar = true);
