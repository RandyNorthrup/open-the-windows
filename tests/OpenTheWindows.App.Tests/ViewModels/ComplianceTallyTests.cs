// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using OpenTheWindows.App.ViewModels;
using OpenTheWindows.Core.Engine;

namespace OpenTheWindows.App.Tests.ViewModels;

/// <summary>A scan in numbers and in words.</summary>
public sealed class ComplianceTallyTests
{
    [Fact]
    public void Counts_each_state_and_leaves_out_what_was_not_scanned()
    {
        var tally = ComplianceTally.Of(
            [ComplianceState.Compliant, ComplianceState.Drift, ComplianceState.Drift, null, ComplianceState.Managed, ComplianceState.Unknown, ComplianceState.NotApplicable]);

        Assert.Equal(new ComplianceTally(1, 2, 1, 2), tally);
        Assert.Equal(6, tally.Total);
        Assert.Equal("1 in place, 2 not applied, 1 managed by your organization, 2 could not be read or do not apply", tally.ToString());
    }

    [Fact]
    public void Words_leave_out_what_there_is_none_of()
        => Assert.Equal("3 in place, 0 not applied", new ComplianceTally(3, 0, 0, 0).ToString());
}
