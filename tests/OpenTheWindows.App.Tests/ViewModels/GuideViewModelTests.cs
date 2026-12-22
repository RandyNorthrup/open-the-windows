// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using OpenTheWindows.App.Navigation;
using OpenTheWindows.App.Resources;
using OpenTheWindows.App.ViewModels;
using OpenTheWindows.Core.Engine;
using OpenTheWindows.Core.Model;

namespace OpenTheWindows.App.Tests.ViewModels;

/// <summary>The guide explains every level, risk badge and scan result the other pages show.</summary>
public sealed class GuideViewModelTests
{
    private readonly GuideViewModel _guide = new();

    [Fact]
    public void Explains_every_level_and_risk()
    {
        Assert.Equal(PageKeys.Guide, _guide.Key);
        Assert.Equal(Enum.GetValues<Level>().Order(), _guide.Levels.Select(l => l.Value));
        Assert.Equal(Enum.GetValues<RiskTier>().Order().Select(DisplayLabels.For), _guide.Risks.Select(r => r.Label), StringComparer.Ordinal);
        Assert.All(_guide.Levels, l => Assert.NotEmpty(l.Description));
        Assert.All(_guide.Risks, r => Assert.NotEmpty(r.Description));
    }

    [Fact]
    public void Explains_every_scan_result()
        => Assert.Equal(
            Enum.GetValues<ComplianceState>().Select(DisplayLabels.For).Order(StringComparer.Ordinal),
            _guide.ScanResults.Select(r => r.Label).Order(StringComparer.Ordinal),
            StringComparer.Ordinal);

    [Fact]
    public void Answers_every_question_it_asks()
    {
        Assert.NotEmpty(GuideViewModel.Steps);
        Assert.All(_guide.Questions, q => Assert.EndsWith("?", q.Title.Replace(" What now?", "?", StringComparison.Ordinal), StringComparison.Ordinal));
        Assert.All(_guide.Questions, q => Assert.NotEmpty(q.Text));
    }
}
