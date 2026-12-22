// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.CommandLine;
using OpenTheWindows.Core;
using OpenTheWindows.Core.Abstractions;
using OpenTheWindows.Core.Catalog;
using OpenTheWindows.Core.Profiles;

namespace OpenTheWindows.Cli.Commands;

/// <summary>
/// The options shared by every profile command (scan and apply): the profile
/// name, an optional catalog override directory, the Draft toggle and the
/// single-entry <c>--only</c> selector. Composed by each command's option set so
/// the declarations live in one place.
/// </summary>
internal sealed class CommonProfileOptions
{
    public Option<string> Profile { get; } = CommandSupport.ProfileOption();

    public Option<string?> CatalogDir { get; } = CommandSupport.CatalogDirOption();

    public Option<bool> IncludeDraft { get; } = CommandSupport.IncludeDraftOption();

    public Option<string?> Only { get; } = CommandSupport.OnlyOption();

    public void AddTo(Command command)
    {
        ArgumentNullException.ThrowIfNull(command);
        command.Options.Add(Profile);
        command.Options.Add(CatalogDir);
        command.Options.Add(IncludeDraft);
        command.Options.Add(Only);
    }

    /// <summary>
    /// Resolves the entries these options select, under this machine's profile policy
    /// (see <see cref="CommandSupport.TrySelectEntries"/>).
    /// </summary>
    public bool TrySelectEntries(
        CliServices services,
        ParseResult parseResult,
        TweakCatalog catalog,
        OperatingSystemFacts facts,
        TextWriter stderr,
        out IReadOnlyList<TweakDefinition> entries,
        out string label,
        out int exitCode,
        out Profile? profile)
        => CommandSupport.TrySelectEntries(
            catalog, facts, parseResult.GetValue(Profile), parseResult.GetValue(Only), parseResult.GetValue(IncludeDraft),
            ProfilePolicy.Read(services.CreateRegistryReader()), services.CreateTrustedKeys(), ExitCodes.InvalidInput, stderr,
            out entries, out label, out exitCode, out profile);
}
