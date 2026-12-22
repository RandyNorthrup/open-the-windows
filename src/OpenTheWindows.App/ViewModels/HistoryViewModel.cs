// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OpenTheWindows.App.Navigation;
using OpenTheWindows.App.Resources;
using OpenTheWindows.App.Services;
using OpenTheWindows.Core;
using OpenTheWindows.Core.Catalog;
using OpenTheWindows.Core.Engine;
using OpenTheWindows.Core.Journal;

namespace OpenTheWindows.App.ViewModels;

/// <summary>
/// The History page: the prior runs (newest first), the entries of the selected run, and
/// revert — of a whole run, of one entry, or of everything the product ever changed. A
/// revert replays the captured prior state; the engine skips what an earlier revert
/// already undid and refuses when a later run changed the same settings. Runs load when
/// the page is shown, so nothing reads the journal until the user opens it.
/// </summary>
internal sealed partial class HistoryViewModel : ObservableObject, IPageViewModel, IActivatable
{
    private readonly IApplyCoordinator _coordinator;
    private readonly IDialogService _dialog;
    private readonly TweakCatalog _catalog;
    private readonly ScanResults _scanResults;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedRun))]
    private HistoryRunViewModel? _selectedRun;

    [ObservableProperty]
    private HistoryEntryViewModel? _selectedEntry;

    [ObservableProperty]
    private string _status = string.Empty;

    [ObservableProperty]
    private string? _detailStatus;

    [ObservableProperty]
    private bool _isBusy;

    /// <summary>
    /// Creates the page over the apply coordinator, the dialog service, the catalog that titles
    /// the entries, and the shared scan results, which a revert makes out of date.
    /// </summary>
    public HistoryViewModel(IApplyCoordinator coordinator, IDialogService dialog, TweakCatalog catalog, ScanResults scanResults)
    {
        ArgumentNullException.ThrowIfNull(coordinator);
        ArgumentNullException.ThrowIfNull(dialog);
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(scanResults);
        _coordinator = coordinator;
        _dialog = dialog;
        _catalog = catalog;
        _scanResults = scanResults;
    }

    /// <inheritdoc />
    public string Key => PageKeys.History;

    /// <inheritdoc />
    public string Title => Strings.Nav_History;

    /// <summary>The prior runs, newest first.</summary>
    public ObservableCollection<HistoryRunViewModel> Runs { get; } = [];

    /// <summary>The entries of the selected run (loaded when a run is selected).</summary>
    public ObservableCollection<HistoryEntryViewModel> Entries { get; } = [];

    /// <summary>Whether a run is selected.</summary>
    public bool HasSelectedRun => SelectedRun is not null;

    /// <summary>Whether there are no runs to show.</summary>
    public bool IsEmpty => Runs.Count == 0;

    /// <summary>Whether the selected run can be reverted right now.</summary>
    public bool CanRevert => SelectedRun?.CanRevert == true && !IsBusy;

    /// <summary>Whether the selected entry of the selected run can be reverted on its own right now.</summary>
    public bool CanRevertEntry => CanRevert && SelectedEntry?.CanRevert == true;

    /// <summary>Whether there is any run that Undo everything could revert.</summary>
    public bool CanUndoEverything => !IsBusy && Runs.Any(r => r.CanRevert);

    /// <inheritdoc />
    public void OnActivated() => Refresh();

    /// <summary>Reloads the run list from the journal.</summary>
    [RelayCommand]
    private void Refresh()
    {
        Runs.Clear();
        Entries.Clear();
        try
        {
            IReadOnlyList<JournalSummary> history = _coordinator.History();
            HashSet<Guid> reverted = [.. history
                .Where(s => s.RevertOf is not null && s.Result == RunState.Completed)
                .Select(s => s.RevertOf!.Value)];
            foreach (JournalSummary summary in history)
            {
                Runs.Add(new HistoryRunViewModel(summary, _catalog, reverted.Contains(summary.RunId)));
            }

            Status = Runs.Count == 0
                ? "No runs yet."
                : string.Create(CultureInfo.CurrentCulture, $"{Quantity.Of(Runs.Count, "run")}. Undoing a run puts back the values it replaced.");
        }
        catch (Exception ex) when (UiFaults.IsReportable(ex))
        {
            Status = string.Create(CultureInfo.CurrentCulture, $"Could not read the history: {ex.Message}");
        }

        OnPropertyChanged(nameof(IsEmpty));
        NotifyRevertState();
    }

    /// <summary>Loads the selected run's entries from its journal (a newer selection supersedes a load in flight).</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task LoadDetailsAsync(HistoryRunViewModel? run)
    {
        Entries.Clear();
        DetailStatus = null;
        if (run is null)
        {
            return;
        }

        try
        {
            JournalRecord record = await _coordinator.LoadRunAsync(run.RunId).ConfigureAwait(true);
            if (!ReferenceEquals(run, SelectedRun))
            {
                return;
            }

            foreach (JournalEntry entry in record.Entries)
            {
                Entries.Add(new HistoryEntryViewModel(entry, _catalog, run.IsRevert));
            }

            DetailStatus = record.Entries.Count == 0 ? "This run changed nothing." : null;
        }
        catch (Exception ex) when (UiFaults.IsReportable(ex))
        {
            DetailStatus = string.Create(CultureInfo.CurrentCulture, $"Could not read this run's journal: {ex.Message}");
        }
    }

    [RelayCommand(CanExecute = nameof(CanRevert))]
    private async Task RevertAsync()
    {
        if (SelectedRun is not { } run || !_dialog.Confirm(Title,
            string.Create(CultureInfo.CurrentCulture, $"Undo “{run.Title}” from {run.StartedAtLabel}? This puts back the values it changed ({run.EntryCountLabel}).")))
        {
            return;
        }

        await RevertCoreAsync(run.RunId, null).ConfigureAwait(true);
    }

    [RelayCommand(CanExecute = nameof(CanRevertEntry))]
    private async Task RevertEntryAsync()
    {
        if (SelectedRun is not { } run || SelectedEntry is not { } entry || !_dialog.Confirm(Title,
            string.Create(CultureInfo.CurrentCulture, $"Undo only “{entry.Title}” from the run of {run.StartedAtLabel}? The rest of that run stays applied.")))
        {
            return;
        }

        await RevertCoreAsync(run.RunId, [entry.Id]).ConfigureAwait(true);
    }

    [RelayCommand(CanExecute = nameof(CanUndoEverything))]
    private async Task UndoEverythingAsync()
    {
        if (!_dialog.Confirm(Title,
            "Undo everything Open the Windows has changed on this PC? Every run that is not undone yet is undone, newest first. Each undo is recorded, so it shows here afterwards."))
        {
            return;
        }

        IsBusy = true;
        try
        {
            IReadOnlyList<(JournalSummary Run, RevertResult Result)> results =
                await _coordinator.RevertEverythingAsync(new RevertOptions(false, true)).ConfigureAwait(true);
            _dialog.ShowMessage(Title, DescribeEverything(results));
        }
        catch (Exception ex) when (UiFaults.IsReportable(ex))
        {
            _dialog.ShowMessage(Title, ex.Message);
        }
        finally
        {
            IsBusy = false;
        }

        _scanResults.Forget();
        Refresh();
    }

    private async Task RevertCoreAsync(Guid runId, IReadOnlyCollection<string>? entryIds)
    {
        IsBusy = true;
        try
        {
            RevertResult result = await _coordinator.RevertAsync(runId, new RevertOptions(false, true, EntryIds: entryIds)).ConfigureAwait(true);
            _dialog.ShowMessage(Title, Describe(result));
        }
        catch (Exception ex) when (UiFaults.IsReportable(ex))
        {
            _dialog.ShowMessage(Title, ex.Message);
        }
        finally
        {
            IsBusy = false;
        }

        _scanResults.Forget();
        Refresh();
    }

    private static string DescribeEverything(IReadOnlyList<(JournalSummary Run, RevertResult Result)> results)
    {
        if (results.Count == 0)
        {
            return "There was nothing left to undo.";
        }

        int clean = results.Count(r => r.Result.State == RunState.Completed);
        string summary = string.Create(CultureInfo.CurrentCulture, $"Undid {clean} of {Quantity.Of(results.Count, "run")}.");
        return clean == results.Count ? summary : summary + " Select a run to see which settings were not put back.";
    }

    private static string Describe(RevertResult result)
    {
        if (result.AlreadyReverted)
        {
            return "That was already undone, so nothing was changed.";
        }

        if (result.State == RunState.Completed)
        {
            return "Done. The earlier values are back.";
        }

        // A run can be put back in part: some settings restored, others not (a removed app, a failed write).
        string? reason = result.Entries.Where(e => e.Result != ApplyState.Applied).Select(e => e.Note).FirstOrDefault(n => !string.IsNullOrEmpty(n));
        if (reason is null)
        {
            return "Not everything could be put back. Select the new run in the list to see what happened.";
        }

        int undone = result.Entries.Count(e => e.Result == ApplyState.Applied);
        return undone == 0
            ? string.Create(CultureInfo.CurrentCulture, $"Nothing was undone: {reason}")
            : string.Create(CultureInfo.CurrentCulture, $"Undid {undone} of {Quantity.Of(result.Entries.Count, "setting")}. The rest could not be put back: {reason}");
    }

    partial void OnSelectedRunChanged(HistoryRunViewModel? value)
    {
        SelectedEntry = null;
        NotifyRevertState();
        LoadDetailsCommand.Execute(value);
    }

    partial void OnSelectedEntryChanged(HistoryEntryViewModel? value) => NotifyRevertState();

    partial void OnIsBusyChanged(bool value) => NotifyRevertState();

    private void NotifyRevertState()
    {
        OnPropertyChanged(nameof(CanRevert));
        OnPropertyChanged(nameof(CanRevertEntry));
        OnPropertyChanged(nameof(CanUndoEverything));
        RevertCommand.NotifyCanExecuteChanged();
        RevertEntryCommand.NotifyCanExecuteChanged();
        UndoEverythingCommand.NotifyCanExecuteChanged();
    }
}
