// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OpenTheWindows.App.Controls;
using OpenTheWindows.App.Navigation;
using OpenTheWindows.App.Resources;
using OpenTheWindows.App.Services;
using OpenTheWindows.Core;
using OpenTheWindows.Core.Abstractions;
using OpenTheWindows.Core.Audit;
using OpenTheWindows.Core.Catalog;

namespace OpenTheWindows.App.ViewModels;

/// <summary>
/// The landing page: what this PC is (the pre-flight <see cref="DoctorViewModel"/>), a check of
/// its health and of every setting, the settings categories with what the check found, and the
/// audit score against each built-in security baseline. Checking and scoring read the machine,
/// so neither runs on its own: the user starts them, and they run off the UI thread.
/// </summary>
internal sealed partial class DashboardViewModel : ObservableObject, IPageViewModel
{
    private readonly IAuditCoordinator _audit;
    private readonly IApplyCoordinator _coordinator;
    private readonly ScanResults _scanResults;
    private readonly INavigationService _navigation;
    private readonly IReadOnlyList<TweakDefinition> _settings;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanRefresh))]
    [NotifyCanExecuteChangedFor(nameof(RefreshScoresCommand), nameof(CheckCommand))]
    private bool _isBusy;

    [ObservableProperty]
    private bool _hasChecked;

    [ObservableProperty]
    private string _checkStatus = "Nothing has been checked yet. Checking only reads this PC; it changes nothing.";

    [ObservableProperty]
    private IReadOnlyList<ChartSegment> _healthSegments = [];

    [ObservableProperty]
    private string _healthHeadline = string.Empty;

    [ObservableProperty]
    private string _healthSummary = string.Empty;

    [ObservableProperty]
    private string _auditStatus =
        "A baseline is a published checklist for a secure PC. Select “Score this machine” to see how many of its checks this PC passes.";

    /// <summary>
    /// Builds the dashboard over the doctor panel, the audit and scan coordinators, the settings
    /// this PC can have, the shared scan results and the navigation service.
    /// </summary>
    public DashboardViewModel(
        DoctorViewModel doctor, IAuditCoordinator audit, IApplyCoordinator coordinator, TweakCatalog catalog, OperatingSystemFacts facts,
        ScanResults scanResults, INavigationService navigation)
    {
        ArgumentNullException.ThrowIfNull(doctor);
        ArgumentNullException.ThrowIfNull(audit);
        ArgumentNullException.ThrowIfNull(coordinator);
        ArgumentNullException.ThrowIfNull(scanResults);
        ArgumentNullException.ThrowIfNull(navigation);
        Doctor = doctor;
        _audit = audit;
        _coordinator = coordinator;
        _scanResults = scanResults;
        _navigation = navigation;
        _settings = [.. CategoryPageViewModel.ListedEntries(catalog, facts)];
        Categories = [.. CategoryPages.DisplayOrder.Select(category => new CategoryTileViewModel(
            CategoryPages.PageFor(category), [.. _settings.Where(e => e.Category == category).Select(e => e.Id)]))];

        _scanResults.Changed += (_, _) => UpdateCategories();
        UpdateCategories();
    }

    /// <inheritdoc />
    public string Key => PageKeys.Dashboard;

    /// <inheritdoc />
    public string Title => Strings.Nav_Dashboard;

    /// <summary>The Windows version, edition and rights panel.</summary>
    public DoctorViewModel Doctor { get; }

    /// <summary>The settings categories, in display order.</summary>
    public IReadOnlyList<CategoryTileViewModel> Categories { get; }

    /// <summary>The health checks worth acting on, most serious first.</summary>
    public ObservableCollection<HealthCheckViewModel> Attention { get; } = [];

    /// <summary>Every other health check.</summary>
    public ObservableCollection<HealthCheckViewModel> OtherChecks { get; } = [];

    /// <summary>The machine's audit score against each built-in baseline.</summary>
    public ObservableCollection<BaselineScoreViewModel> BaselineScores { get; } = [];

    /// <summary>Whether a check or a score run can start (none is running).</summary>
    public bool CanRefresh => !IsBusy;

    /// <summary>Reads the health checks and every setting. User-initiated only.</summary>
    [RelayCommand(CanExecute = nameof(CanRefresh))]
    private async Task CheckAsync()
    {
        IsBusy = true;
        CheckStatus = "Checking this PC. This can take a minute…";
        try
        {
            ShowHealth(await _audit.HealthAsync().ConfigureAwait(true));
            _scanResults.Publish(await _coordinator.ScanAsync(_settings).ConfigureAwait(true));
            var tally = ComplianceTally.Of(_settings.Select(e => _scanResults.StateOf(e.Id)));
            CheckStatus = string.Create(CultureInfo.CurrentCulture,
                $"Checked {Quantity.Of(_settings.Count, "setting")}: {tally}. A setting that is not applied is a choice, not a fault.");
        }
        catch (Exception ex) when (UiFaults.IsReportable(ex))
        {
            CheckStatus = string.Create(CultureInfo.CurrentCulture, $"The check did not finish: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>Opens the page with the key <paramref name="pageKey"/>.</summary>
    [RelayCommand]
    private void OpenPage(string pageKey) => _navigation.NavigateTo(pageKey);

    /// <summary>Runs the baseline audits and refreshes the scores. User-initiated only.</summary>
    [RelayCommand(CanExecute = nameof(CanRefresh))]
    private async Task RefreshScoresAsync()
    {
        IsBusy = true;
        AuditStatus = "Scoring this PC against the built-in baselines…";
        try
        {
            BaselineScores.Clear();
            foreach (Baseline baseline in _audit.Baselines)
            {
                AuditReport report = await _audit.AuditAsync(baseline).ConfigureAwait(true);
                BaselineScores.Add(new BaselineScoreViewModel(baseline, report));
            }

            AuditStatus = BaselineScores.Count == 0
                ? "No baselines are available."
                : string.Create(CultureInfo.CurrentCulture, $"Scored against {Quantity.Of(BaselineScores.Count, "baseline")}. Important checks count for more.");
        }
        catch (Exception ex) when (UiFaults.IsReportable(ex))
        {
            AuditStatus = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void UpdateCategories()
    {
        foreach (CategoryTileViewModel tile in Categories)
        {
            tile.Update(_scanResults);
        }
    }

    private void ShowHealth(IReadOnlyList<HealthCheckResult> results)
    {
        List<HealthCheckViewModel> checks = [.. results.Select(r => new HealthCheckViewModel(r))];
        Attention.Clear();
        foreach (HealthCheckViewModel check in checks.Where(c => c.NeedsAttention).OrderByDescending(c => c.Status))
        {
            Attention.Add(check);
        }

        OtherChecks.Clear();
        foreach (HealthCheckViewModel check in checks.Where(c => !c.NeedsAttention).OrderBy(c => c.Status))
        {
            OtherChecks.Add(check);
        }

        int good = checks.Count(c => c.Status == HealthStatus.Pass);
        int look = checks.Count(c => c.Status == HealthStatus.Warn);
        int failed = checks.Count(c => c.Status == HealthStatus.Fail);
        int other = checks.Count - good - look - failed;
        HealthSegments =
        [
            new(good, Tone.Positive, DisplayLabels.For(HealthStatus.Pass)),
            new(look, Tone.Caution, DisplayLabels.For(HealthStatus.Warn)),
            new(failed, Tone.Critical, DisplayLabels.For(HealthStatus.Fail)),
            new(other, Tone.Neutral, DisplayLabels.For(HealthStatus.NotApplicable)),
        ];
        HealthHeadline = (failed, look) switch
        {
            (0, 0) => "This PC looks healthy",
            (0, _) => string.Create(CultureInfo.CurrentCulture, $"{Quantity.Of(look, "thing")} worth a look"),
            _ => string.Create(CultureInfo.CurrentCulture, $"{Quantity.Of(failed, "thing needs", "things need")} attention"),
        };
        HealthSummary = string.Create(CultureInfo.CurrentCulture,
            $"{good} good, {look} worth a look, {failed} {(failed == 1 ? "needs" : "need")} attention, {other} for information or not checked.");
        HasChecked = true;
    }
}
