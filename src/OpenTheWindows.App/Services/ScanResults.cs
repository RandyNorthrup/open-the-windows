// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using OpenTheWindows.Core.Engine;
using OpenTheWindows.Core.Model;

namespace OpenTheWindows.App.Services;

/// <summary>
/// What the scans of this session found, shared by every page: a check started on the
/// dashboard badges the settings pages, and a scan on one page updates the dashboard. Held in
/// memory only, and used on the UI thread.
/// </summary>
internal sealed class ScanResults
{
    private readonly Dictionary<TweakId, ComplianceState> _states = [];

    /// <summary>Raised after <see cref="Publish"/> or <see cref="Forget"/> changed the known states.</summary>
    public event EventHandler? Changed;

    /// <summary>When the newest scan ran, or <see langword="null"/> when nothing current is known.</summary>
    public DateTimeOffset? LastScan { get; private set; }

    /// <summary>What the newest scan of <paramref name="id"/> found, or <see langword="null"/> when that is not known.</summary>
    public ComplianceState? StateOf(TweakId id) => _states.TryGetValue(id, out ComplianceState state) ? state : null;

    /// <summary>Records a scan; entries it did not cover keep what an earlier scan found.</summary>
    public void Publish(ScanReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        foreach (TweakObservation observation in report.Results)
        {
            _states[observation.Id] = observation.State;
        }

        LastScan = report.At;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Drops every state, for when a run or a revert may have changed settings on any page.</summary>
    public void Forget()
    {
        _states.Clear();
        LastScan = null;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
