// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using OpenTheWindows.App.Navigation;
using OpenTheWindows.App.Services;
using OpenTheWindows.App.Tests.Fakes;
using OpenTheWindows.App.ViewModels;
using OpenTheWindows.Core.Abstractions;
using OpenTheWindows.Core.Audit;
using OpenTheWindows.Core.Catalog;
using OpenTheWindows.Core.Diagnostics;
using OpenTheWindows.Core.Engine;
using OpenTheWindows.Core.Model;
using OpenTheWindows.TestSupport.Fakes;

namespace OpenTheWindows.App.Tests.ViewModels;

/// <summary>Dashboard composition and on-demand baseline scoring, with fakes (no UI thread, no OS).</summary>
public sealed class DashboardViewModelTests
{
    private static readonly TweakCatalog Catalog = CatalogLoader.LoadBuiltIn().Catalog!;
    private static readonly OperatingSystemFacts Facts = FakeOperatingSystemInfo.Windows11Pro24H2();

    private readonly FakeApplyCoordinator _coordinator = new();
    private readonly FakeNavigationService _navigation = new();
    private readonly ScanResults _scanResults = new();

    private static DoctorViewModel Doctor()
        => new(new DoctorService(new FakeOperatingSystemInfo(Facts), new FakeElevationContext(isElevated: true, processUserName: "tester")));

    private DashboardViewModel Build(IAuditCoordinator? audit = null)
        => new(Doctor(), audit ?? new FakeAuditCoordinator(), _coordinator, Catalog, Facts, _scanResults, _navigation);

    private static HealthCheckResult Check(string id, HealthStatus status) => new(id, id, status, "detail", null);

    private static Baseline Baseline(string id)
        => new(null, 1, id, id + " title",
            [new BaselineRule("R", "title", BaselineSeverity.CatI, [], new BaselineCheck("boot.secure-boot"), [new Uri("https://example.test/x")])]);

    private static AuditReport Report(string id, int score)
    {
        var os = new OperatingSystemFacts("Windows 11 Pro", "Professional", "24H2", 26100, 4351, "x64", "Client");
        AuditRuleResult[] results = [new("R", "title", BaselineSeverity.CatI, score == 100 ? AuditOutcome.Pass : AuditOutcome.Fail, [], "evidence")];
        return new AuditReport(id, id + " title", DateTimeOffset.UnixEpoch, os, score, AuditSummary.From(results), results);
    }

    [Fact]
    public void Is_the_dashboard_page_and_exposes_the_health_panel()
    {
        DashboardViewModel dashboard = Build();

        Assert.Equal(PageKeys.Dashboard, dashboard.Key);
        Assert.NotNull(dashboard.Doctor);
        Assert.False(string.IsNullOrEmpty(dashboard.Title));
    }

    [Fact]
    public void Scoring_does_not_run_until_the_user_asks()
    {
        var audit = new FakeAuditCoordinator
        {
            Baselines = [Baseline("a")],
            OnAudit = b => Report(b.Id, 50),
        };
        DashboardViewModel dashboard = Build(audit);

        Assert.Empty(dashboard.BaselineScores);
        Assert.Equal(0, audit.AuditCount);
        Assert.Contains("Score this machine", dashboard.AuditStatus, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Refresh_scores_populates_a_score_per_baseline()
    {
        var audit = new FakeAuditCoordinator
        {
            Baselines = [Baseline("a"), Baseline("b")],
            OnAudit = b => Report(b.Id, string.Equals(b.Id, "a", StringComparison.Ordinal) ? 80 : 40),
        };
        DashboardViewModel dashboard = Build(audit);

        await dashboard.RefreshScoresCommand.ExecuteAsync(null);

        Assert.Equal(2, audit.AuditCount);
        Assert.Equal(2, dashboard.BaselineScores.Count);
        Assert.Equal(80, dashboard.BaselineScores[0].Score);
        Assert.Equal("80 / 100", dashboard.BaselineScores[0].ScoreLabel);
        Assert.False(dashboard.IsBusy);
        Assert.True(dashboard.CanRefresh);
    }

    [Fact]
    public void Nothing_is_checked_until_the_user_asks()
    {
        var audit = new FakeAuditCoordinator();
        DashboardViewModel dashboard = Build(audit);

        Assert.False(dashboard.HasChecked);
        Assert.Equal(0, audit.HealthCount);
        Assert.Null(_coordinator.LastScanned);
        Assert.Contains("Nothing has been checked yet", dashboard.CheckStatus, StringComparison.Ordinal);
        Assert.Equal(CategoryPages.DisplayOrder.Select(CategoryPages.KeyFor), dashboard.Categories.Select(c => c.Page.Key), StringComparer.Ordinal);
        Assert.All(dashboard.Categories, c => Assert.Empty(c.Segments));
    }

    [Fact]
    public async Task Checking_sorts_the_health_results_and_fills_the_category_tiles()
    {
        var audit = new FakeAuditCoordinator
        {
            Health =
            [
                Check("ok", HealthStatus.Pass), Check("warn", HealthStatus.Warn), Check("bad", HealthStatus.Fail),
                Check("info", HealthStatus.NotApplicable), Check("dark", HealthStatus.Unknown),
            ],
        };
        DashboardViewModel dashboard = Build(audit);
        TweakDefinition inPlace = CategoryPageViewModel.ListedEntries(Catalog, Facts).First(e => e.Category == Category.Privacy);
        _coordinator.ScanToReturn = new ScanReport(DateTimeOffset.UnixEpoch, Facts, "test", [new TweakObservation(inPlace.Id, ComplianceState.Compliant, inPlace.Risk, [])]);

        await dashboard.CheckCommand.ExecuteAsync(null);

        Assert.True(dashboard.HasChecked);
        Assert.Equal(["bad", "warn"], dashboard.Attention.Select(c => c.Title), StringComparer.Ordinal);
        Assert.Equal(3, dashboard.OtherChecks.Count);
        Assert.Equal("1 thing needs attention", dashboard.HealthHeadline);
        Assert.Equal("1 good, 1 worth a look, 1 needs attention, 2 for information or not checked.", dashboard.HealthSummary);
        Assert.Equal(5, dashboard.HealthSegments.Sum(s => s.Value));
        Assert.StartsWith("1 of ", dashboard.Categories[0].StatusLine, StringComparison.Ordinal);
        Assert.NotEmpty(dashboard.Categories[0].Segments);
        Assert.Contains("1 in place, 0 not applied", dashboard.CheckStatus, StringComparison.Ordinal);
        Assert.True(dashboard.CanRefresh);
    }

    [Theory]
    [InlineData(HealthStatus.Pass, "This PC looks healthy")]
    [InlineData(HealthStatus.Warn, "1 thing worth a look")]
    [InlineData(HealthStatus.Fail, "1 thing needs attention")]
    public async Task The_headline_names_the_most_serious_result(HealthStatus status, string headline)
    {
        DashboardViewModel dashboard = Build(new FakeAuditCoordinator { Health = [Check("one", status)] });

        await dashboard.CheckCommand.ExecuteAsync(null);

        Assert.Equal(headline, dashboard.HealthHeadline);
    }

    [Fact]
    public async Task A_check_that_fails_says_so_and_can_be_tried_again()
    {
        DashboardViewModel dashboard = Build(new FakeAuditCoordinator { ThrowOnHealth = true });

        await dashboard.CheckCommand.ExecuteAsync(null);

        Assert.Equal("The check did not finish: health failed", dashboard.CheckStatus);
        Assert.False(dashboard.HasChecked);
        Assert.True(dashboard.CheckCommand.CanExecute(null));
    }

    [Fact]
    public void A_tile_opens_its_page()
    {
        DashboardViewModel dashboard = Build();

        dashboard.OpenPageCommand.Execute(dashboard.Categories[1].Page.Key);

        Assert.Equal([PageKeys.Security], _navigation.Navigations);
    }

    [Fact]
    public void Rejects_null_dependencies()
    {
        var audit = new FakeAuditCoordinator();
        Assert.Throws<ArgumentNullException>(() => new DashboardViewModel(null!, audit, _coordinator, Catalog, Facts, _scanResults, _navigation));
        Assert.Throws<ArgumentNullException>(() => new DashboardViewModel(Doctor(), null!, _coordinator, Catalog, Facts, _scanResults, _navigation));
        Assert.Throws<ArgumentNullException>(() => new DashboardViewModel(Doctor(), audit, null!, Catalog, Facts, _scanResults, _navigation));
        Assert.Throws<ArgumentNullException>(() => new DashboardViewModel(Doctor(), audit, _coordinator, null!, Facts, _scanResults, _navigation));
        Assert.Throws<ArgumentNullException>(() => new DashboardViewModel(Doctor(), audit, _coordinator, Catalog, null!, _scanResults, _navigation));
        Assert.Throws<ArgumentNullException>(() => new DashboardViewModel(Doctor(), audit, _coordinator, Catalog, Facts, null!, _navigation));
        Assert.Throws<ArgumentNullException>(() => new DashboardViewModel(Doctor(), audit, _coordinator, Catalog, Facts, _scanResults, null!));
    }
}
