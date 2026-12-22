// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OpenTheWindows.App.Resources;
using OpenTheWindows.App.Services;
using OpenTheWindows.Core;
using OpenTheWindows.Core.Catalog;
using OpenTheWindows.Core.Engine;
using OpenTheWindows.Core.Journal;
using OpenTheWindows.Core.Model;

namespace OpenTheWindows.App.ViewModels;

/// <summary>
/// Drives the review-and-apply dialog: it previews the run (the what-if plan) off the UI
/// thread, asks the user to acknowledge Advanced entries and to type the id of every
/// Breaking one, applies the run on a background thread, and shows the per-entry outcome
/// with the restart requirement. An engine fault is surfaced as a failed run rather than
/// crashing the UI.
/// </summary>
internal sealed partial class ApplyFlowViewModel : ObservableObject
{
    private static readonly string[] StepTitles = ["Review", "Apply", "Result"];
    private static readonly IReadOnlyList<ApplyStep> StepsAtReview = StepsAt(1);
    private static readonly IReadOnlyList<ApplyStep> StepsAtApply = StepsAt(2);
    private static readonly IReadOnlyList<ApplyStep> StepsAtDone = StepsAt(3);

    private readonly IApplyCoordinator _coordinator;
    private readonly IDialogService _dialog;
    private IReadOnlyList<TweakDefinition> _entries = [];
    private Dictionary<TweakId, string> _titles = [];
    private ApplyOptions _options = new(false, true, false, true, true, "GUI", false);
    private IReadOnlyList<TweakId> _breakingIds = [];
    private IReadOnlyList<TweakId> _advancedIds = [];
    private bool _willApply;
    private bool _hasErrors;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanApply), nameof(Steps))]
    [NotifyCanExecuteChangedFor(nameof(ApplyCommand))]
    private ApplyFlowStage _stage = ApplyFlowStage.Planning;

    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    private bool _restartExplorer;

    [ObservableProperty]
    private bool _showDetails;

    [ObservableProperty]
    private bool _explorerRestartWouldBeNeeded;

    [ObservableProperty]
    private bool _explorerRestartAvailable;

    [ObservableProperty]
    private string _summary = string.Empty;

    [ObservableProperty]
    private string _restartRequirementLabel = string.Empty;

    /// <summary>Creates the flow over the apply coordinator, the dialog service and settings.</summary>
    public ApplyFlowViewModel(IApplyCoordinator coordinator, IDialogService dialog, AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(coordinator);
        ArgumentNullException.ThrowIfNull(dialog);
        ArgumentNullException.ThrowIfNull(settings);
        _coordinator = coordinator;
        _dialog = dialog;
        _restartExplorer = settings.RestartExplorerAutomatically;
    }

    /// <summary>True once the user started the run, whatever its outcome.</summary>
    public bool HasRun { get; private set; }

    /// <summary>The dialog's three steps, with the one being shown marked.</summary>
    public IReadOnlyList<ApplyStep> Steps
    {
        get => Stage switch
        {
            ApplyFlowStage.Planning or ApplyFlowStage.Preview => StepsAtReview,
            ApplyFlowStage.Applying => StepsAtApply,
            _ => StepsAtDone,
        };
    }

    /// <summary>The what-if plan rows, those that change something first.</summary>
    public ObservableCollection<ApplyPlanEntryViewModel> PlanEntries { get; } = [];

    /// <summary>The per-entry results after an apply.</summary>
    public ObservableCollection<ApplyOutcomeEntryViewModel> Outcomes { get; } = [];

    /// <summary>Whether the run can be applied (there is something to change and no plan errors).</summary>
    public bool CanApply => Stage == ApplyFlowStage.Preview && _willApply && !_hasErrors;

    /// <summary>
    /// Builds the plan for a selection on a background thread and shows the preview. Never
    /// throws: a fault while reading the machine lands the flow in the Failed stage.
    /// </summary>
    public async Task StartAsync(string title, IReadOnlyList<TweakDefinition> entries, ApplyOptions options)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(options);
        Title = title;
        _entries = entries;
        _titles = entries.ToDictionary(e => e.Id, e => e.Title);
        _options = options;
        Summary = "Reading this PC's current settings…";
        Stage = ApplyFlowStage.Planning;

        // A profile that asks for an Explorer restart pre-ticks it; the user can still untick it.
        RestartExplorer |= options.RestartExplorer;

        try
        {
            ShowPlan(await _coordinator.PreviewAsync(entries, options).ConfigureAwait(true));
        }
        catch (Exception ex) when (UiFaults.IsReportable(ex))
        {
            _willApply = false;
            _hasErrors = true;
            Summary = ex.Message;
            Stage = ApplyFlowStage.Failed;
        }
    }

    private void ShowPlan(PlanResult plan)
    {
        PlanEntries.Clear();
        foreach (ApplyPlanEntryViewModel entry in plan.Entries
            .Select(e => new ApplyPlanEntryViewModel(e, TitleOf(e.Id)))
            .OrderByDescending(e => e.WillApply))
        {
            PlanEntries.Add(entry);
        }

        _willApply = plan.WillApply.Any();
        _hasErrors = plan.HasErrors;
        List<PlannedEntry> changing = [.. plan.Entries.Where(e => e.Disposition is PlanDisposition.Apply or PlanDisposition.ManagedBreakGlass)];
        _breakingIds = [.. changing.Where(e => e.Risk >= RiskTier.Breaking).Select(e => e.Id)];
        _advancedIds = [.. changing.Where(e => e.Risk == RiskTier.Advanced).Select(e => e.Id)];
        ExplorerRestartWouldBeNeeded = plan.Requires == RestartRequirement.ExplorerRestart;
        Summary = plan.HasErrors
            ? string.Join(" ", plan.Errors)
            : DescribePlan(changing.Count, plan);
        Stage = ApplyFlowStage.Preview;
    }

    [RelayCommand(CanExecute = nameof(CanApply))]
    private async Task ApplyAsync()
    {
        if (!Acknowledged())
        {
            return;
        }

        HasRun = true;
        ExplorerRestartWouldBeNeeded = false;
        Summary = "Applying the changes and checking each one. Leave this window open…";
        Stage = ApplyFlowStage.Applying;
        try
        {
            ApplyOptions options = _options with { RestartExplorer = RestartExplorer };
            ApplyResult result = await _coordinator.ApplyAsync(_entries, options).ConfigureAwait(true);
            ShowResult(result);
        }
        catch (Exception ex) when (UiFaults.IsReportable(ex))
        {
            Summary = ex.Message;
            Stage = ApplyFlowStage.Failed;
        }
    }

    // Advanced entries are acknowledged once, together; every Breaking entry needs its id typed.
    private bool Acknowledged()
    {
        if (_advancedIds.Count > 0)
        {
            string message = string.Create(CultureInfo.CurrentCulture,
                $"This run includes {Quantity.Of(_advancedIds.Count, "Advanced change")} that can affect how Windows or your apps behave:{Environment.NewLine}{Environment.NewLine}{string.Join(Environment.NewLine, _advancedIds.Select(TitleOf))}{Environment.NewLine}{Environment.NewLine}Each is recorded. History can undo all of them except removed apps. Continue?");
            if (!_dialog.Confirm(Title, message))
            {
                return false;
            }
        }

        foreach (TweakId id in _breakingIds)
        {
            string message = string.Create(CultureInfo.CurrentCulture,
                $"“{TitleOf(id)}” is a Breaking change: it is known to break something important for some people.{SideEffectsOf(id)}");
            if (!_dialog.ConfirmTyped(Title, message, id.Value))
            {
                return false;
            }
        }

        return true;
    }

    [RelayCommand]
    private async Task RestartExplorerNowAsync()
    {
        await _coordinator.RestartExplorerAsync().ConfigureAwait(true);
        ExplorerRestartAvailable = false;
    }

    private void ShowResult(ApplyResult result)
    {
        Outcomes.Clear();
        string[] refusals = [.. result.Plan.Errors, .. result.Preflight.Blocking.Select(DisplayLabels.Explain)];
        if (refusals.Length > 0)
        {
            Summary = "Nothing was changed. " + string.Join(" ", refusals);
            Stage = ApplyFlowStage.Failed;
            return;
        }

        foreach (EntryOutcome outcome in result.Entries)
        {
            Outcomes.Add(new ApplyOutcomeEntryViewModel(outcome, TitleOf(outcome.Id)));
        }

        int applied = result.Entries.Count(e => e.Result == ApplyState.Applied);
        RestartRequirementLabel = result.Requires == RestartRequirement.None
            ? "No restart is needed."
            : string.Create(CultureInfo.CurrentCulture, $"To finish: {DisplayLabels.For(result.Requires)}.");
        ExplorerRestartAvailable = result.State == RunState.Completed
            && result.Requires == RestartRequirement.ExplorerRestart
            && !RestartExplorer;
        Summary = result.State switch
        {
            RunState.Completed when applied == 0 => "Nothing was changed. The results below say why.",
            RunState.Completed => string.Create(CultureInfo.CurrentCulture, $"Applied {Quantity.Of(applied, "change")}. To undo, open History."),
            RunState.RolledBack => "Something failed, so the changes this run made were put back. The results below say what happened.",
            _ => "The run failed. The results below say what happened.",
        };
        Stage = result.State == RunState.Completed ? ApplyFlowStage.Completed : ApplyFlowStage.Failed;
    }

    private string TitleOf(TweakId id) => _titles.GetValueOrDefault(id, id.Value);

    // The entry's own warnings as a list under the message, or nothing when it has none.
    private string SideEffectsOf(TweakId id) => string.Concat(_entries
        .Where(e => e.Id == id)
        .SelectMany(e => e.SideEffects)
        .Select(effect => $"{Environment.NewLine}{Environment.NewLine}• {effect}"));

    private static string DescribePlan(int changing, PlanResult plan)
    {
        int alreadySet = plan.Entries.Count(e => e.Disposition == PlanDisposition.AlreadyCompliant);
        int leftAlone = plan.Entries.Count - changing - alreadySet;
        List<string> parts = [changing == 0 ? "Nothing to change." : string.Create(CultureInfo.CurrentCulture, $"{Quantity.Of(changing, "setting")} will change.")];
        if (alreadySet > 0)
        {
            parts.Add(string.Create(CultureInfo.CurrentCulture, $"{Quantity.Of(alreadySet, "is", "are")} already set."));
        }

        if (leftAlone > 0)
        {
            parts.Add(string.Create(CultureInfo.CurrentCulture, $"{leftAlone} will be left alone, for the reason shown."));
        }

        return string.Join(" ", parts);
    }

    private static ApplyStep[] StepsAt(int current)
        => [.. StepTitles.Select((title, index) => new ApplyStep(index + 1, title, index + 1 == current, index + 1 < current))];
}
