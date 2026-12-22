// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using OpenTheWindows.Core.Abstractions;
using OpenTheWindows.Core.Audit;

namespace OpenTheWindows.App.Services;

/// <summary>
/// <see cref="IAuditCoordinator"/> over the production <see cref="AuditEngine"/> and health probe.
/// The engine is built once, lazily, from the factory (off the DI-validation
/// path); each audit and health check runs on the thread pool so the UI thread never blocks.
/// </summary>
internal sealed class AuditCoordinator : IAuditCoordinator
{
    private readonly Lazy<AuditEngine> _engine;
    private readonly IMachineHealthProbe _healthProbe;

    /// <summary>Creates the coordinator over the audit-engine factory, the built-in baselines and the health probe.</summary>
    public AuditCoordinator(Func<AuditEngine> engineFactory, IReadOnlyList<Baseline> baselines, IMachineHealthProbe healthProbe)
    {
        ArgumentNullException.ThrowIfNull(engineFactory);
        ArgumentNullException.ThrowIfNull(baselines);
        ArgumentNullException.ThrowIfNull(healthProbe);
        _healthProbe = healthProbe;
        _engine = new Lazy<AuditEngine>(engineFactory);
        Baselines = baselines;
    }

    /// <inheritdoc />
    public IReadOnlyList<Baseline> Baselines { get; }

    /// <inheritdoc />
    public Task<AuditReport> AuditAsync(Baseline baseline)
    {
        ArgumentNullException.ThrowIfNull(baseline);
        return Task.Run(() => _engine.Value.Audit(baseline));
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<HealthCheckResult>> HealthAsync() => Task.Run(_healthProbe.Run);
}
