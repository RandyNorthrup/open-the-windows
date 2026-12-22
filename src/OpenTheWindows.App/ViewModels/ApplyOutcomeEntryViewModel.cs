// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Globalization;
using OpenTheWindows.App.Controls;
using OpenTheWindows.App.Resources;
using OpenTheWindows.Core.Engine;

namespace OpenTheWindows.App.ViewModels;

/// <summary>One row of the apply result: an entry and what actually happened to it.</summary>
internal sealed class ApplyOutcomeEntryViewModel
{
    /// <summary>Projects an entry outcome, shown as <paramref name="title"/>.</summary>
    public ApplyOutcomeEntryViewModel(EntryOutcome outcome, string title)
    {
        ArgumentNullException.ThrowIfNull(outcome);
        ArgumentNullException.ThrowIfNull(title);
        Id = outcome.Id.Value;
        Title = title;
        ResultTone = Tones.For(outcome.Result);
        ResultLabel = DisplayLabels.For(outcome.Result);
        RiskLabel = DisplayLabels.For(outcome.Risk);
        Note = outcome.Note;
    }

    /// <summary>The entry id.</summary>
    public string Id { get; }

    /// <summary>The setting's title.</summary>
    public string Title { get; }

    /// <summary>The result badge's color.</summary>
    public Tone ResultTone { get; }

    /// <summary>What happened to this entry (applied, skipped, managed, rolled back, …).</summary>
    public string ResultLabel { get; }

    /// <summary>The entry's risk label.</summary>
    public string RiskLabel { get; }

    /// <summary>An explanatory note, if any.</summary>
    public string? Note { get; }

    /// <summary>Spoken by screen readers for the list item.</summary>
    public override string ToString() => string.Create(CultureInfo.CurrentCulture, $"{Title}, {ResultLabel}");
}
