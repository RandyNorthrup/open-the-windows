// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using OpenTheWindows.Core.Abstractions;
using OpenTheWindows.Core.Audit;

namespace OpenTheWindows.App.Services;

/// <summary>
/// The GUI's read-only audit boundary: the built-in baselines, an async audit against one
/// of them, and the machine health checks. Implementations run both off the UI thread.
/// </summary>
internal interface IAuditCoordinator
{
    /// <summary>The built-in security baselines, id-sorted.</summary>
    IReadOnlyList<Baseline> Baselines { get; }

    /// <summary>Audits the machine against <paramref name="baseline"/> on the thread pool.</summary>
    Task<AuditReport> AuditAsync(Baseline baseline);

    /// <summary>Runs the machine health checks on the thread pool.</summary>
    Task<IReadOnlyList<HealthCheckResult>> HealthAsync();
}
