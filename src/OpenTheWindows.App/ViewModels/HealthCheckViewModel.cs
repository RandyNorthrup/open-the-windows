// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using OpenTheWindows.App.Controls;
using OpenTheWindows.App.Resources;
using OpenTheWindows.Core.Abstractions;

namespace OpenTheWindows.App.ViewModels;

/// <summary>One machine health check on the dashboard: its result, what it looks at, and what was found.</summary>
internal sealed class HealthCheckViewModel
{
    /// <summary>Projects a check result.</summary>
    public HealthCheckViewModel(HealthCheckResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        Title = result.Title;
        Status = result.Status;
        StatusLabel = DisplayLabels.For(result.Status);
        Tone = Tones.For(result.Status);
        Explanation = HealthGuidance.For(result.Id);
        Detail = result.Detail;
    }

    /// <summary>What was checked.</summary>
    public string Title { get; }

    /// <summary>The outcome.</summary>
    public HealthStatus Status { get; }

    /// <summary>The outcome in words.</summary>
    public string StatusLabel { get; }

    /// <summary>The outcome's badge color.</summary>
    public Tone Tone { get; }

    /// <summary>What the check looks at and why it matters, in plain words.</summary>
    public string Explanation { get; }

    /// <summary>The technical finding.</summary>
    public string Detail { get; }

    /// <summary>True for a result the user may want to act on.</summary>
    public bool NeedsAttention => Status is HealthStatus.Fail or HealthStatus.Warn;

    /// <summary>Spoken by screen readers for the list item.</summary>
    public override string ToString() => $"{Title}, {StatusLabel}. {Detail}";
}
