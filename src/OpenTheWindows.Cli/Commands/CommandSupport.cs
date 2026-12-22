// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.CommandLine;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using OpenTheWindows.Core;
using OpenTheWindows.Core.Abstractions;
using OpenTheWindows.Core.Catalog;
using OpenTheWindows.Core.Diagnostics;
using OpenTheWindows.Core.Engine;
using OpenTheWindows.Core.Model;
using OpenTheWindows.Core.Profiles;

namespace OpenTheWindows.Cli.Commands;

/// <summary>
/// Shared command preconditions and option factories, so the read (scan) and
/// write (apply/revert) commands do not repeat the platform check, profile
/// resolution or the common option declarations.
/// </summary>
internal static class CommandSupport
{
    /// <summary>
    /// Runs the shared preamble of a profile command: supported platform and a
    /// loadable catalog. Also yields the machine facts so the caller can resolve
    /// a profile. On failure writes the reason and yields the exit code.
    /// </summary>
    public static bool TryResolveProfileCatalog(
        CliServices services,
        ParseResult parseResult,
        Option<string?> catalogDirOption,
        TextWriter stderr,
        out TweakCatalog catalog,
        out OperatingSystemFacts facts,
        out int exitCode)
    {
        catalog = null!;

        if (!IsSupported(services.Doctor, stderr, out exitCode, out facts))
        {
            return false;
        }

        CatalogLoadResult loaded = services.LoadCatalog(parseResult.GetValue(catalogDirOption));
        if (loaded.Catalog is null)
        {
            foreach (CatalogIssue issue in loaded.Errors)
            {
                stderr.WriteLine(issue.ToString());
            }

            stderr.WriteLine("Catalog failed validation; run 'otw catalog validate' for details.");
            exitCode = ExitCodes.Error;
            return false;
        }

        catalog = loaded.Catalog;
        exitCode = ExitCodes.Success;
        return true;
    }

    /// <summary>
    /// Emits a report: to <paramref name="outPath"/> (printing a "Wrote … to …"
    /// line) when given, otherwise to <paramref name="stdout"/> as UTF-8 text.
    /// <paramref name="write"/> renders the report to the supplied stream.
    /// </summary>
    public static void EmitReport(string extension, string? outPath, TextWriter stdout, Action<Stream> write)
    {
        ArgumentNullException.ThrowIfNull(write);
        if (outPath is not null)
        {
            using FileStream file = File.Create(outPath);
            write(file);
            stdout.WriteLine(string.Create(CultureInfo.InvariantCulture, $"Wrote {extension} report to {outPath}"));
            return;
        }

        using var buffer = new MemoryStream();
        write(buffer);
        stdout.Write(Encoding.UTF8.GetString(buffer.ToArray()));
        stdout.WriteLine();
    }

    /// <summary>Loads an EC key (public or private) from a PEM file, or reports why it could not and returns null.</summary>
    public static ECDsa? LoadEcKey(string pemPath, TextWriter stderr)
    {
        if (!File.Exists(pemPath))
        {
            stderr.WriteLine(string.Create(CultureInfo.InvariantCulture, $"Key file '{pemPath}' does not exist."));
            return null;
        }

        var created = ECDsa.Create();
        try
        {
            created.ImportFromPem(File.ReadAllText(pemPath));
        }
        catch (Exception ex) when (ex is ArgumentException or CryptographicException)
        {
            created.Dispose();
            stderr.WriteLine(string.Create(CultureInfo.InvariantCulture, $"Could not read an EC key from '{pemPath}': {ex.Message}"));
            return null;
        }

        return created;
    }

    /// <summary>
    /// Selects the entries a scan/apply run operates on and the run/report label.
    /// <c>--only &lt;id&gt;</c> wins and picks that entry plus the entries it depends on
    /// (regardless of level or status), since a dependency is a requirement the
    /// planner enforces. Otherwise <paramref name="profileValue"/> is resolved as, in
    /// order: a built-in level name (<c>basic</c>..<c>paranoid</c>, applied uniformly
    /// with <paramref name="includeDraft"/>); a built-in profile id or a path to a
    /// profile <c>.json</c> file (resolved through <see cref="ProfileResolver"/>,
    /// which honors the profile's own dials, include/exclude, risk gate and draft
    /// setting). On an unknown or unloadable value it writes the reason and yields
    /// <paramref name="unknownProfileExit"/>.
    /// When <paramref name="profileValue"/> is a file and <paramref name="policy"/>
    /// requires signed profiles, the file must carry a valid signature from a key in
    /// <paramref name="trustedKeys"/> or the selection is refused. Built-in
    /// ids and level names are never subject to that check.
    /// </summary>
    public static bool TrySelectEntries(
        TweakCatalog catalog,
        OperatingSystemFacts facts,
        string? profileValue,
        string? onlyId,
        bool includeDraft,
        ProfilePolicy policy,
        ITrustedKeySource trustedKeys,
        int unknownProfileExit,
        TextWriter stderr,
        out IReadOnlyList<TweakDefinition> entries,
        out string label,
        out int exitCode,
        out Profile? profile)
    {
        ArgumentNullException.ThrowIfNull(policy);
        ArgumentNullException.ThrowIfNull(catalog);
        entries = [];
        label = string.Empty;
        exitCode = ExitCodes.Success;
        profile = null;

        if (!string.IsNullOrEmpty(onlyId))
        {
            TweakDefinition? entry = catalog.Entries.FirstOrDefault(e => string.Equals(e.Id.Value, onlyId, StringComparison.Ordinal));
            if (entry is null)
            {
                stderr.WriteLine(string.Create(CultureInfo.InvariantCulture, $"No catalog entry with id '{onlyId}'."));
                exitCode = unknownProfileExit;
                return false;
            }

            entries = WithDependencies(catalog, entry, facts);
            label = string.Create(CultureInfo.InvariantCulture, $"only:{onlyId}");
            return true;
        }

        string value = profileValue ?? string.Empty;
        if (string.IsNullOrEmpty(value))
        {
            stderr.WriteLine("Option '--profile' is required unless '--only <id>' is given.");
            exitCode = unknownProfileExit;
            return false;
        }

        if (NamedProfile.TryResolve(value, out Level level))
        {
            entries = NamedProfile.Select(catalog, level, includeDraft);
            label = value;
            return true;
        }

        return TryResolveProfileEntries(catalog, facts, value, policy, trustedKeys, unknownProfileExit, stderr, out entries, out label, out exitCode, out profile);
    }

    /// <summary>
    /// <paramref name="entry"/> preceded by every entry it (transitively) depends on, in
    /// catalog order, so a single-entry run satisfies its own requirements. An entry that does
    /// not apply to this edition or build brings in nothing: it will be reported not applicable,
    /// and its dependencies must not be applied on its behalf.
    /// </summary>
    private static List<TweakDefinition> WithDependencies(TweakCatalog catalog, TweakDefinition entry, OperatingSystemFacts facts)
    {
        HashSet<TweakId> needed = [entry.Id];
        Queue<TweakDefinition> pending = new([entry]);
        while (pending.TryDequeue(out TweakDefinition? current))
        {
            if (!current.AppliesTo.Matches(facts))
            {
                continue;
            }

            foreach (TweakDefinition dependency in catalog.Entries.Where(e => current.DependsOn.Contains(e.Id) && needed.Add(e.Id)))
            {
                pending.Enqueue(dependency);
            }
        }

        return [.. catalog.Entries.Where(e => needed.Contains(e.Id))];
    }

    /// <summary>Resolves a built-in profile id or a profile file through the profile engine, enforcing the signing policy for files.</summary>
    private static bool TryResolveProfileEntries(
        TweakCatalog catalog,
        OperatingSystemFacts facts,
        string value,
        ProfilePolicy policy,
        ITrustedKeySource trustedKeys,
        int unknownProfileExit,
        TextWriter stderr,
        out IReadOnlyList<TweakDefinition> entries,
        out string label,
        out int exitCode,
        out Profile? profile)
    {
        entries = [];
        label = string.Empty;
        exitCode = ExitCodes.Success;
        profile = null;

        ProfileLoadResult? loaded;
        if (File.Exists(value))
        {
            // Read once: the signature is checked over exactly the text that is then parsed,
            // so the file cannot be swapped between verification and use.
            if (!TryReadProfileText(value, stderr, out string text)
                || !EnforceSigningPolicy(value, text, policy, trustedKeys, stderr))
            {
                exitCode = unknownProfileExit;
                return false;
            }

            loaded = ProfileLoader.LoadText(value, text);
        }
        else
        {
            loaded = ProfileLoader.TryLoadBuiltIn(value);
        }

        if (loaded is null)
        {
            stderr.WriteLine(string.Create(CultureInfo.InvariantCulture,
                $"Unknown profile '{value}'. Use a level ({string.Join(", ", NamedProfile.Names)}), a built-in profile id " +
                $"({string.Join(", ", ProfileLoader.BuiltInIds)}), or a path to a profile .json file."));
            exitCode = unknownProfileExit;
            return false;
        }

        if (loaded.Profile is null)
        {
            foreach (CatalogIssue issue in loaded.Errors)
            {
                stderr.WriteLine(issue.ToString());
            }

            stderr.WriteLine(string.Create(CultureInfo.InvariantCulture, $"Profile '{value}' failed to load."));
            exitCode = unknownProfileExit;
            return false;
        }

        profile = loaded.Profile;
        entries = ProfileResolver.Resolve(loaded.Profile, catalog, facts);
        label = loaded.Profile.Id;
        return true;
    }

    private static bool TryReadProfileText(string path, TextWriter stderr, out string text)
    {
        try
        {
            text = File.ReadAllText(path);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            stderr.WriteLine(string.Create(CultureInfo.InvariantCulture, $"Could not read profile file '{path}': {ex.Message}"));
            text = string.Empty;
            return false;
        }
    }

    /// <summary>
    /// Applies <see cref="ProfilePolicy.RequireSignedProfiles"/> to a profile file's
    /// already-read <paramref name="text"/>: returns true when it may be used, or false
    /// (writing the reason) when the policy is on and the text is unsigned or not signed
    /// by a trusted key.
    /// </summary>
    private static bool EnforceSigningPolicy(
        string profilePath, string text, ProfilePolicy policy, ITrustedKeySource trustedKeys, TextWriter stderr)
    {
        IReadOnlyList<CatalogIssue> issues = ProfileTrust.Enforce(profilePath, text, policy, trustedKeys);
        if (issues.Count == 0)
        {
            return true;
        }

        foreach (CatalogIssue issue in issues)
        {
            stderr.WriteLine(issue.ToString());
        }

        stderr.WriteLine(string.Create(CultureInfo.InvariantCulture,
            $"Refusing profile file '{profilePath}': policy {ProfilePolicy.RequireSignedProfilesValueName} requires a trusted signature."));
        return false;
    }

    /// <summary>
    /// Shared preamble for an elevated command: yields the output and error writers, then
    /// checks the platform is supported and the process holds an elevated token. On failure
    /// writes the reason and yields the exit code (unsupported platform or elevation required).
    /// <paramref name="action"/> is the full phrase naming the operation, e.g.
    /// "Registering the Event Log source".
    /// </summary>
    public static bool TryBeginElevated(
        CliServices services, ParseResult parseResult, string action,
        out TextWriter stdout, out TextWriter stderr, out int exitCode)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(parseResult);

        stdout = parseResult.InvocationConfiguration.Output;
        stderr = parseResult.InvocationConfiguration.Error;

        if (!IsSupported(services.Doctor, stderr, out exitCode))
        {
            return false;
        }

        if (!services.Elevation.IsElevated)
        {
            stderr.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{action} needs an elevated token. Re-run from an elevated prompt."));
            exitCode = ExitCodes.ElevationRequired;
            return false;
        }

        return true;
    }

    /// <summary>
    /// Shared preamble for a read-only command: yields the output and error writers and checks
    /// the platform is supported; on failure writes the reason and yields the exit code.
    /// </summary>
    public static bool TryBeginSupported(
        CliServices services, ParseResult parseResult, out TextWriter stdout, out TextWriter stderr, out int exitCode)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(parseResult);
        stdout = parseResult.InvocationConfiguration.Output;
        stderr = parseResult.InvocationConfiguration.Error;
        return IsSupported(services.Doctor, stderr, out exitCode);
    }

    /// <summary>Returns whether the platform is supported; on failure writes the reason and yields the exit code.</summary>
    public static bool IsSupported(DoctorService doctor, TextWriter stderr, out int exitCode)
        => IsSupported(doctor, stderr, out exitCode, out _);

    /// <summary>As <see cref="IsSupported(DoctorService, TextWriter, out int)"/>, also yielding the machine facts.</summary>
    public static bool IsSupported(DoctorService doctor, TextWriter stderr, out int exitCode, out OperatingSystemFacts facts)
    {
        ArgumentNullException.ThrowIfNull(doctor);
        SystemReport support = doctor.Run();
        facts = support.OperatingSystem;
        if (support.Status != SupportStatus.Supported)
        {
            stderr.WriteLine(string.Create(CultureInfo.InvariantCulture, $"Unsupported platform ({support.Status}); see 'otw doctor'."));
            exitCode = ExitCodes.UnsupportedPlatform;
            return false;
        }

        exitCode = ExitCodes.Success;
        return true;
    }

    /// <summary>The shared <c>--profile</c> option (required unless <c>--only</c> is given).</summary>
    public static Option<string> ProfileOption() => new("--profile")
    {
        Description = "A level (" + string.Join("|", NamedProfile.Names)
            + "), a built-in profile id (see 'otw profile list'), or a path to a profile .json file "
            + "(required unless --only is given).",
    };

    /// <summary>The shared <c>--catalog-dir</c> option.</summary>
    public static Option<string?> CatalogDirOption() => new("--catalog-dir")
    {
        Description = "Directory of additional catalog JSON files; entries override built-in ones by id.",
    };

    /// <summary>The shared <c>--include-draft</c> option.</summary>
    public static Option<bool> IncludeDraftOption() => new("--include-draft")
    {
        Description = "Include Draft entries (verified-only by default). Applies to level profiles; a named profile carries its own draft setting.",
    };

    /// <summary>The shared <c>--only</c> option: restrict the run to a single entry id.</summary>
    public static Option<string?> OnlyOption() => new("--only")
    {
        Description = "Operate on only the entry with this exact id (ignores the profile selection; includes Draft). Used for per-entry verification.",
    };
}
