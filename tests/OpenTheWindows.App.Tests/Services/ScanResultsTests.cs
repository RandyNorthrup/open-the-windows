// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using OpenTheWindows.App.Services;
using OpenTheWindows.Core.Engine;
using OpenTheWindows.Core.Model;
using OpenTheWindows.TestSupport.Fakes;

namespace OpenTheWindows.App.Tests.Services;

/// <summary>What the session's scans found is kept per setting until a change makes it out of date.</summary>
public sealed class ScanResultsTests
{
    private static readonly TweakId One = new("a.b.one");
    private static readonly TweakId Two = new("a.b.two");

    private static ScanReport Report(int hour, TweakId id, ComplianceState state) => new(
        new DateTimeOffset(2026, 12, 1, hour, 0, 0, TimeSpan.Zero), FakeOperatingSystemInfo.Windows11Pro24H2(), "test",
        [new TweakObservation(id, state, RiskTier.Safe, [])]);

    [Fact]
    public void A_later_scan_updates_what_it_covered_and_keeps_the_rest()
    {
        ScanResults results = new();
        int changes = 0;
        results.Changed += (_, _) => changes++;
        Assert.Null(results.StateOf(One));
        Assert.Null(results.LastScan);

        results.Publish(Report(9, One, ComplianceState.Drift));
        results.Publish(Report(10, Two, ComplianceState.Compliant));

        Assert.Equal(ComplianceState.Drift, results.StateOf(One));
        Assert.Equal(ComplianceState.Compliant, results.StateOf(Two));
        Assert.Equal(10, results.LastScan!.Value.Hour);
        Assert.Equal(2, changes);
    }

    [Fact]
    public void Forgetting_drops_everything()
    {
        ScanResults results = new();
        results.Publish(Report(9, One, ComplianceState.Drift));

        results.Forget();

        Assert.Null(results.StateOf(One));
        Assert.Null(results.LastScan);
        Assert.Throws<ArgumentNullException>(() => results.Publish(null!));
    }
}
