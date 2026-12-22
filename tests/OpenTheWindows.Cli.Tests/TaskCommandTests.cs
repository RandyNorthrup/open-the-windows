// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.CommandLine;
using OpenTheWindows.Core;
using OpenTheWindows.Core.Abstractions;
using OpenTheWindows.Core.Engine;
using OpenTheWindows.TestSupport.Fakes;

namespace OpenTheWindows.Cli.Tests;

public sealed class TaskCommandTests
{
    private static (RootCommand Root, StringWriter Out, StringWriter Err) Build(
        FakeScheduledTaskInstaller installer, bool supported = true, bool elevated = true)
        => TestCli.ApplyHost(supported, elevated, taskInstaller: installer);

    [Fact]
    public void Install_unsupported_platform_exits_3()
    {
        var installer = new FakeScheduledTaskInstaller();
        var (root, stdout, stderr) = Build(installer, supported: false);

        int code = CliTestHost.Invoke(root, stdout, stderr, "task", "install", "--profile", "home");

        Assert.Equal(ExitCodes.UnsupportedPlatform, code);
        Assert.Empty(installer.Installed);
    }

    [Fact]
    public void Install_not_elevated_exits_5()
    {
        var installer = new FakeScheduledTaskInstaller();
        var (root, stdout, stderr) = Build(installer, elevated: false);

        int code = CliTestHost.Invoke(root, stdout, stderr, "task", "install", "--profile", "home");

        Assert.Equal(ExitCodes.ElevationRequired, code);
        Assert.Empty(installer.Installed);
    }

    [Fact]
    public void Install_unknown_profile_exits_4()
    {
        var installer = new FakeScheduledTaskInstaller();
        var (root, stdout, stderr) = Build(installer);

        int code = CliTestHost.Invoke(root, stdout, stderr, "task", "install", "--profile", "nope");

        Assert.Equal(ExitCodes.InvalidInput, code);
        Assert.Empty(installer.Installed);
    }

    [Fact]
    public void Install_conflicting_triggers_exits_4()
    {
        var installer = new FakeScheduledTaskInstaller();
        var (root, stdout, stderr) = Build(installer);

        int code = CliTestHost.Invoke(root, stdout, stderr, "task", "install", "--profile", "home", "--daily", "--weekly");

        Assert.Equal(ExitCodes.InvalidInput, code);
        Assert.Empty(installer.Installed);
    }

    [Fact]
    public void Install_registers_the_remediation_task()
    {
        var installer = new FakeScheduledTaskInstaller();
        var (root, stdout, stderr) = Build(installer);

        int code = CliTestHost.Invoke(root, stdout, stderr, "task", "install", "--profile", "home", "--weekly");

        Assert.Equal(ExitCodes.Success, code);
        ScheduledTaskSpec spec = Assert.Single(installer.Installed);
        Assert.Equal(RemediationTask.TaskPath, spec.TaskPath);
        Assert.Equal(TaskTrigger.Weekly, spec.Trigger);
        Assert.Contains("remediate --profile \"home\"", spec.Arguments, StringComparison.Ordinal);
        Assert.True(spec.RunAsSystem && spec.Hidden && spec.HighestPrivileges);
    }

    [Fact]
    public void Install_defaults_to_a_daily_trigger()
    {
        var installer = new FakeScheduledTaskInstaller();
        var (root, stdout, stderr) = Build(installer);

        CliTestHost.Invoke(root, stdout, stderr, "task", "install", "--profile", "basic");

        Assert.Equal(TaskTrigger.Daily, Assert.Single(installer.Installed).Trigger);
    }

    [Fact]
    public void Install_on_build_change_registers_a_boot_task_that_re_applies_only_after_a_build_change()
    {
        var installer = new FakeScheduledTaskInstaller();
        var (root, stdout, stderr) = Build(installer);

        int code = CliTestHost.Invoke(root, stdout, stderr, "task", "install", "--profile", "home", "--on-build-change");

        Assert.Equal(ExitCodes.Success, code);
        ScheduledTaskSpec spec = Assert.Single(installer.Installed);
        Assert.Equal(TaskTrigger.BuildChange, spec.Trigger);
        Assert.Contains("--if-build-changed", spec.Arguments, StringComparison.Ordinal);
    }

    [Fact]
    public void Install_audit_registers_the_audit_task()
    {
        var installer = new FakeScheduledTaskInstaller();
        var (root, stdout, stderr) = Build(installer);

        int code = CliTestHost.Invoke(root, stdout, stderr, "task", "install", "--audit", "disa-stig-v2r7", "--out", @"\\srv\audits\host.json", "--weekly");

        Assert.Equal(ExitCodes.Success, code);
        ScheduledTaskSpec spec = Assert.Single(installer.Installed);
        Assert.Equal(AuditReportTask.TaskPath, spec.TaskPath);
        Assert.Equal(TaskTrigger.Weekly, spec.Trigger);
        Assert.Contains("audit run --baseline \"disa-stig-v2r7\"", spec.Arguments, StringComparison.Ordinal);
        Assert.Contains(@"--out ""\\srv\audits\host.json""", spec.Arguments, StringComparison.Ordinal);
    }

    [Fact]
    public void Install_audit_without_out_exits_4()
    {
        var installer = new FakeScheduledTaskInstaller();
        var (root, stdout, stderr) = Build(installer);

        int code = CliTestHost.Invoke(root, stdout, stderr, "task", "install", "--audit", "disa-stig-v2r7", "--weekly");

        Assert.Equal(ExitCodes.InvalidInput, code);
        Assert.Empty(installer.Installed);
    }

    [Fact]
    public void Install_audit_unknown_baseline_exits_4()
    {
        var installer = new FakeScheduledTaskInstaller();
        var (root, stdout, stderr) = Build(installer);

        int code = CliTestHost.Invoke(root, stdout, stderr, "task", "install", "--audit", "no-such-baseline", "--out", @"C:\a.json");

        Assert.Equal(ExitCodes.InvalidInput, code);
        Assert.Empty(installer.Installed);
    }

    [Fact]
    public void Install_profile_and_audit_together_exits_4()
    {
        var installer = new FakeScheduledTaskInstaller();
        var (root, stdout, stderr) = Build(installer);

        int code = CliTestHost.Invoke(root, stdout, stderr, "task", "install", "--profile", "home", "--audit", "disa-stig-v2r7", "--out", @"C:\a.json");

        Assert.Equal(ExitCodes.InvalidInput, code);
        Assert.Empty(installer.Installed);
    }

    [Fact]
    public void Remove_deletes_the_task()
    {
        var installer = new FakeScheduledTaskInstaller();
        var (root, stdout, stderr) = Build(installer);

        int code = CliTestHost.Invoke(root, stdout, stderr, "task", "remove");

        Assert.Equal(ExitCodes.Success, code);
        Assert.Equal(RemediationTask.TaskPath, Assert.Single(installer.Removed));
        Assert.Contains("Removed task", stdout.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Remove_also_clears_the_per_user_logon_fallback()
    {
        var installer = new FakeScheduledTaskInstaller();
        var registrar = new FakeActiveSetupRegistrar();
        registrar.Register(ActiveSetupFallback.For("enterprise-workstation", "OTW Enterprise", @"C:\otw.exe"));
        var (root, stdout, stderr) = TestCli.ApplyHost(taskInstaller: installer, activeSetupRegistrar: registrar);

        int code = CliTestHost.Invoke(root, stdout, stderr, "task", "remove");

        Assert.Equal(ExitCodes.Success, code);
        Assert.Equal(1, registrar.RemoveAllCalls);
        Assert.Contains("logon fallback", stdout.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Remove_reports_when_no_task_exists()
    {
        var installer = new FakeScheduledTaskInstaller { RemoveResult = false };
        var (root, stdout, stderr) = Build(installer);

        int code = CliTestHost.Invoke(root, stdout, stderr, "task", "remove");

        Assert.Equal(ExitCodes.Success, code);
        Assert.Contains("No task", stdout.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Remove_not_elevated_exits_5()
    {
        var installer = new FakeScheduledTaskInstaller();
        var (root, stdout, stderr) = Build(installer, elevated: false);

        int code = CliTestHost.Invoke(root, stdout, stderr, "task", "remove");

        Assert.Equal(ExitCodes.ElevationRequired, code);
        Assert.Empty(installer.Removed);
    }

    [Fact]
    public void Install_refuses_an_executable_a_standard_user_could_replace()
    {
        var installer = new FakeScheduledTaskInstaller();
        var guard = new FakeExecutableLocationGuard { Weakness = "'C:\\Tools' can be changed by non-administrators" };
        var (root, stdout, stderr) = TestCli.ApplyHost(
            taskInstaller: installer, hardening: TestCli.Hardening(() => FakeApplyEngine.Create(new FakeMachine()).Engine, guard));

        int code = CliTestHost.Invoke(root, stdout, stderr, "task", "install", "--profile", "home");

        Assert.Equal(ExitCodes.Error, code);
        Assert.Empty(installer.Installed);
        Assert.Contains("non-administrators", stderr.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Install_points_the_task_at_a_protected_copy_of_a_profile_file()
    {
        string path = Path.Join(Path.GetTempPath(), "otw-task-profile-" + Guid.NewGuid().ToString("N") + ".json");
        File.WriteAllText(path, ProfileFixtures.ValidProfile);
        try
        {
            var installer = new FakeScheduledTaskInstaller();
            var (root, stdout, stderr) = Build(installer);

            int code = CliTestHost.Invoke(root, stdout, stderr, "task", "install", "--profile", path);

            Assert.Equal(ExitCodes.Success, code);
            string staged = Path.Join(TestCli.StagingDirectory, Path.GetFileName(path));
            Assert.True(File.Exists(staged));
            Assert.Contains(staged, Assert.Single(installer.Installed).Arguments, StringComparison.Ordinal);
            Assert.DoesNotContain(path, Assert.Single(installer.Installed).Arguments, StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Install_what_if_shows_the_task_without_registering_it_or_needing_elevation()
    {
        var installer = new FakeScheduledTaskInstaller();
        var (root, stdout, stderr) = Build(installer, elevated: false);

        int code = CliTestHost.Invoke(root, stdout, stderr, "task", "install", "--profile", "home", "--weekly", "--what-if");

        Assert.Equal(ExitCodes.Success, code);
        Assert.Empty(installer.Installed);
        Assert.Contains($"Would install task '{RemediationTask.TaskPath}' (Weekly, as SYSTEM)", stdout.ToString(), StringComparison.Ordinal);
        Assert.Contains("remediate --profile \"home\"", stdout.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Install_what_if_previews_an_audit_task()
    {
        var installer = new FakeScheduledTaskInstaller();
        var (root, stdout, stderr) = Build(installer, elevated: false);

        int code = CliTestHost.Invoke(root, stdout, stderr, "task", "install", "--audit", "ms-baseline-25h2", "--out", "report.json", "--what-if");

        Assert.Equal(ExitCodes.Success, code);
        Assert.Empty(installer.Installed);
        Assert.Contains("Would install task", stdout.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Remove_what_if_reports_without_removing_or_needing_elevation()
    {
        var installer = new FakeScheduledTaskInstaller();
        var registrar = new FakeActiveSetupRegistrar();
        registrar.Register(ActiveSetupFallback.For("enterprise-workstation", "OTW Enterprise", @"C:\otw.exe"));
        var (root, stdout, stderr) = TestCli.ApplyHost(elevated: false, taskInstaller: installer, activeSetupRegistrar: registrar);

        int code = CliTestHost.Invoke(root, stdout, stderr, "task", "remove", "--what-if");

        Assert.Equal(ExitCodes.Success, code);
        Assert.Empty(installer.Removed);
        Assert.Equal(0, registrar.RemoveAllCalls);
        Assert.Contains($"Would remove task '{RemediationTask.TaskPath}'.", stdout.ToString(), StringComparison.Ordinal);
        Assert.Contains("Would remove 1 per-user logon fallback component", stdout.ToString(), StringComparison.Ordinal);

        installer.RemoveResult = false;
        var (root2, stdout2, stderr2) = TestCli.ApplyHost(elevated: false, taskInstaller: installer, activeSetupRegistrar: registrar);
        Assert.Equal(ExitCodes.Success, CliTestHost.Invoke(root2, stdout2, stderr2, "task", "remove", "--what-if"));
        Assert.Contains("No task", stdout2.ToString(), StringComparison.Ordinal);
    }
}
