// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using OpenTheWindows.App.Controls;
using OpenTheWindows.App.Resources;
using OpenTheWindows.Core.Catalog;
using OpenTheWindows.Core.Catalog.Actions;
using OpenTheWindows.Core.Engine;
using OpenTheWindows.Core.Model;

namespace OpenTheWindows.App.ViewModels;

/// <summary>
/// One catalog entry as shown in a category list and detail pane: its
/// selection checkbox, risk / restart badges and the detail fields (rationale,
/// side effects, human-readable actions, sources) and, once the page has been
/// scanned, what this PC currently has. Read-only over the <see cref="TweakDefinition"/>;
/// only <see cref="IsSelected"/> and the scanned <see cref="State"/> change.
/// </summary>
internal sealed partial class TweakItemViewModel : ObservableObject
{
    [ObservableProperty]
    private bool _isSelected;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasState), nameof(StateLabel), nameof(StateTone), nameof(IsInPlace), nameof(IsDrift))]
    private ComplianceState? _state;

    /// <summary>Wraps a catalog entry, listed under <paramref name="groupTitle"/>.</summary>
    public TweakItemViewModel(TweakDefinition entry, string groupTitle)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(groupTitle);
        GroupTitle = groupTitle;
        Definition = entry;
        ActionSummaries = [.. entry.Actions.Select(ActionText.Describe)];
        Sources = [.. entry.Sources.Select(u => u.ToString())];
    }

    /// <summary>The heading this entry is listed under.</summary>
    public string GroupTitle { get; }

    /// <summary>The entry this item wraps (for the apply/plan engine).</summary>
    public TweakDefinition Definition { get; }

    /// <summary>The entry id.</summary>
    public TweakId Id => Definition.Id;

    /// <summary>The entry id as text.</summary>
    public string IdText => Definition.Id.Value;

    /// <summary>The entry title.</summary>
    public string Title => Definition.Title;

    /// <summary>What the entry does.</summary>
    public string Description => Definition.Description;

    /// <summary>Why the entry exists.</summary>
    public string Rationale => Definition.Rationale;

    /// <summary>The risk tier.</summary>
    public RiskTier Risk => Definition.Risk;

    /// <summary>The localized risk label.</summary>
    public string RiskLabel => DisplayLabels.For(Definition.Risk);

    /// <summary>The risk badge's color.</summary>
    public Tone RiskTone => Tones.For(Definition.Risk);

    /// <summary>What the risk tier means.</summary>
    public string RiskExplanation => DisplayLabels.Explain(Definition.Risk);

    /// <summary>How the change can be undone.</summary>
    public string UndoText => Definition.Actions.OfType<AppxAction>().FirstOrDefault() is { } removal
        ? "Windows cannot put a removed app back by itself. " + removal.ReinstallHint
        : "The current value is recorded first. Undo the change at any time from History.";

    /// <summary>The minimum dial level that selects this entry.</summary>
    public Level Level => Definition.Level;

    /// <summary>The catalog status (Draft / Verified / Deprecated).</summary>
    public TweakStatus Status => Definition.Status;

    /// <summary>The localized status label.</summary>
    public string StatusLabel => DisplayLabels.For(Definition.Status);

    /// <summary>What a change needs to take effect.</summary>
    public RestartRequirement Requires => Definition.Requires;

    /// <summary>True when applying needs a restart / sign-out / reboot.</summary>
    public bool RequiresRestart => Definition.Requires != RestartRequirement.None;

    /// <summary>The localized restart-requirement label.</summary>
    public string RestartLabel => DisplayLabels.For(Definition.Requires);

    /// <summary>The documented side effects.</summary>
    public IReadOnlyList<string> SideEffects => Definition.SideEffects;

    /// <summary>True when the entry has documented side effects.</summary>
    public bool HasSideEffects => Definition.SideEffects.Count > 0;

    /// <summary>Human-readable, one-line summaries of the entry's actions.</summary>
    public IReadOnlyList<string> ActionSummaries { get; }

    /// <summary>The source URLs as display strings.</summary>
    public IReadOnlyList<string> Sources { get; }

    /// <summary>True when the entry is still a Draft (not yet verified for release).</summary>
    public bool IsDraft => Definition.Status == TweakStatus.Draft;

    /// <summary>True once a scan has reported this entry's state on this PC.</summary>
    public bool HasState => State is not null;

    /// <summary>The localized scanned state (empty before a scan).</summary>
    public string StateLabel => State is { } state ? DisplayLabels.For(state) : string.Empty;

    /// <summary>The scanned state's badge color.</summary>
    public Tone StateTone => State is { } state ? Tones.For(state) : Tone.Neutral;

    /// <summary>True when the scan found this entry already in its desired state.</summary>
    public bool IsInPlace => State == ComplianceState.Compliant;

    /// <summary>True when the scan found this entry not yet applied.</summary>
    public bool IsDrift => State == ComplianceState.Drift;

    /// <summary>Spoken by screen readers for the list item.</summary>
    public override string ToString() => HasState
        ? string.Create(CultureInfo.CurrentCulture, $"{Title}, {RiskLabel}, {StateLabel}")
        : string.Create(CultureInfo.CurrentCulture, $"{Title}, {RiskLabel}");

    /// <summary>True when <paramref name="term"/> matches the id, title, description, rationale or a tag.</summary>
    public bool Matches(string term) => IdText.Contains(term, StringComparison.OrdinalIgnoreCase)
        || Title.Contains(term, StringComparison.OrdinalIgnoreCase)
        || Description.Contains(term, StringComparison.OrdinalIgnoreCase)
        || Rationale.Contains(term, StringComparison.OrdinalIgnoreCase)
        || Definition.Tags.Any(t => t.Contains(term, StringComparison.OrdinalIgnoreCase));
}
