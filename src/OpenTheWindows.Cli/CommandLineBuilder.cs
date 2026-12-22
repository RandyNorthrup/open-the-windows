// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.CommandLine;
using OpenTheWindows.Cli.Commands;
using OpenTheWindows.Core;

namespace OpenTheWindows.Cli;

/// <summary>
/// Composes the command tree. Kept separate from <c>Program</c> so tests can
/// build and invoke the same tree with captured output.
/// </summary>
internal static class CommandLineBuilder
{
    /// <summary>Builds the root command with production dependencies.</summary>
    public static RootCommand Build() => Build(CliServices.CreateDefault());

    /// <summary>Builds the root command with injected services (tests).</summary>
    public static RootCommand Build(CliServices services)
    {
        ArgumentNullException.ThrowIfNull(services);

        var root = new RootCommand($"{AppInfo.Title}: Windows 11 privacy, update, security and performance control. {ExitCodes.Summary}");
        root.Subcommands.Add(DoctorCommand.Create(services.Doctor));
        root.Subcommands.Add(CatalogCommand.Create(services.LoadCatalog));
        Command profile = ProfileCommand.Create(services.LoadCatalog, services.CreateTrustedKeys);
        profile.Subcommands.Add(ProfileCaptureCommand.Create(services));
        root.Subcommands.Add(profile);
        root.Subcommands.Add(ScanCommand.Create(services));
        root.Subcommands.Add(AuditCommand.Create(services));
        root.Subcommands.Add(HealthCommand.Create(services.Health));
        root.Subcommands.Add(ApplyCommand.Create(services));
        root.Subcommands.Add(RemediateCommand.Create(services));
        root.Subcommands.Add(RevertCommand.Create(services));
        root.Subcommands.Add(HistoryCommand.Create(services));
        root.Subcommands.Add(UpdatesCommand.Create(services));
        root.Subcommands.Add(TaskCommand.Create(services));
        root.Subcommands.Add(EventLogCommand.Create(services));
        root.Subcommands.Add(UsersCommand.Create(services));
        root.Subcommands.Add(StartupCommand.Create(services));
        root.Subcommands.Add(AccessCommand.Create(services));
        root.Subcommands.Add(WatchCommand.Create(services));
        root.Subcommands.Add(CheckUpdateCommand.Create(services.CreateReleaseChecker));
        return root;
    }
}
