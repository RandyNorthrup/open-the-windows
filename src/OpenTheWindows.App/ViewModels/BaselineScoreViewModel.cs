// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Globalization;
using OpenTheWindows.App.Controls;
using OpenTheWindows.Core.Audit;

namespace OpenTheWindows.App.ViewModels;

/// <summary>One baseline's audit score for the dashboard: the title, the 0-100 score and an outcome summary.</summary>
internal sealed class BaselineScoreViewModel
{
    private const int FullScore = 100;

    /// <summary>Projects a baseline and its audit report into the dashboard row.</summary>
    public BaselineScoreViewModel(Baseline baseline, AuditReport report)
    {
        ArgumentNullException.ThrowIfNull(baseline);
        ArgumentNullException.ThrowIfNull(report);
        Title = baseline.Title;
        Score = report.Score;
        AuditSummary summary = report.Summary;
        Segments = [new(Score, Tone.Accent, "Score"), new(FullScore - Score, Tone.Neutral, "Remaining")];
        Summary = string.Create(CultureInfo.CurrentCulture,
            $"{summary.Pass} passed, {summary.Fail} did not, {summary.Manual} to check by hand, {summary.NotApplicable} not for this PC, {summary.Unknown} could not be read");
    }

    /// <summary>The baseline title.</summary>
    public string Title { get; }

    /// <summary>The weighted 0-100 score.</summary>
    public int Score { get; }

    /// <summary>The score as "N / 100".</summary>
    public string ScoreLabel => string.Create(CultureInfo.CurrentCulture, $"{Score} / {FullScore}");

    /// <summary>The score as a ring: the part reached and the part missing.</summary>
    public IReadOnlyList<ChartSegment> Segments { get; }

    /// <summary>How many checks had each outcome, in words.</summary>
    public string Summary { get; }
}
