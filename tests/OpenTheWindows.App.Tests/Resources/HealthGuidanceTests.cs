// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Reflection;
using OpenTheWindows.App.Resources;
using OpenTheWindows.Core.Abstractions;

namespace OpenTheWindows.App.Tests.Resources;

/// <summary>Every health check is explained in plain words.</summary>
public sealed class HealthGuidanceTests
{
    [Fact]
    public void Every_check_the_product_runs_has_an_explanation()
    {
        string[] ids = [.. typeof(HealthCheckIds).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral)
            .Select(f => (string)f.GetRawConstantValue()!)];

        Assert.NotEmpty(ids);
        Assert.DoesNotContain(ids, id => HealthGuidance.For(id).Length == 0);
    }

    [Fact]
    public void An_unknown_check_has_no_explanation() => Assert.Equal(string.Empty, HealthGuidance.For("no.such.check"));
}
