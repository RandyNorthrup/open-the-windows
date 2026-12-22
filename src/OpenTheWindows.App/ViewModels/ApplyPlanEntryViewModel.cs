// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Globalization;
using OpenTheWindows.App.Controls;
using OpenTheWindows.App.Resources;
using OpenTheWindows.Core.Engine;

namespace OpenTheWindows.App.ViewModels;

/// <summary>One row of the what-if plan: an entry, what the run would do to it, and its actions.</summary>
internal sealed class ApplyPlanEntryViewModel
{
    /// <summary>Projects a planned entry, shown as <paramref name="title"/>.</summary>
    public ApplyPlanEntryViewModel(PlannedEntry entry, string title)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(title);
        Id = entry.Id.Value;
        Title = title;
        DispositionTone = Tones.For(entry.Disposition);
        RiskTone = Tones.For(entry.Risk);
        DispositionLabel = DisplayLabels.For(entry.Disposition);
        RiskLabel = DisplayLabels.For(entry.Risk);
        Note = entry.Note;
        WillApply = entry.Disposition is PlanDisposition.Apply or PlanDisposition.ManagedBreakGlass;
        Actions = [.. entry.Actions.Select(a =>
            string.Create(CultureInfo.InvariantCulture, $"{a.Kind}: {a.Target} [{a.Current}]"))];
    }

    /// <summary>The entry id.</summary>
    public string Id { get; }

    /// <summary>The setting's title.</summary>
    public string Title { get; }

    /// <summary>What the run would do to this entry.</summary>
    public string DispositionLabel { get; }

    /// <summary>The badge color of what the run would do.</summary>
    public Tone DispositionTone { get; }

    /// <summary>The risk badge's color.</summary>
    public Tone RiskTone { get; }

    /// <summary>The entry's risk label.</summary>
    public string RiskLabel { get; }

    /// <summary>An explanatory note (why blocked / managed / refused), if any.</summary>
    public string? Note { get; }

    /// <summary>True when this entry would actually change the machine.</summary>
    public bool WillApply { get; }

    /// <summary>The per-action lines (kind, target and current compliance state).</summary>
    public IReadOnlyList<string> Actions { get; }

    /// <summary>Spoken by screen readers for the list item.</summary>
    public override string ToString() => string.Create(CultureInfo.CurrentCulture, $"{Title}, {DispositionLabel}, {RiskLabel}");
}
