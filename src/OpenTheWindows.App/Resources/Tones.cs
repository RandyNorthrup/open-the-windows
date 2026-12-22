// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using OpenTheWindows.App.Controls;
using OpenTheWindows.App.ViewModels;
using OpenTheWindows.Core.Abstractions;
using OpenTheWindows.Core.Engine;
using OpenTheWindows.Core.Journal;
using OpenTheWindows.Core.Model;

namespace OpenTheWindows.App.Resources;

/// <summary>
/// Picks the badge <see cref="Tone"/> for each domain state, so one state looks the same on
/// every page. <see cref="DisplayLabels"/> gives the matching words.
/// </summary>
internal static class Tones
{
    /// <summary>The tone of a risk tier.</summary>
    public static Tone For(RiskTier risk) => risk switch
    {
        RiskTier.Safe => Tone.Positive,
        RiskTier.Caution => Tone.Caution,
        RiskTier.Advanced => Tone.Critical,
        RiskTier.Breaking => Tone.CriticalStrong,
        _ => Tone.Neutral,
    };

    /// <summary>The tone of what a scan found.</summary>
    public static Tone For(ComplianceState state) => state switch
    {
        ComplianceState.Compliant => Tone.Positive,
        ComplianceState.Managed => Tone.Accent,
        _ => Tone.Neutral,
    };

    /// <summary>The tone of a health check result.</summary>
    public static Tone For(HealthStatus status) => status switch
    {
        HealthStatus.Pass => Tone.Positive,
        HealthStatus.Warn => Tone.Caution,
        HealthStatus.Fail => Tone.Critical,
        _ => Tone.Neutral,
    };

    /// <summary>The tone of what a run would do to an entry.</summary>
    public static Tone For(PlanDisposition disposition) => disposition switch
    {
        PlanDisposition.Apply => Tone.Accent,
        PlanDisposition.AlreadyCompliant => Tone.Positive,
        PlanDisposition.ManagedBreakGlass => Tone.Caution,
        PlanDisposition.Blocked or PlanDisposition.Refused or PlanDisposition.Conflict => Tone.Critical,
        _ => Tone.Neutral,
    };

    /// <summary>The tone of an entry's outcome.</summary>
    public static Tone For(ApplyState state) => state switch
    {
        ApplyState.Applied => Tone.Positive,
        ApplyState.RolledBack or ApplyState.NotReversible => Tone.Caution,
        ApplyState.Failed or ApplyState.Refused => Tone.Critical,
        _ => Tone.Neutral,
    };

    /// <summary>The tone of a profile file's signing state.</summary>
    public static Tone For(ProfileSignatureStatus status) => status switch
    {
        ProfileSignatureStatus.Trusted => Tone.Positive,
        ProfileSignatureStatus.Untrusted => Tone.Caution,
        ProfileSignatureStatus.Invalid => Tone.Critical,
        _ => Tone.Neutral,
    };

    /// <summary>The tone of a run's outcome.</summary>
    public static Tone For(RunState state) => state switch
    {
        RunState.Completed => Tone.Positive,
        RunState.RolledBack => Tone.Caution,
        RunState.Failed => Tone.Critical,
        _ => Tone.Neutral,
    };
}
