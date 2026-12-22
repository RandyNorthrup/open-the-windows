// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Xml.Linq;
using OpenTheWindows.Core.Abstractions;
using OpenTheWindows.Windows.Readers;

namespace OpenTheWindows.Windows.Tests;

/// <summary>
/// Runs the read-only health probe once (WMI is slow) and shares the results
/// across the assertions. The registry-backed checks must return a real verdict;
/// checks whose source needs elevation may report <see cref="HealthStatus.Unknown"/>.
/// </summary>
public sealed class WindowsMachineHealthProbeTests : IClassFixture<WindowsMachineHealthProbeFixture>
{
    private readonly WindowsMachineHealthProbeFixture _fixture;

    public WindowsMachineHealthProbeTests(WindowsMachineHealthProbeFixture fixture) => _fixture = fixture;

    [Fact]
    public void Runs_all_28_checks_with_details()
    {
        IReadOnlyList<HealthCheckResult> results = _fixture.Results;

        Assert.Equal(28, results.Count);
        Assert.Equal(28, results.Select(r => r.Id).Distinct(StringComparer.Ordinal).Count());
        Assert.All(results, r => Assert.False(string.IsNullOrWhiteSpace(r.Id)));
        Assert.All(results, r => Assert.False(string.IsNullOrWhiteSpace(r.Title)));
        Assert.All(results, r => Assert.False(string.IsNullOrWhiteSpace(r.Detail)));
    }

    [Theory]
    [InlineData("boot.secure-boot")]
    [InlineData("update.build-support")]
    [InlineData("edition.support")]
    [InlineData("firewall.profiles")]
    public void Registry_backed_checks_return_a_real_verdict(string id)
    {
        HealthCheckResult result = _fixture.Results.Single(r => string.Equals(r.Id, id, StringComparison.Ordinal));

        Assert.NotEqual(HealthStatus.Unknown, result.Status);
    }

    [Theory]
    [InlineData("<WindowsRE><InstallState state=\"1\"/></WindowsRE>", HealthStatus.Pass)]
    [InlineData("<WindowsRE><InstallState state=\"0\"/></WindowsRE>", HealthStatus.Warn)]
    [InlineData("<WindowsRE><InstallState state=\"9\"/></WindowsRE>", HealthStatus.Unknown)]
    [InlineData("<WindowsRE/>", HealthStatus.Unknown)]
    public void The_recovery_status_follows_the_install_state(string xml, HealthStatus expected)
        => Assert.Equal(expected, WindowsMachineHealthProbe.RecoveryStatus(XDocument.Parse(xml)).Status);

    [Theory]
    [InlineData("14", "5", "Local accounts: at least 14 characters, lockout after 5 failed sign-ins.")]
    [InlineData("0", "0", "Local accounts: no minimum password length, no lockout after failed sign-ins.")]
    [InlineData(null, null, "Local accounts: no minimum password length, no lockout after failed sign-ins.")]
    public void The_local_policy_is_described_in_words(string? length, string? lockout, string expected)
        => Assert.Equal((HealthStatus.NotApplicable, expected), WindowsMachineHealthProbe.LocalPolicyStatus(length, lockout));
}
