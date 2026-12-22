// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using OpenTheWindows.App.Services;
using OpenTheWindows.Core.Abstractions;
using OpenTheWindows.Core.Audit;

namespace OpenTheWindows.App.Tests.Fakes;

/// <summary>Scriptable <see cref="IAuditCoordinator"/>: returns the report the test set per baseline and the health results, and counts the calls.</summary>
internal sealed class FakeAuditCoordinator : IAuditCoordinator
{
    /// <summary>The baselines exposed to the view model.</summary>
    public IReadOnlyList<Baseline> Baselines { get; init; } = [];

    /// <summary>Produces the report for a baseline.</summary>
    public Func<Baseline, AuditReport> OnAudit { get; set; } = _ => throw new InvalidOperationException("no report configured");

    /// <summary>The results <see cref="HealthAsync"/> returns.</summary>
    public IReadOnlyList<HealthCheckResult> Health { get; init; } = [];

    /// <summary>When set, <see cref="HealthAsync"/> faults.</summary>
    public bool ThrowOnHealth { get; init; }

    /// <summary>How many times <see cref="HealthAsync"/> was called.</summary>
    public int HealthCount { get; private set; }

    /// <summary>How many times <see cref="AuditAsync"/> was called.</summary>
    public int AuditCount { get; private set; }

    /// <inheritdoc />
    public Task<AuditReport> AuditAsync(Baseline baseline)
    {
        ArgumentNullException.ThrowIfNull(baseline);
        AuditCount++;
        return Task.FromResult(OnAudit(baseline));
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<HealthCheckResult>> HealthAsync()
    {
        HealthCount++;
        return ThrowOnHealth ? Task.FromException<IReadOnlyList<HealthCheckResult>>(new InvalidOperationException("health failed")) : Task.FromResult(Health);
    }
}
