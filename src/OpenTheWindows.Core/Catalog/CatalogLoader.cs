// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Text.Json;
using OpenTheWindows.Core.Model;

namespace OpenTheWindows.Core.Catalog;

/// <summary>
/// Loads catalog documents (embedded built-in files, operator directories),
/// validates each against the JSON Schema and the structural rules, and
/// produces a <see cref="TweakCatalog"/>. Never throws for catalog content
/// problems; they are reported as <see cref="CatalogIssue"/>s.
/// </summary>
public static class CatalogLoader
{
    /// <summary>Logical name prefix of embedded catalog files.</summary>
    public const string EmbeddedPrefix = "catalog/";

    /// <summary>Logical name of the embedded JSON Schema.</summary>
    public const string SchemaResourceName = "catalog/schema/tweak.schema.json";

    private static readonly EmbeddedDocumentSet Embedded = new(EmbeddedPrefix, SchemaResourceName, "catalog schema");

    /// <summary>The embedded schema text (for tooling and tests).</summary>
    public static string SchemaText => Embedded.SchemaText;

    /// <summary>Loads and validates the catalog embedded in this assembly.</summary>
    public static CatalogLoadResult LoadBuiltIn() => Load(BuiltInSources());

    /// <summary>
    /// Loads the built-in catalog plus every <c>*.json</c> file under
    /// <paramref name="directory"/> (recursive). Directory entries override
    /// built-in entries with the same id; duplicates within the directory are errors.
    /// </summary>
    public static CatalogLoadResult LoadWithDirectory(string directory)
        => LoadWithDirectory(directory, static _ => []);

    /// <summary>
    /// As <see cref="LoadWithDirectory(string)"/>, but every directory file is first
    /// passed to <paramref name="gate"/> with the exact text that will be parsed; a file
    /// the gate rejects (for example an unsigned file under a signing policy) fails the
    /// load with the gate's issues. Verifying the parsed text itself means the file
    /// cannot be swapped between the check and its use.
    /// </summary>
    public static CatalogLoadResult LoadWithDirectory(string directory, Func<CatalogSource, IReadOnlyList<CatalogIssue>> gate)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        ArgumentNullException.ThrowIfNull(gate);
        if (!Directory.Exists(directory))
        {
            return new CatalogLoadResult(null,
            [
                new CatalogIssue(CatalogIssueSeverity.Error, directory, string.Empty, "directory-missing",
                    $"Catalog directory '{directory}' does not exist."),
            ]);
        }

        List<CatalogSource> sources = [.. BuiltInSources()];
        List<CatalogIssue> rejected = [];
        foreach (string file in Directory.EnumerateFiles(directory, "*" + EmbeddedDocumentSet.JsonExtension, SearchOption.AllDirectories)
                     .Order(StringComparer.OrdinalIgnoreCase))
        {
            var source = new CatalogSource(file, File.ReadAllText(file), CatalogOrigin.Override);
            IReadOnlyList<CatalogIssue> issues = gate(source);
            if (issues.Count > 0)
            {
                rejected.AddRange(issues);
                continue;
            }

            sources.Add(source);
        }

        return rejected.Count > 0 ? new CatalogLoadResult(null, rejected) : Load(sources);
    }

    /// <summary>Loads and validates arbitrary sources (tests, custom hosts).</summary>
    public static CatalogLoadResult Load(IEnumerable<CatalogSource> sources)
    {
        ArgumentNullException.ThrowIfNull(sources);

        List<CatalogIssue> issues = [];
        Dictionary<TweakId, (TweakDefinition Definition, CatalogSource Source)> merged = [];
        List<TweakId> order = [];

        foreach (CatalogSource source in sources)
        {
            IReadOnlyList<TweakDefinition>? entries = Parse(source, issues);
            if (entries is null)
            {
                continue;
            }

            foreach (TweakDefinition entry in entries)
            {
                if (merged.TryGetValue(entry.Id, out (TweakDefinition Definition, CatalogSource Source) existing))
                {
                    if (existing.Source.Origin < source.Origin)
                    {
                        // Operator override replaces the built-in entry.
                        merged[entry.Id] = (entry, source);
                        continue;
                    }

                    issues.Add(new CatalogIssue(CatalogIssueSeverity.Error, source.Name, entry.Id.Value, "unique-id",
                        $"Duplicate id '{entry.Id}' (already defined in {existing.Source.Name})."));
                    continue;
                }

                merged[entry.Id] = (entry, source);
                order.Add(entry.Id);
            }
        }

        List<TweakDefinition> all = [.. order.Select(id => merged[id].Definition)];
        issues.AddRange(CatalogValidator.Validate(all, e => merged[e.Id].Source.Name));

        bool hasErrors = issues.Any(i => i.Severity == CatalogIssueSeverity.Error);
        return new CatalogLoadResult(hasErrors ? null : new TweakCatalog(all), issues);
    }

    /// <summary>Validates one document's JSON against the schema only (no structural rules).</summary>
    public static IReadOnlyList<CatalogIssue> ValidateSchema(CatalogSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        List<CatalogIssue> issues = [];
        Embedded.Validate(source.Name, source.Json, issues);
        return issues;
    }

    private static IEnumerable<CatalogSource> BuiltInSources()
        => Embedded.Names.Select(n => new CatalogSource(n, EmbeddedDocumentSet.Read(n), CatalogOrigin.BuiltIn));

    private static IReadOnlyList<TweakDefinition>? Parse(CatalogSource source, List<CatalogIssue> issues)
    {
        if (!Embedded.Validate(source.Name, source.Json, issues))
        {
            return null;
        }

        try
        {
            CatalogDocument? document = JsonSerializer.Deserialize(source.Json, CatalogJsonContext.Default.CatalogDocument);
            if (document is null)
            {
                issues.Add(new CatalogIssue(CatalogIssueSeverity.Error, source.Name, string.Empty, "json", "Document is null."));
                return null;
            }

            return document.Entries;
        }
        catch (JsonException ex)
        {
            issues.Add(new CatalogIssue(CatalogIssueSeverity.Error, source.Name, ex.Path ?? string.Empty, "json", ex.Message));
            return null;
        }
    }
}
