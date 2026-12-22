// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Reflection;
using System.Text.Json;
using Json.Schema;

namespace OpenTheWindows.Core.Catalog;

/// <summary>
/// One family of JSON documents embedded in this assembly (catalog, profiles or
/// baselines) together with the schema that governs it: lists and reads the embedded
/// files, parses JSON forgivingly, and validates a document, reporting every failure
/// as a <see cref="CatalogIssue"/> rather than throwing. Shared so the loaders do not
/// each carry a copy of it.
/// </summary>
internal sealed class EmbeddedDocumentSet
{
    /// <summary>File extension of every document in a set.</summary>
    public const string JsonExtension = ".json";

    /// <summary>Folder that holds the schemas; its files are never documents.</summary>
    private const string SchemaFolder = "catalog/schema/";

    private static readonly Assembly Assembly = typeof(EmbeddedDocumentSet).Assembly;

    private static readonly JsonDocumentOptions DocumentOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    private readonly string _prefix;
    private readonly Lazy<string> _schemaText;
    private readonly string _schemaLabel;
    private readonly Lazy<JsonSchema> _schema;

    /// <summary>Describes a set; nothing is read until it is needed.</summary>
    /// <param name="prefix">Logical name prefix of the embedded files, e.g. "profiles/".</param>
    /// <param name="schemaResourceName">Logical name of the embedded JSON Schema.</param>
    /// <param name="schemaLabel">Human label used in findings, e.g. "profile schema".</param>
    public EmbeddedDocumentSet(string prefix, string schemaResourceName, string schemaLabel)
    {
        _prefix = prefix;
        _schemaText = new Lazy<string>(() => Read(schemaResourceName));
        _schemaLabel = schemaLabel;
        _schema = new Lazy<JsonSchema>(() => JsonSchema.FromText(SchemaText));
    }

    /// <summary>The embedded schema text.</summary>
    public string SchemaText => _schemaText.Value;

    /// <summary>Logical names of the embedded documents, sorted.</summary>
    public IEnumerable<string> Names
        => ManifestNames().Keys
            .Where(n => n.StartsWith(_prefix, StringComparison.Ordinal)
                && n.EndsWith(JsonExtension, StringComparison.Ordinal)
                && !n.StartsWith(SchemaFolder, StringComparison.Ordinal))
            .Order(StringComparer.Ordinal);

    /// <summary>Ids (file names without prefix and extension) of the embedded documents, sorted.</summary>
    public IReadOnlyList<string> ListIds()
        => [.. Names.Select(n => n[_prefix.Length..^JsonExtension.Length]).Order(StringComparer.Ordinal)];

    /// <summary>The logical name of the embedded document called <paramref name="id"/>, or null when there is none.</summary>
    public string? FindName(string id)
    {
        string name = _prefix + id + JsonExtension;
        return Names.Contains(name, StringComparer.Ordinal) ? name : null;
    }

    /// <summary>Reads the text of an embedded resource by its forward-slash logical name.</summary>
    public static string Read(string logicalName)
    {
        string actualName = ManifestNames().GetValueOrDefault(logicalName, logicalName);
        using Stream stream = Assembly.GetManifestResourceStream(actualName)
            ?? throw new InvalidOperationException($"Embedded resource '{logicalName}' is missing.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    /// <summary>
    /// Parses <paramref name="json"/> and checks it against the schema. Returns
    /// <see langword="false"/>, with the reasons in <paramref name="issues"/>, when it is
    /// not valid JSON (rule <c>json</c>) or does not conform (rule <c>schema</c>).
    /// </summary>
    public bool Validate(string sourceName, string json, List<CatalogIssue> issues)
    {
        ArgumentNullException.ThrowIfNull(issues);
        try
        {
            using var document = JsonDocument.Parse(json, DocumentOptions);
            return SchemaEvaluation.Validate(_schema.Value, document.RootElement, sourceName, _schemaLabel, issues);
        }
        catch (JsonException ex)
        {
            issues.Add(new CatalogIssue(CatalogIssueSeverity.Error, sourceName, ex.Path ?? string.Empty, "json", ex.Message));
            return false;
        }
        catch (Exception ex) when (ex is FormatException or InvalidOperationException)
        {
            // Valid JSON that .NET cannot represent: a number beyond decimal's range, or
            // text with half of a surrogate pair. The schema library throws on both.
            issues.Add(new CatalogIssue(CatalogIssueSeverity.Error, sourceName, string.Empty, "json",
                $"The document holds a number or text that cannot be read: {ex.Message}"));
            return false;
        }
    }

    /// <summary>
    /// Maps the normalized logical name (forward slashes) to the actual manifest name.
    /// MSBuild's <c>%(RecursiveDir)</c> yields backslashes on Windows, so the embedded
    /// names contain a backslash before the file name; callers use forward-slash logical
    /// names such as "catalog/privacy/file.json".
    /// </summary>
    private static Dictionary<string, string> ManifestNames()
        => Assembly.GetManifestResourceNames().ToDictionary(n => n.Replace('\\', '/'), n => n, StringComparer.Ordinal);
}
