// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Globalization;
using OpenTheWindows.App.Controls;
using OpenTheWindows.App.Resources;
using OpenTheWindows.Core;
using OpenTheWindows.Core.Catalog;
using OpenTheWindows.Core.Journal;

namespace OpenTheWindows.App.ViewModels;

/// <summary>
/// One prior run in the History list: when, what, its outcome, whether its journal
/// verifies, whether a later run reverted it, and whether it can be reverted now.
/// </summary>
internal sealed class HistoryRunViewModel
{
    /// <summary>
    /// Projects a journal summary, titled from <paramref name="catalog"/>;
    /// <paramref name="reverted"/> marks a run a later completed revert undid.
    /// </summary>
    public HistoryRunViewModel(JournalSummary summary, TweakCatalog catalog, bool reverted = false)
    {
        ArgumentNullException.ThrowIfNull(summary);
        RunId = summary.RunId;
        StartedAtLabel = summary.StartedAt.LocalDateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.CurrentCulture);
        DayLabel = summary.StartedAt.LocalDateTime.ToString("D", CultureInfo.CurrentCulture);
        TimeLabel = summary.StartedAt.LocalDateTime.ToString("t", CultureInfo.CurrentCulture);
        Profile = summary.Profile;
        Title = RunTitles.For(summary.Profile, catalog);
        ResultLabel = DisplayLabels.For(summary.Result);
        ResultTone = Tones.For(summary.Result);
        EntryCount = summary.EntryCount;
        EntryCountLabel = Quantity.Of(summary.EntryCount, "setting");
        IsRevert = summary.RevertOf is not null;
        Glyph = IsRevert ? Glyphs.Undo : Glyphs.CheckCircle;
        IsReverted = reverted;
        Integrity = summary.Integrity;
        IntegrityLabel = DisplayLabels.For(summary.Integrity);
        IsTrusted = summary.Integrity is JournalIntegrity.Verified or JournalIntegrity.Unverified;
        CanRevert = summary.Result is RunState.Completed or RunState.Failed && !IsRevert && IsTrusted;
    }

    /// <summary>The run id.</summary>
    public Guid RunId { get; }

    /// <summary>When the run started (local time).</summary>
    public string StartedAtLabel { get; }

    /// <summary>The day the run started, in full; the list is grouped by it.</summary>
    public string DayLabel { get; }

    /// <summary>The time of day the run started.</summary>
    public string TimeLabel { get; }

    /// <summary>The profile/label the run was journaled under.</summary>
    public string Profile { get; }

    /// <summary>What the run did, in words.</summary>
    public string Title { get; }

    /// <summary>The icon: a change, or an undo.</summary>
    public string Glyph { get; }

    /// <summary>The run's final state.</summary>
    public string ResultLabel { get; }

    /// <summary>The final state's badge color.</summary>
    public Tone ResultTone { get; }

    /// <summary>How many entries the run touched.</summary>
    public int EntryCount { get; }

    /// <summary>How many entries the run touched, in words.</summary>
    public string EntryCountLabel { get; }

    /// <summary>True when this run is itself a revert of another run.</summary>
    public bool IsRevert { get; }

    /// <summary>True when a later completed revert undid some or all of this run.</summary>
    public bool IsReverted { get; }

    /// <summary>Whether the run's journal verifies.</summary>
    public JournalIntegrity Integrity { get; }

    /// <summary>The localized integrity label.</summary>
    public string IntegrityLabel { get; }

    /// <summary>True when the journal can be trusted for revert (it verifies, or verification is deferred to the revert).</summary>
    public bool IsTrusted { get; }

    /// <summary>True when the journal failed verification or could not be read (it is never replayed).</summary>
    public bool IsUntrusted => !IsTrusted;

    /// <summary>
    /// True when this run can be reverted: an apply run (not a revert) that completed, or
    /// failed part-way, with a trusted journal. The engine still skips entries already
    /// reverted and refuses when a later run changed the same settings.
    /// </summary>
    public bool CanRevert { get; }

    /// <summary>Spoken by screen readers for the list item.</summary>
    public override string ToString() => string.Create(CultureInfo.CurrentCulture,
        $"{StartedAtLabel}, {Title}, {ResultLabel}, {EntryCountLabel}{(IsRevert ? ", undo of an earlier run" : string.Empty)}{(IsReverted ? ", undone" : string.Empty)}{(IsTrusted ? string.Empty : ", " + IntegrityLabel)}");
}
