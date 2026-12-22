// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using OpenTheWindows.App.Controls;
using OpenTheWindows.App.Resources;
using OpenTheWindows.Core.Abstractions;
using OpenTheWindows.Core.Engine;
using OpenTheWindows.Core.Journal;
using OpenTheWindows.Core.Model;

namespace OpenTheWindows.App.Tests.Resources;

/// <summary>Good news is never drawn as a problem, and a problem never as good news.</summary>
public sealed class TonesTests
{
    [Fact]
    public void Risk_badges_get_stronger_with_the_risk()
        => Assert.Equal([Tone.Positive, Tone.Caution, Tone.Critical, Tone.CriticalStrong], Enum.GetValues<RiskTier>().Order().Select(Tones.For));

    [Fact]
    public void A_setting_that_is_not_applied_is_not_drawn_as_a_fault()
    {
        Assert.Equal(Tone.Neutral, Tones.For(ComplianceState.Drift));
        Assert.Equal(Tone.Positive, Tones.For(ComplianceState.Compliant));
        Assert.Equal(Tone.Accent, Tones.For(ComplianceState.Managed));
    }

    [Fact]
    public void Only_a_good_outcome_is_positive()
    {
        Assert.Equal([HealthStatus.Pass], Enum.GetValues<HealthStatus>().Where(s => Tones.For(s) == Tone.Positive));
        Assert.Equal([ApplyState.Applied], Enum.GetValues<ApplyState>().Where(s => Tones.For(s) == Tone.Positive));
        Assert.Equal([RunState.Completed], Enum.GetValues<RunState>().Where(s => Tones.For(s) == Tone.Positive));
        Assert.Equal([PlanDisposition.AlreadyCompliant], Enum.GetValues<PlanDisposition>().Where(s => Tones.For(s) == Tone.Positive));
    }

    [Fact]
    public void Failures_are_critical()
    {
        Assert.Equal(Tone.Critical, Tones.For(HealthStatus.Fail));
        Assert.Equal(Tone.Critical, Tones.For(ApplyState.Failed));
        Assert.Equal(Tone.Critical, Tones.For(RunState.Failed));
        Assert.Equal(Tone.Critical, Tones.For(PlanDisposition.Conflict));
    }
}
