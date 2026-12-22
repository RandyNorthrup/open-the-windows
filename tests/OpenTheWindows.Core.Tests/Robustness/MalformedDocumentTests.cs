// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Text.Json;
using OpenTheWindows.Core.Audit;
using OpenTheWindows.Core.Catalog;
using OpenTheWindows.Core.Journal;
using OpenTheWindows.Core.Profiles;
using OpenTheWindows.Core.Tests.Journal;

namespace OpenTheWindows.Core.Tests.Robustness;

/// <summary>
/// Fuzzes the parsers of files that can come from someone else (a profile, baseline or
/// catalog on a network share, a journal on disk). However the text is damaged, a loader
/// must answer with a result: either a document, or an error that says what is wrong.
/// </summary>
public sealed class MalformedDocumentTests
{
    private const uint Cases = 600;

    [Fact]
    public void Damaged_profiles_are_reported_and_never_throw()
        => Fuzz("profiles/home.json", static text =>
        {
            ProfileLoadResult result = ProfileLoader.LoadText("damaged.json", text);
            return result.IsValid || result.Errors.Any();
        });

    [Fact]
    public void Damaged_baselines_are_reported_and_never_throw()
        => Fuzz("baselines/ms-baseline-25h2.json", static text =>
        {
            BaselineLoadResult result = BaselineLoader.LoadText("damaged.json", text);
            return result.Baseline is not null || result.Issues.Any(i => i.Severity == CatalogIssueSeverity.Error);
        });

    [Fact]
    public void Damaged_catalog_files_are_reported_and_never_throw()
        => Fuzz("catalog/shell/settings-and-widgets.json", static text =>
        {
            CatalogLoadResult result = CatalogLoader.Load([new CatalogSource("damaged.json", text, CatalogOrigin.Override)]);
            return result.IsValid || result.Errors.Any();
        });

    [Fact]
    public void Damaged_journals_are_refused_or_fail_verification()
    {
        JournalRecord original = JournalSerializerTests.Record();
        original.Hash = JournalSerializer.ComputeHash(original);
        string journal = JournalSerializer.Serialize(original);

        FuzzText(journal, text =>
        {
            JournalRecord record;
            try
            {
                record = JournalSerializer.Deserialize(text);
            }
            catch (Exception ex) when (ex is JsonException or ArgumentException or NotSupportedException)
            {
                // The journal store lists a file that fails this way as unreadable.
                return true;
            }

            Assert.All(record.Entries, e => Assert.DoesNotContain(null, e.Actions));
            return !JournalSerializer.VerifyHash(record)
                || string.Equals(JournalSerializer.Serialize(record), journal, StringComparison.Ordinal);
        });
    }

    private static void Fuzz(string resource, Func<string, bool> holds) => FuzzText(EmbeddedDocumentSet.Read(resource), holds);

    private static void FuzzText(string valid, Func<string, bool> holds)
    {
        for (uint seed = 0; seed < Cases; seed++)
        {
            string text = new DocumentMutator(seed).Mutate(valid);
            Exception? thrown = null;
            bool held = false;
            try
            {
                held = holds(text);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                thrown = ex;
            }

            Assert.True(held, $"Seed {seed}: {thrown?.ToString() ?? "no error was reported"}{Environment.NewLine}{text}");
        }
    }
}
