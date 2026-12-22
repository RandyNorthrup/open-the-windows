// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.CommandLine;
using System.Globalization;
using System.Text.Json;
using OpenTheWindows.Core;
using OpenTheWindows.Core.Abstractions;
using OpenTheWindows.Core.Catalog;
using OpenTheWindows.Core.Engine;
using OpenTheWindows.Core.Journal;
using OpenTheWindows.Core.Model;
using OpenTheWindows.Core.Profiles;

namespace OpenTheWindows.Cli.Commands;

/// <summary>
/// <code>otw remediate --profile &lt;id|file&gt; [--include-draft] [--no-restore-point]
/// [--allow-advanced] [--allow-breaking] [--restart-explorer] [--what-if] [--json]
/// [--out &lt;file&gt;]</code>: unattended re-enforcement of a profile — scan, then apply
/// only the drifted entries, with no interactive confirmation. This is the entry
/// point the drift scheduled task and the Intune remediation script call; it never
/// break-glasses a managed setting. Writes the stable apply JSON report (to
/// <c>--out</c> when given, else stdout). With <c>--if-build-changed</c> it first
/// compares the running OS build/UBR against the most recent journal and does
/// nothing (exit 0) when the build is unchanged — this is the mode the drift
/// task's <c>--on-build-change</c> trigger uses to re-apply only after a feature
/// update. Exit codes: 0 compliant/applied/no-op, 2 error, 3 unsupported OS,
/// 4 invalid input, 5 elevation required, 3010 reboot required.
/// </summary>
internal static class RemediateCommand
{
    public static Command Create(CliServices services)
    {
        ArgumentNullException.ThrowIfNull(services);

        var options = new Options(
            CommandSupport.ProfileOption(),
            CommandSupport.CatalogDirOption(),
            CommandSupport.IncludeDraftOption(),
            new Option<bool>("--what-if") { Description = "Plan only; make no changes." },
            new Option<bool>("--no-restore-point") { Description = "Do not create a System Restore point first (a profile may also opt out)." },
            new Option<bool>("--allow-advanced") { Description = "Permit Advanced-risk entries (a profile's own option also enables these)." },
            new Option<bool>("--allow-breaking") { Description = "Permit Breaking-risk entries (a profile's own option also enables these)." },
            new Option<bool>("--restart-explorer") { Description = "Restart Explorer for entries that require it." },
            new Option<bool>("--user-scope") { Description = "Apply only this profile's user-scope entries to the calling user's own hive, without elevation. This is the mode the Active Setup logon fallback runs per user at sign-in." },
            new Option<bool>("--if-build-changed") { Description = "Only re-apply when the OS build/UBR differs from the last journaled run (else exit 0 without changes)." },
            new Option<bool>("--json") { Description = "Emit the result as JSON on stdout (implied when --out is given)." },
            new Option<string?>("--out") { Description = "Write the JSON report to this file (e.g. the drift task's last-remediate.json)." });

        var command = new Command("remediate", "Unattended re-enforcement of a profile (scan, then apply drift). Used by the drift task and Intune.");
        options.AddTo(command);
        command.SetAction(parseResult => Execute(parseResult, services, options));
        return command;
    }

    private static int Execute(ParseResult parseResult, CliServices services, Options options)
    {
        TextWriter stdout = parseResult.InvocationConfiguration.Output;
        TextWriter stderr = parseResult.InvocationConfiguration.Error;

        if (!CommandSupport.TryResolveProfileCatalog(
            services, parseResult, options.CatalogDir, stderr,
            out TweakCatalog catalog, out OperatingSystemFacts facts, out int exitCode))
        {
            return exitCode;
        }

        bool whatIf = parseResult.GetValue(options.WhatIf);
        bool userScope = parseResult.GetValue(options.UserScope);

        // A user-scope run writes only the caller's own hive and so needs no admin token.
        if (!whatIf && !userScope && !services.Elevation.IsElevated)
        {
            stderr.WriteLine("Remediate needs an elevated token. Run it from an elevated prompt or a SYSTEM scheduled task.");
            return ExitCodes.ElevationRequired;
        }

        var policy = ProfilePolicy.Read(services.CreateRegistryReader());
        if (!CommandSupport.TrySelectEntries(
            catalog, facts, parseResult.GetValue(options.Profile), onlyId: null,
            parseResult.GetValue(options.IncludeDraft), policy, services.CreateTrustedKeys(), ExitCodes.InvalidInput, stderr,
            out IReadOnlyList<TweakDefinition> entries, out string profileName, out int selectExit, out Profile? selectedProfile))
        {
            return selectExit;
        }

        if (parseResult.GetValue(options.IfBuildChanged))
        {
            BuildChangeStatus change = BuildChange.Detect(facts, LatestJournalOs(services, profileName));
            if (!change.Changed)
            {
                stdout.WriteLine(string.Create(CultureInfo.InvariantCulture, $"OS build unchanged ({change.Current}); '{profileName}' not re-applied."));
                return ExitCodes.Success;
            }
        }

        if (userScope)
        {
            entries = UserScopeOnly(entries);
        }

        ApplyOptions applyOptions = RemediateOptions(parseResult, options, profileName, selectedProfile, whatIf, userScope);
        // A per-user run writes only the caller's own hive, so it journals under the caller's
        // profile rather than the administrator-only machine journal.
        ApplyEngine engine = userScope ? services.Hardening.CreateUserScopeApplyEngine() : services.CreateApplyEngine();
        ApplyResult result = engine.Apply(entries, applyOptions);
        ApplyReporting.RegisterLogonFallback(services, selectedProfile, parseResult.GetValue(options.Profile), applyOptions, result, whatIf, stderr);
        WriteReport(result, whatIf, parseResult.GetValue(options.Out), parseResult.GetValue(options.Json), services.Hardening.DataDirectories, stdout, stderr);
        return ApplyReporting.ExitCode(result, whatIf);
    }

    /// <summary>
    /// Builds the run options. A profile's own options seed the run and it never
    /// break-glasses a managed setting (it is unattended). A user-scope run is forced
    /// to the interactive user and skips the restore point, which an unelevated caller
    /// cannot create; every other flag still applies.
    /// </summary>
    private static ApplyOptions RemediateOptions(
        ParseResult parseResult, Options options, string profileName, Profile? selectedProfile, bool whatIf, bool userScope)
        => ApplyReporting.BuildOptions(
            whatIf,
            userScope || parseResult.GetValue(options.NoRestorePoint),
            breakGlass: false,
            parseResult.GetValue(options.AllowAdvanced),
            parseResult.GetValue(options.AllowBreaking),
            parseResult.GetValue(options.RestartExplorer),
            profileName,
            selectedProfile?.Options,
            userScope ? Scope.User : selectedProfile?.Scope ?? Scope.Machine);

    /// <summary>
    /// The user-scope subset of <paramref name="entries"/>: only entries whose every
    /// action writes the calling user's own hive (a user-hive registry value or a
    /// per-user Appx change). Filtering here guarantees a non-elevated user-scope run
    /// never attempts a machine write.
    /// </summary>
    private static IReadOnlyList<TweakDefinition> UserScopeOnly(IReadOnlyList<TweakDefinition> entries)
        => [.. entries.Where(ActionApplier.IsUserScoped)];

    /// <summary>
    /// The OS recorded when <paramref name="profileName"/> was last applied to completion
    /// (from a verified journal), or <see langword="null"/> when there is no such run to
    /// compare the live build against. Other runs (an update pause, a revert, another
    /// profile) are ignored, so they cannot hide a feature update from this check.
    /// </summary>
    private static JournalOs? LatestJournalOs(CliServices services, string profileName)
    {
        IJournalStore journal = services.CreateJournalStore();
        JournalSummary? last = journal.List().FirstOrDefault(s =>
            s.Integrity == JournalIntegrity.Verified
            && s.RevertOf is null
            && s.Result == RunState.Completed
            && string.Equals(s.Profile, profileName, StringComparison.Ordinal));
        return last is null ? null : journal.Load(last.RunId).Os;
    }

    /// <summary>
    /// Writes the run report: to <paramref name="outPath"/> as JSON when given
    /// (creating its directory), otherwise JSON or the text summary on stdout. A
    /// failed file write is reported but does not change the remediation's exit code
    /// — the machine state has already been decided.
    /// </summary>
    private static void WriteReport(
        ApplyResult result, bool whatIf, string? outPath, bool json, ISecureDirectory directories, TextWriter stdout, TextWriter stderr)
    {
        if (outPath is null)
        {
            if (json)
            {
                stdout.WriteLine(JsonSerializer.Serialize(ApplyReporting.ToJson(result), CliJsonContext.Default.ApplyJsonReport));
            }
            else
            {
                ApplyReporting.WriteText(result, whatIf, stdout);
            }

            return;
        }

        try
        {
            // The drift task writes here as SYSTEM: inside the product data folder the
            // directory is kept administrator-only and link-free before the write.
            string? directory = Path.GetDirectoryName(Path.GetFullPath(outPath));
            if (!string.IsNullOrEmpty(directory))
            {
                directories.EnsureSafeForWrite(directory);
            }

            File.WriteAllText(outPath, JsonSerializer.Serialize(ApplyReporting.ToJson(result), CliJsonContext.Default.ApplyJsonReport));
            stdout.WriteLine(string.Create(CultureInfo.InvariantCulture, $"Wrote remediation report to {outPath}"));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            stderr.WriteLine(string.Create(CultureInfo.InvariantCulture, $"Remediation ran but the report could not be written to '{outPath}': {ex.Message}"));
        }
    }

    private sealed record Options(
        Option<string> Profile,
        Option<string?> CatalogDir,
        Option<bool> IncludeDraft,
        Option<bool> WhatIf,
        Option<bool> NoRestorePoint,
        Option<bool> AllowAdvanced,
        Option<bool> AllowBreaking,
        Option<bool> RestartExplorer,
        Option<bool> UserScope,
        Option<bool> IfBuildChanged,
        Option<bool> Json,
        Option<string?> Out)
    {
        public void AddTo(Command command)
        {
            ArgumentNullException.ThrowIfNull(command);
            command.Options.Add(Profile);
            command.Options.Add(CatalogDir);
            command.Options.Add(IncludeDraft);
            command.Options.Add(WhatIf);
            command.Options.Add(NoRestorePoint);
            command.Options.Add(AllowAdvanced);
            command.Options.Add(AllowBreaking);
            command.Options.Add(RestartExplorer);
            command.Options.Add(UserScope);
            command.Options.Add(IfBuildChanged);
            command.Options.Add(Json);
            command.Options.Add(Out);
        }
    }
}
