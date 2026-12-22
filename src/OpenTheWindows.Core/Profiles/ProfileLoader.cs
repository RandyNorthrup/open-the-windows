// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Text.Json;
using OpenTheWindows.Core.Catalog;

namespace OpenTheWindows.Core.Profiles;

/// <summary>
/// Loads profile documents (the embedded built-ins or an operator file),
/// validates each against the profile JSON Schema, and produces a
/// <see cref="Profile"/>. Never throws for profile content problems; they are
/// reported as <see cref="CatalogIssue"/>s on the <see cref="ProfileLoadResult"/>.
/// Structural checks that need the catalog (unknown include/exclude ids,
/// built-ins never Breaking) live in <see cref="ProfileValidator"/>.
/// </summary>
public static class ProfileLoader
{
    /// <summary>Logical name of the embedded profile JSON Schema.</summary>
    public const string SchemaResourceName = "catalog/schema/profile.schema.json";

    /// <summary>Logical name prefix of the embedded built-in profile files.</summary>
    public const string EmbeddedPrefix = "profiles/";

    private static readonly EmbeddedDocumentSet Embedded = new(EmbeddedPrefix, SchemaResourceName, "profile schema");

    /// <summary>The embedded schema text (for tooling and tests).</summary>
    public static string SchemaText => Embedded.SchemaText;

    /// <summary>Ids of the embedded built-in profiles, sorted.</summary>
    public static IReadOnlyList<string> BuiltInIds
        => Embedded.ListIds();

    /// <summary>Loads and validates every embedded built-in profile, sorted by file name.</summary>
    public static IReadOnlyList<ProfileLoadResult> LoadBuiltIns()
        => [.. Embedded.Names.Select(name => LoadText(name, EmbeddedDocumentSet.Read(name)))];

    /// <summary>
    /// Loads and validates the embedded built-in profile whose id is
    /// <paramref name="id"/>. Returns <see langword="null"/> when no built-in has
    /// that id.
    /// </summary>
    public static ProfileLoadResult? TryLoadBuiltIn(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        return Embedded.FindName(id) is { } name
            ? LoadText(name, EmbeddedDocumentSet.Read(name))
            : null;
    }

    /// <summary>Loads and validates a profile from a file on disk.</summary>
    public static ProfileLoadResult LoadFile(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (!File.Exists(path))
        {
            return new ProfileLoadResult(null,
            [
                new CatalogIssue(CatalogIssueSeverity.Error, path, string.Empty, "file-missing",
                    $"Profile file '{path}' does not exist."),
            ]);
        }

        return LoadText(path, File.ReadAllText(path));
    }

    /// <summary>Loads and validates a profile from its JSON text.</summary>
    public static ProfileLoadResult LoadText(string sourceName, string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceName);
        ArgumentNullException.ThrowIfNull(json);

        List<CatalogIssue> issues = [];
        if (!Embedded.Validate(sourceName, json, issues))
        {
            return new ProfileLoadResult(null, issues);
        }

        try
        {
            Profile? profile = JsonSerializer.Deserialize(json, ProfileJsonContext.Default.Profile);
            if (profile is null)
            {
                issues.Add(new CatalogIssue(CatalogIssueSeverity.Error, sourceName, string.Empty, "json", "Profile document is null."));
                return new ProfileLoadResult(null, issues);
            }

            if (profile.SchemaVersion != Profile.CurrentSchemaVersion)
            {
                issues.Add(new CatalogIssue(CatalogIssueSeverity.Error, sourceName, "/schemaVersion", "schema-version",
                    $"Unsupported profile schemaVersion {profile.SchemaVersion}; this build understands {Profile.CurrentSchemaVersion}."));
                return new ProfileLoadResult(null, issues);
            }

            return new ProfileLoadResult(profile, issues);
        }
        catch (JsonException ex)
        {
            issues.Add(new CatalogIssue(CatalogIssueSeverity.Error, sourceName, ex.Path ?? string.Empty, "json", ex.Message));
            return new ProfileLoadResult(null, issues);
        }
    }
}
