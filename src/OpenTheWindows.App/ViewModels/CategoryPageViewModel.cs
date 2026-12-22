// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OpenTheWindows.App.Controls;
using OpenTheWindows.App.Navigation;
using OpenTheWindows.App.Resources;
using OpenTheWindows.App.Services;
using OpenTheWindows.Core.Abstractions;
using OpenTheWindows.Core.Audit;
using OpenTheWindows.Core.Catalog;
using OpenTheWindows.Core.Engine;
using OpenTheWindows.Core.Model;

namespace OpenTheWindows.App.ViewModels;

/// <summary>
/// The page that lists settings: one per category, and one with every category. Entries are
/// grouped by topic. A level dial pre-selects the Verified entries a named profile at
/// that level would apply (conflicting variants settled the same way); the user then
/// toggles individual entries, Drafts included. Scan reads what this PC already has and
/// badges each entry (a scan from any page counts); search and the risk / baseline /
/// not-applied filters narrow the visible list without changing the selection. The selected
/// row drives the detail pane.
/// </summary>
internal sealed partial class CategoryPageViewModel : ObservableObject, IPageViewModel
{
    private const string NotScanned = "Not checked yet. Select “Scan” to see which of these this PC already has.";

    private readonly NavigationItem _page;
    private readonly Category? _category;
    private readonly TweakCatalog _catalog;
    private readonly IApplyFlowLauncher _applyFlow;
    private readonly AppSettings _settings;
    private readonly IApplyCoordinator _coordinator;
    private readonly ScanResults _scanResults;
    private bool _updatingSelection;
    private HashSet<TweakId> _baselineTweakIds = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LevelDescription))]
    private Level _level = Level.Off;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private RiskTier? _riskFilter;

    [ObservableProperty]
    private Baseline? _baselineFilter;

    [ObservableProperty]
    private TweakItemViewModel? _selectedItem;

    [ObservableProperty]
    private string _selectionSummary = string.Empty;

    [ObservableProperty]
    private string _emptyMessage = string.Empty;

    [ObservableProperty]
    private bool _driftOnly;

    [ObservableProperty]
    private bool _isScanning;

    [ObservableProperty]
    private string _scanSummary = NotScanned;

    [ObservableProperty]
    private IReadOnlyList<ChartSegment> _scanSegments = [];

    /// <summary>
    /// Builds the page <paramref name="page"/> over the catalog, machine facts, the baselines, the
    /// apply launcher, settings, the scan coordinator and the shared scan results.
    /// <paramref name="category"/> is the category it lists, or <see langword="null"/> for all.
    /// </summary>
    public CategoryPageViewModel(
        NavigationItem page, Category? category, TweakCatalog catalog, OperatingSystemFacts facts, IReadOnlyList<Baseline> baselines, IApplyFlowLauncher applyFlow,
        AppSettings settings, IApplyCoordinator coordinator, ScanResults scanResults)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(baselines);
        ArgumentNullException.ThrowIfNull(applyFlow);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(coordinator);
        ArgumentNullException.ThrowIfNull(scanResults);
        _page = page;
        _category = category;
        _catalog = catalog;
        _applyFlow = applyFlow;
        _settings = settings;
        _coordinator = coordinator;
        _scanResults = scanResults;

        AllItems = [.. ListedEntries(catalog, facts)
            .Where(e => category is null || e.Category == category)
            .OrderBy(SettingTopics.OrderOf)
            .Select(e => new TweakItemViewModel(e, GroupTitle(e)))];
        foreach (TweakItemViewModel item in AllItems)
        {
            item.PropertyChanged += OnItemPropertyChanged;
        }

        RiskFilterOptions =
        [
            new LabeledOption(null, Strings.Filter_AllRisks),
            new LabeledOption(RiskTier.Safe, DisplayLabels.For(RiskTier.Safe)),
            new LabeledOption(RiskTier.Caution, DisplayLabels.For(RiskTier.Caution)),
            new LabeledOption(RiskTier.Advanced, DisplayLabels.For(RiskTier.Advanced)),
            new LabeledOption(RiskTier.Breaking, DisplayLabels.For(RiskTier.Breaking)),
        ];

        // Baselines map almost entirely to security controls, so the baseline filter is
        // offered on the Security and All settings pages; the others get no options and hide it.
        BaselineFilterOptions = category is null or Category.Security
            ? [new LabeledOption(null, Strings.Filter_AllBaselines), .. baselines.Select(b => new LabeledOption(b, b.Title))]
            : [];

        Items = [];
        RebuildItems();
        UpdateSelectionSummary();
        _scanResults.Changed += (_, _) => ShowScanResults();
        ShowScanResults();
    }

    /// <summary>The entries the settings pages list: everything that applies to this machine and is not deprecated.</summary>
    public static IEnumerable<TweakDefinition> ListedEntries(TweakCatalog catalog, OperatingSystemFacts facts)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        return catalog.ApplicableTo(facts).Where(e => e.Status != TweakStatus.Deprecated);
    }

    /// <inheritdoc />
    public string Key => _page.Key;

    /// <inheritdoc />
    public string Title => _page.Title;

    /// <summary>The entries visible after search and filters (selection persists across filtering).</summary>
    public ObservableCollection<TweakItemViewModel> Items { get; }

    /// <summary>Every applicable entry in the category, regardless of the current filter.</summary>
    public IReadOnlyList<TweakItemViewModel> AllItems { get; }

    /// <summary>True when no entries are visible after the current search and filters (drives the empty-state hint).</summary>
    public bool IsEmpty => Items.Count == 0;

    /// <summary>The level dial options.</summary>
    public IReadOnlyList<LevelOption> LevelOptions { get; } = LevelOption.All;

    /// <summary>What the chosen level means.</summary>
    public string LevelDescription => DisplayLabels.Explain(Level);

    /// <summary>The risk-filter options (including "all").</summary>
    public IReadOnlyList<LabeledOption> RiskFilterOptions { get; }

    /// <summary>The baseline-filter options (an "all" entry plus each baseline); empty on pages without security controls.</summary>
    public IReadOnlyList<LabeledOption> BaselineFilterOptions { get; }

    /// <summary>Whether the baseline filter is offered on this page.</summary>
    public bool ShowBaselineFilter => BaselineFilterOptions.Count > 0;

    /// <summary>True when a search or filter is hiding entries.</summary>
    public bool IsFiltered => SearchText.Trim().Length > 0 || RiskFilter is not null || BaselineFilter is not null || DriftOnly;

    /// <summary>True once this page's entries were scanned, here or from another page.</summary>
    public bool HasScan => AllItems.Any(i => i.HasState);

    /// <summary>The entries currently selected for apply.</summary>
    public IReadOnlyList<TweakItemViewModel> SelectedItems => [.. AllItems.Where(i => i.IsSelected)];

    /// <summary>Whether a scan can start (none is running).</summary>
    public bool CanScan => !IsScanning;

    /// <summary>True when at least one entry is selected.</summary>
    public bool HasSelection => AllItems.Any(i => i.IsSelected);

    /// <summary>Opens the review-and-apply dialog for the selected entries.</summary>
    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void ReviewAndApply()
    {
        IReadOnlyList<TweakDefinition> entries = [.. SelectedItems.Select(i => i.Definition)];
        if (entries.Count == 0)
        {
            return;
        }

        bool changed = GuiApply.Launch(
            _applyFlow, Title, entries, RunTitles.SettingsPagePrefix + Title, Scope.Machine, _settings.CreateRestorePoint);
        if (changed && HasScan)
        {
            // The badges described the PC before this run, so read it again.
            ScanCommand.Execute(null);
        }
    }

    /// <summary>Clears the search and every filter, so the whole page is listed again.</summary>
    [RelayCommand]
    private void ClearFilters()
    {
        SearchText = string.Empty;
        RiskFilter = null;
        BaselineFilter = null;
        DriftOnly = false;
    }

    /// <summary>Reads, without changing anything, which entries on this page are already in place on this PC.</summary>
    [RelayCommand(CanExecute = nameof(CanScan))]
    private async Task ScanAsync()
    {
        IsScanning = true;
        ScanSummary = "Scanning…";
        try
        {
            _scanResults.Publish(await _coordinator.ScanAsync([.. AllItems.Select(i => i.Definition)]).ConfigureAwait(true));
        }
        catch (Exception ex) when (UiFaults.IsReportable(ex))
        {
            ScanSummary = string.Create(CultureInfo.CurrentCulture, $"The scan failed: {ex.Message}");
        }
        finally
        {
            IsScanning = false;
        }
    }

    private void ShowScanResults()
    {
        foreach (TweakItemViewModel item in AllItems)
        {
            item.State = _scanResults.StateOf(item.Id);
        }

        OnPropertyChanged(nameof(HasScan));
        if (HasScan && _scanResults.LastScan is { } at)
        {
            var tally = ComplianceTally.Of(AllItems.Select(i => i.State));
            ScanSegments = tally.Segments;
            ScanSummary = string.Create(CultureInfo.CurrentCulture, $"{tally} (checked at {at.LocalDateTime:t}).");
        }
        else
        {
            ScanSegments = [];
            ScanSummary = NotScanned;
        }

        if (DriftOnly)
        {
            RebuildItems();
        }
    }

    // Topics repeat across categories, so the page with every category names both.
    private string GroupTitle(TweakDefinition entry) => _category is null
        ? $"{CategoryPages.PageFor(entry.Category).Title}: {SettingTopics.TitleOf(entry)}"
        : SettingTopics.TitleOf(entry);

    partial void OnIsScanningChanged(bool value)
    {
        OnPropertyChanged(nameof(CanScan));
        ScanCommand.NotifyCanExecuteChanged();
    }

    partial void OnDriftOnlyChanged(bool value) => RebuildItems();

    partial void OnLevelChanged(Level value) => ApplyLevelSelection();

    partial void OnSearchTextChanged(string value) => RebuildItems();

    partial void OnRiskFilterChanged(RiskTier? value) => RebuildItems();

    partial void OnBaselineFilterChanged(Baseline? value)
    {
        _baselineTweakIds = value is null ? [] : [.. value.Rules.SelectMany(r => r.TweakIds)];
        RebuildItems();
    }

    private void ApplyLevelSelection()
    {
        // The dial selects what the named profile at this level would (Verified entries only,
        // mutually exclusive variants settled), so a dial selection always plans cleanly.
        // Draft entries stay listed and can still be ticked by hand.
        HashSet<TweakId> selectedIds = [.. NamedProfile.Select(_catalog, Level, includeDraft: false)
            .Where(e => _category is null || e.Category == _category)
            .Select(e => e.Id)];
        _updatingSelection = true;
        try
        {
            foreach (TweakItemViewModel item in AllItems)
            {
                item.IsSelected = selectedIds.Contains(item.Id);
            }
        }
        finally
        {
            _updatingSelection = false;
        }

        UpdateSelectionSummary();
    }

    private void RebuildItems()
    {
        string term = SearchText.Trim();
        Items.Clear();
        foreach (TweakItemViewModel item in AllItems)
        {
            if (RiskFilter is RiskTier risk && item.Risk != risk)
            {
                continue;
            }

            if (BaselineFilter is not null && !_baselineTweakIds.Contains(item.Id))
            {
                continue;
            }

            if (DriftOnly && !item.IsDrift)
            {
                continue;
            }

            if (term.Length > 0 && !item.Matches(term))
            {
                continue;
            }

            Items.Add(item);
        }

        UpdateEmptyState();
    }

    // The message shown in place of the list when nothing is visible, so an empty
    // section explains itself instead of looking broken.
    private void UpdateEmptyState()
    {
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(IsFiltered));
        if (Items.Count > 0)
        {
            EmptyMessage = string.Empty;
        }
        else if (AllItems.Count == 0)
        {
            EmptyMessage = "No settings in this section apply to this edition of Windows.";
        }
        else
        {
            EmptyMessage = DriftOnly && !HasScan
                ? "“Show only not applied” needs a scan. Select “Scan” first."
                : "Nothing matches the current search and filters.";
        }
    }

    private void OnItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (!_updatingSelection && string.Equals(e.PropertyName, nameof(TweakItemViewModel.IsSelected), StringComparison.Ordinal))
        {
            UpdateSelectionSummary();
        }
    }

    private void UpdateSelectionSummary()
    {
        SelectionSummary = DisplayLabels.SelectedCount(AllItems.Count(i => i.IsSelected), AllItems.Count);
        OnPropertyChanged(nameof(HasSelection));
        ReviewAndApplyCommand.NotifyCanExecuteChanged();
    }
}
