using OpenTheWindows.App.Navigation;
using OpenTheWindows.App.Services;
using OpenTheWindows.App.Tests.Fakes;
using OpenTheWindows.App.ViewModels;
using OpenTheWindows.Core.Abstractions;
using OpenTheWindows.Core.Audit;
using OpenTheWindows.Core.Catalog;
using OpenTheWindows.Core.Engine;
using OpenTheWindows.Core.Model;
using OpenTheWindows.TestSupport.Fakes;

namespace OpenTheWindows.App.Tests.ViewModels;

/// <summary>
/// The shared category page: level dial selection (Verified, conflict-resolved), search,
/// the risk / baseline / not-applied filters, scan state badges and the detail selection. Driven against the real built-in catalog and a
/// fixed machine so the behavior is exercised end to end (no UI thread).
/// </summary>
public sealed class CategoryPageViewModelTests
{
    private static readonly TweakCatalog Catalog = CatalogLoader.LoadBuiltIn().Catalog!;
    private static readonly OperatingSystemFacts Facts = FakeOperatingSystemInfo.Windows11Pro24H2();
    private static readonly IReadOnlyList<Baseline> Baselines = BaselineLoader.LoadBuiltIn().Baselines;

    private static CategoryPageViewModel Build(Category category = Category.Privacy) => Build(category, new FakeApplyFlowLauncher());

    private static CategoryPageViewModel Build(Category category, IApplyFlowLauncher launcher) => Build(category, launcher, new AppSettings());

    private static CategoryPageViewModel Build(Category category, IApplyFlowLauncher launcher, AppSettings settings)
        => new(CategoryPages.PageFor(category), category, Catalog, Facts, Baselines, launcher, settings, new FakeApplyCoordinator(), new ScanResults());

    private static CategoryPageViewModel Build(FakeApplyCoordinator coordinator, ScanResults? scanResults = null, IApplyFlowLauncher? launcher = null)
        => new(CategoryPages.PageFor(Category.Privacy), Category.Privacy, Catalog, Facts, Baselines, launcher ?? new FakeApplyFlowLauncher(),
            new AppSettings(), coordinator, scanResults ?? new ScanResults());

    private static CategoryPageViewModel BuildAll()
        => new(ShellNavigation.Find(PageKeys.AllSettings), null, Catalog, Facts, Baselines, new FakeApplyFlowLauncher(), new AppSettings(), new FakeApplyCoordinator(), new ScanResults());

    // A scan of the page's first three entries: in place, not applied, managed.
    private static ScanReport ScanOf(CategoryPageViewModel page) => new(
        new DateTimeOffset(2026, 11, 7, 9, 0, 0, TimeSpan.Zero), Facts, "GUI scan",
        [
            new TweakObservation(page.AllItems[0].Id, ComplianceState.Compliant, RiskTier.Safe, []),
            new TweakObservation(page.AllItems[1].Id, ComplianceState.Drift, RiskTier.Safe, []),
            new TweakObservation(page.AllItems[2].Id, ComplianceState.Managed, RiskTier.Safe, []),
        ]);

    [Fact]
    public void Is_the_matching_page_with_applicable_entries()
    {
        CategoryPageViewModel page = Build(Category.Privacy);

        Assert.Equal(PageKeys.Privacy, page.Key);
        Assert.NotEmpty(page.AllItems);
        Assert.All(page.AllItems, item => Assert.NotEqual(TweakStatus.Deprecated, item.Status));
    }

    [Fact]
    public void Level_off_selects_nothing()
    {
        CategoryPageViewModel page = Build();

        Assert.Equal(Level.Off, page.Level);
        Assert.Empty(page.SelectedItems);
    }

    [Fact]
    public void The_level_dial_selects_entries_at_or_below_the_dial()
    {
        CategoryPageViewModel page = Build();

        page.Level = Level.Paranoid;

        Assert.NotEmpty(page.SelectedItems);
        Assert.All(page.SelectedItems, item =>
        {
            Assert.NotEqual(Level.Off, item.Level);
            Assert.True(item.Level <= Level.Paranoid);
            Assert.Equal(TweakStatus.Verified, item.Status);
        });
    }

    [Fact]
    public void The_level_dial_selects_what_the_named_profile_would()
    {
        CategoryPageViewModel page = Build();

        page.Level = Level.Strict;

        HashSet<TweakId> expected = [.. NamedProfile.Select(Catalog, Level.Strict, includeDraft: false)
            .Where(e => e.Category == Category.Privacy && e.AppliesTo.Matches(Facts))
            .Select(e => e.Id)];
        Assert.Equal(expected, [.. page.SelectedItems.Select(i => i.Id)]);
    }

    [Fact]
    public async Task Scan_badges_each_entry_and_summarizes_the_result()
    {
        FakeApplyCoordinator coordinator = new();
        CategoryPageViewModel page = Build(coordinator);
        coordinator.ScanToReturn = ScanOf(page);

        await page.ScanCommand.ExecuteAsync(null);

        Assert.Equal(page.AllItems.Count, coordinator.LastScanned!.Count);
        Assert.True(page.AllItems[0].IsInPlace);
        Assert.True(page.AllItems[1].IsDrift);
        Assert.Equal(ComplianceState.Managed, page.AllItems[2].State);
        Assert.False(page.AllItems[3].HasState);
        Assert.Equal(string.Empty, page.AllItems[3].StateLabel);
        Assert.Contains("1 in place, 1 not applied, 1 managed", page.ScanSummary, StringComparison.Ordinal);
        Assert.Contains(page.AllItems[1].StateLabel, page.AllItems[1].ToString(), StringComparison.Ordinal);
        Assert.True(page.CanScan);
    }

    [Fact]
    public async Task The_not_applied_filter_lists_only_drift_after_a_scan()
    {
        FakeApplyCoordinator coordinator = new();
        CategoryPageViewModel page = Build(coordinator);
        coordinator.ScanToReturn = ScanOf(page);
        await page.ScanCommand.ExecuteAsync(null);

        page.DriftOnly = true;

        Assert.Equal(page.AllItems[1], Assert.Single(page.Items));
        page.DriftOnly = false;
        Assert.Equal(page.AllItems.Count, page.Items.Count);
    }

    [Fact]
    public async Task A_scan_fault_is_reported_in_the_summary()
    {
        FakeApplyCoordinator coordinator = new() { ThrowOnScan = true };
        CategoryPageViewModel page = Build(coordinator);

        await page.ScanCommand.ExecuteAsync(null);

        Assert.Contains("scan failed", page.ScanSummary, StringComparison.Ordinal);
        Assert.False(page.IsScanning);
        Assert.All(page.AllItems, i => Assert.False(i.HasState));
    }

    [Fact]
    public async Task A_scan_from_another_page_badges_this_one()
    {
        FakeApplyCoordinator coordinator = new();
        ScanResults shared = new();
        CategoryPageViewModel first = Build(coordinator, shared);
        CategoryPageViewModel second = Build(coordinator, shared);
        coordinator.ScanToReturn = ScanOf(first);

        await first.ScanCommand.ExecuteAsync(null);
        Assert.True(second.HasScan);
        Assert.Equal(3, second.ScanSegments.Sum(s => s.Value));

        shared.Forget();
        Assert.False(second.HasScan);
        Assert.Empty(second.ScanSegments);
        Assert.Contains("Not checked yet", second.ScanSummary, StringComparison.Ordinal);
    }

    [Fact]
    public void Applying_reads_a_scanned_page_again_only_when_the_run_changed_something()
    {
        FakeApplyCoordinator coordinator = new();
        ScanResults shared = new();
        FakeApplyFlowLauncher launcher = new() { Runs = false };
        CategoryPageViewModel page = Build(coordinator, shared, launcher);
        shared.Publish(ScanOf(page));
        page.AllItems[1].IsSelected = true;

        page.ReviewAndApplyCommand.Execute(null);
        Assert.Null(coordinator.LastScanned);

        CategoryPageViewModel other = Build(coordinator, shared, new FakeApplyFlowLauncher { Runs = true });
        other.AllItems[1].IsSelected = true;
        other.ReviewAndApplyCommand.Execute(null);
        Assert.NotNull(coordinator.LastScanned);
    }

    [Fact]
    public void The_all_settings_page_lists_every_category_under_named_topics()
    {
        CategoryPageViewModel page = BuildAll();

        Assert.Equal(PageKeys.AllSettings, page.Key);
        Assert.Equal(CategoryPageViewModel.ListedEntries(Catalog, Facts).Count(), page.AllItems.Count);
        Assert.True(page.ShowBaselineFilter);
        Assert.Contains(page.AllItems, i => string.Equals(i.GroupTitle, "Privacy: Microsoft Edge", StringComparison.Ordinal));

        page.Level = Level.Basic;
        Assert.True(page.SelectedItems.Select(i => i.Definition.Category).Distinct().Count() > 1);
    }

    [Fact]
    public void Entries_of_one_topic_are_listed_together()
    {
        List<string> headings = [];
        foreach (TweakItemViewModel item in Build(Category.Security).AllItems)
        {
            if (headings.Count == 0 || !string.Equals(headings[^1], item.GroupTitle, StringComparison.Ordinal))
            {
                headings.Add(item.GroupTitle);
            }
        }

        Assert.Equal(headings.Distinct(StringComparer.Ordinal).Count(), headings.Count);
    }

    [Fact]
    public void Clear_filters_lists_the_whole_page_again()
    {
        CategoryPageViewModel page = Build();
        Assert.False(page.IsFiltered);
        page.SearchText = "no-entry-matches-this-zzz";
        page.RiskFilter = RiskTier.Safe;
        Assert.True(page.IsFiltered);
        Assert.Contains("Nothing matches", page.EmptyMessage, StringComparison.Ordinal);

        page.ClearFiltersCommand.Execute(null);

        Assert.False(page.IsFiltered);
        Assert.Equal(page.AllItems.Count, page.Items.Count);
    }

    [Fact]
    public void The_not_applied_filter_without_a_scan_says_to_scan_first()
    {
        CategoryPageViewModel page = Build();

        page.DriftOnly = true;

        Assert.Contains("needs a scan", page.EmptyMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void Higher_levels_are_cumulative()
    {
        CategoryPageViewModel page = Build();

        page.Level = Level.Balanced;
        HashSet<TweakId> balanced = [.. page.SelectedItems.Select(i => i.Id)];
        page.Level = Level.Strict;
        HashSet<TweakId> strict = [.. page.SelectedItems.Select(i => i.Id)];

        Assert.True(balanced.IsSubsetOf(strict));
    }

    [Fact]
    public void Every_applicable_entry_is_shown_regardless_of_verification_status()
    {
        CategoryPageViewModel page = Build();

        // No draft gating in the browse UI: the visible list is every applicable,
        // non-deprecated entry, verified or not.
        Assert.Equal(page.AllItems.Count, page.Items.Count);
        Assert.Contains(page.Items, i => i.Status == TweakStatus.Draft);
    }

    [Fact]
    public void A_section_lists_its_draft_entries_beside_the_verified_ones()
    {
        // Draft entries are listed (and badged), never hidden.
        CategoryPageViewModel page = Build(Category.Shell);

        Assert.NotEmpty(page.Items);
        Assert.False(page.IsEmpty);
        Assert.Equal(string.Empty, page.EmptyMessage);
    }

    [Fact]
    public void The_risk_filter_narrows_the_visible_list()
    {
        CategoryPageViewModel page = Build();

        page.RiskFilter = RiskTier.Safe;

        Assert.All(page.Items, item => Assert.Equal(RiskTier.Safe, item.Risk));
    }

    [Fact]
    public void Search_narrows_to_matching_entries_and_a_nonsense_term_empties_the_list()
    {
        CategoryPageViewModel page = Build();
        string idFragment = page.Items[0].IdText;

        page.SearchText = idFragment;
        Assert.NotEmpty(page.Items);
        Assert.All(page.Items, item => Assert.True(item.Matches(idFragment)));

        page.SearchText = "no-entry-matches-this-zzz";
        Assert.Empty(page.Items);
    }

    [Fact]
    public void Selection_persists_across_filtering()
    {
        CategoryPageViewModel page = Build();
        TweakItemViewModel item = page.AllItems[0];
        item.IsSelected = true;

        page.SearchText = "no-entry-matches-this-zzz";
        page.SearchText = string.Empty;

        Assert.True(item.IsSelected);
        Assert.Contains(item, page.SelectedItems);
    }

    [Fact]
    public void The_selection_summary_tracks_the_selected_count()
    {
        CategoryPageViewModel page = Build();

        page.AllItems[0].IsSelected = true;

        Assert.Contains("1", page.SelectionSummary, StringComparison.Ordinal);
    }

    [Fact]
    public void Review_and_apply_is_disabled_until_something_is_selected()
    {
        CategoryPageViewModel page = Build();

        Assert.False(page.ReviewAndApplyCommand.CanExecute(null));
        page.AllItems[0].IsSelected = true;
        Assert.True(page.ReviewAndApplyCommand.CanExecute(null));
    }

    [Fact]
    public void Review_and_apply_launches_the_flow_with_the_selected_entries()
    {
        FakeApplyFlowLauncher launcher = new();
        CategoryPageViewModel page = Build(Category.Privacy, launcher);
        page.AllItems[0].IsSelected = true;
        page.AllItems[1].IsSelected = true;

        page.ReviewAndApplyCommand.Execute(null);

        Assert.Equal(1, launcher.LaunchCount);
        Assert.Equal(2, launcher.LastEntries!.Count);
        Assert.Equal(Scope.Machine, launcher.LastOptions!.Scope);
        Assert.True(launcher.LastOptions.CreateRestorePoint);
    }

    [Fact]
    public void The_restore_point_setting_flows_into_the_apply_options()
    {
        FakeApplyFlowLauncher launcher = new();
        CategoryPageViewModel page = Build(Category.Privacy, launcher, new AppSettings { CreateRestorePoint = false });
        page.AllItems[0].IsSelected = true;

        page.ReviewAndApplyCommand.Execute(null);

        Assert.False(launcher.LastOptions!.CreateRestorePoint);
    }

    [Fact]
    public void Offers_the_five_levels_and_the_risk_filter_options()
    {
        CategoryPageViewModel page = Build();

        Assert.Equal(5, page.LevelOptions.Count);
        Assert.Equal(Level.Off, page.LevelOptions[0].Value);
        Assert.Equal(5, page.RiskFilterOptions.Count);
        Assert.Null(page.RiskFilterOptions[0].Value);
    }

    [Fact]
    public void The_baseline_filter_is_offered_only_on_the_security_page()
    {
        Assert.False(Build(Category.Privacy).ShowBaselineFilter);
        Assert.Empty(Build(Category.Privacy).BaselineFilterOptions);

        CategoryPageViewModel security = Build(Category.Security);
        Assert.True(security.ShowBaselineFilter);
        // "All baselines" plus one option per built-in baseline.
        Assert.Equal(Baselines.Count + 1, security.BaselineFilterOptions.Count);
        Assert.Null(security.BaselineFilterOptions[0].Value);
    }

    [Fact]
    public void The_baseline_filter_narrows_the_list_to_the_baseline_tweaks()
    {
        CategoryPageViewModel page = Build(Category.Security);
        Baseline baseline = Baselines.First(b => string.Equals(b.Id, "disa-stig-v2r7", StringComparison.Ordinal));
        HashSet<TweakId> baselineIds = [.. baseline.Rules.SelectMany(r => r.TweakIds)];

        page.BaselineFilter = baseline;

        Assert.NotEmpty(page.Items);
        Assert.All(page.Items, item => Assert.Contains(item.Id, baselineIds));
    }
}
