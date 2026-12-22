// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using OpenTheWindows.App.Services;
using OpenTheWindows.Core.Abstractions;
using OpenTheWindows.Core.Audit;
using OpenTheWindows.Core.Catalog;
using OpenTheWindows.TestSupport.Fakes;

namespace OpenTheWindows.App.Tests.Services;

/// <summary>The audit coordinator scores a baseline via a real <see cref="AuditEngine"/> over fakes.</summary>
public sealed class AuditCoordinatorTests
{
    private static Baseline Baseline()
        => new(null, 1, "unit", "Unit Baseline",
            [new BaselineRule("R", "Secure Boot", BaselineSeverity.CatI, [], new BaselineCheck("boot.secure-boot"), [new Uri("https://example.test/x")])]);

    private static FakeHealthProbe Health(HealthStatus status)
        => new([new HealthCheckResult("boot.secure-boot", "Secure Boot", status, status.ToString(), null)]);

    private static Func<AuditEngine> EngineFactory(HealthStatus status)
    {
        TweakCatalog catalog = CatalogLoader.LoadBuiltIn().Catalog!;
        FakeHealthProbe health = Health(status);
        return () => new AuditEngine(
            FakeScanEngine.Create(new FakeReaders(), FakeOperatingSystemInfo.Windows11Pro24H2(), DateTimeOffset.UnixEpoch),
            health,
            catalog);
    }

    [Fact]
    public async Task AuditAsync_scores_the_baseline_through_the_engine()
    {
        Baseline baseline = Baseline();
        var coordinator = new AuditCoordinator(EngineFactory(HealthStatus.Pass), [baseline], Health(HealthStatus.Pass));

        AuditReport report = await coordinator.AuditAsync(baseline);

        Assert.Equal(100, report.Score);
        Assert.Equal([baseline], coordinator.Baselines);
    }

    [Fact]
    public async Task A_failing_check_lowers_the_score()
    {
        Baseline baseline = Baseline();
        var coordinator = new AuditCoordinator(EngineFactory(HealthStatus.Fail), [baseline], Health(HealthStatus.Fail));

        AuditReport report = await coordinator.AuditAsync(baseline);

        Assert.Equal(0, report.Score);
    }

    [Fact]
    public async Task HealthAsync_returns_what_the_probe_reads()
    {
        var coordinator = new AuditCoordinator(EngineFactory(HealthStatus.Pass), [], Health(HealthStatus.Warn));

        HealthCheckResult result = Assert.Single(await coordinator.HealthAsync());

        Assert.Equal(HealthStatus.Warn, result.Status);
    }

    [Fact]
    public void Rejects_null_dependencies()
    {
        Assert.Throws<ArgumentNullException>(() => new AuditCoordinator(null!, [], Health(HealthStatus.Pass)));
        Assert.Throws<ArgumentNullException>(() => new AuditCoordinator(EngineFactory(HealthStatus.Pass), null!, Health(HealthStatus.Pass)));
        Assert.Throws<ArgumentNullException>(() => new AuditCoordinator(EngineFactory(HealthStatus.Pass), [], null!));
    }
}
