// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Globalization;
using OpenTheWindows.App.Controls;
using OpenTheWindows.App.Resources;
using OpenTheWindows.Core.Catalog;
using OpenTheWindows.Core.Journal;

namespace OpenTheWindows.App.ViewModels;

/// <summary>One entry of a prior run in the History detail pane: its title, outcome, risk and the actions it recorded.</summary>
internal sealed class HistoryEntryViewModel
{
    /// <summary>
    /// Projects one journal entry, titled from <paramref name="catalog"/>; <paramref name="isUndo"/>
    /// marks an entry of a run that undid an earlier one, where "applied" means put back.
    /// </summary>
    public HistoryEntryViewModel(JournalEntry entry, TweakCatalog catalog, bool isUndo = false)
    {
        ArgumentNullException.ThrowIfNull(entry);
        Id = entry.Id;
        Title = RunTitles.EntryTitle(entry.Id, catalog);
        ResultLabel = isUndo && entry.Result == ApplyState.Applied ? "Put back" : DisplayLabels.For(entry.Result);
        ResultTone = Tones.For(entry.Result);
        RiskLabel = DisplayLabels.For(entry.Risk);
        RiskTone = Tones.For(entry.Risk);
        ActionCount = entry.Actions.Count;
        CanRevert = !isUndo && entry.Result == ApplyState.Applied;
    }

    /// <summary>The catalog entry id.</summary>
    public string Id { get; }

    /// <summary>The setting's title, or its id when this version's catalog does not have it.</summary>
    public string Title { get; }

    /// <summary>The entry's outcome in the run.</summary>
    public string ResultLabel { get; }

    /// <summary>The outcome's badge color.</summary>
    public Tone ResultTone { get; }

    /// <summary>The entry's risk tier.</summary>
    public string RiskLabel { get; }

    /// <summary>The risk badge's color.</summary>
    public Tone RiskTone { get; }

    /// <summary>How many actions the entry recorded.</summary>
    public int ActionCount { get; }

    /// <summary>True when the entry was applied, so reverting it alone has something to put back.</summary>
    public bool CanRevert { get; }

    /// <summary>Spoken by screen readers for the list item.</summary>
    public override string ToString() => string.Create(CultureInfo.CurrentCulture, $"{Title}, {ResultLabel}, {RiskLabel}");
}
