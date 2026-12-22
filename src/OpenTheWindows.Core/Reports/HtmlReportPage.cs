// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Net;
using System.Text;
using OpenTheWindows.Core.Abstractions;

namespace OpenTheWindows.Core.Reports;

/// <summary>
/// The page the scan and audit reports share: heading, machine facts, count tiles, a
/// proportional bar and tables, in one self-contained file with inline CSS and no external
/// stylesheets, scripts, fonts or images, so it opens offline and can be archived as evidence.
/// Follows the reader's light or dark setting and prints. Deterministic (<c>\n</c> line endings).
/// </summary>
internal sealed class HtmlReportPage
{
    private const string Style = """
        :root{color-scheme:light dark;--bg:#f6f7f9;--card:#fff;--line:#dfe3e8;--text:#1b1b1b;--muted:#5c6470;--good:#0f7b0f;--bad:#b3261e;--warn:#8a6100;--none:#8b93a0}
        @media (prefers-color-scheme:dark){:root{--bg:#1c1e22;--card:#26292e;--line:#3a3f46;--text:#f2f3f5;--muted:#a9b1bc;--good:#6ccb5f;--bad:#ff99a4;--warn:#fce100;--none:#7d8590}}
        *{box-sizing:border-box}
        body{font-family:"Segoe UI",Arial,sans-serif;line-height:1.45;margin:0;background:var(--bg);color:var(--text)}
        main{max-width:1100px;margin:0 auto;padding:2rem 1.25rem}
        h1{font-size:1.6rem;margin:0 0 .25rem}
        h2{font-size:1.15rem;margin:2rem 0 .5rem}
        p{margin:.15rem 0}
        .score{font-size:2rem;font-weight:700;margin:1.25rem 0 0}
        .tiles{display:flex;flex-wrap:wrap;gap:.75rem;margin:1.25rem 0 .75rem}
        .tile{background:var(--card);border:1px solid var(--line);border-radius:8px;padding:.6rem 1rem;min-width:7.5rem}
        .tile b{display:block;font-size:1.6rem;line-height:1.2}
        .bar{display:flex;height:10px;border-radius:5px;overflow:hidden;background:var(--line);margin-bottom:1rem}
        .bar i{background:currentColor}
        .scroll{overflow-x:auto;background:var(--card);border:1px solid var(--line);border-radius:8px;margin:.75rem 0 1.5rem}
        table{border-collapse:collapse;width:100%;font-size:.92rem}
        th,td{padding:.5rem .75rem;text-align:left;vertical-align:top;border-bottom:1px solid var(--line);overflow-wrap:anywhere}
        th{color:var(--muted);font-weight:600;white-space:nowrap}
        tr:last-child td{border-bottom:0}
        .compliant,.pass{color:var(--good);font-weight:600}
        .drift,.fail{color:var(--bad);font-weight:600}
        .managed,.manual{color:var(--warn);font-weight:600}
        .muted{color:var(--muted)}
        .none{color:var(--none)}
        @media print{body{background:none}main{max-width:none;padding:0}.scroll{overflow:visible}tr{break-inside:avoid}.bar{print-color-adjust:exact}}
        """;

    private readonly StringBuilder _html = new();

    /// <summary>Starts a page named <paramref name="reportName"/> ("Scan report").</summary>
    public HtmlReportPage(string reportName)
    {
        string title = Encode($"{AppInfo.Title} — {reportName}");
        _html.Append("<!DOCTYPE html>\n<html lang=\"en\">\n<head>\n")
            .Append("<meta charset=\"utf-8\">\n")
            .Append("<meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">\n")
            .Append("<title>").Append(title).Append("</title>\n")
            .Append("<style>\n").Append(Style.ReplaceLineEndings("\n")).Append("\n</style>\n</head>\n<body>\n<main>\n")
            .Append("<h1>").Append(title).Append("</h1>\n");
    }

    /// <summary>Encodes text for use in the page.</summary>
    public static string Encode(string value) => WebUtility.HtmlEncode(value);

    /// <summary>Adds markup the caller has already encoded.</summary>
    public HtmlReportPage Append(string markup)
    {
        _html.Append(markup);
        return this;
    }

    /// <summary>Adds what was measured (<paramref name="subject"/> is markup), when, and on which Windows.</summary>
    public HtmlReportPage AppendFacts(string subject, DateTimeOffset at, OperatingSystemFacts os)
        => Append(string.Create(CultureInfo.InvariantCulture, $"<p class=\"muted\">{subject} · generated {at:u}</p>\n"))
            .Append($"<p class=\"muted\">{Encode(os.ProductName)} ({Encode(os.EditionId)}) build {Encode(os.FullBuild)} {Encode(os.Architecture)}</p>\n");

    /// <summary>Adds a tile per count and a bar of the counts that make up the result.</summary>
    public HtmlReportPage AppendCounts(params ReadOnlySpan<HtmlReportCount> counts)
    {
        StringBuilder bar = new();
        Append("<div class=\"tiles\">\n");
        foreach (HtmlReportCount count in counts)
        {
            Append(string.Create(CultureInfo.InvariantCulture, $"<div class=\"tile\"><b class=\"{count.CssClass}\">{count.Count}</b>{Encode(count.Label)}</div>\n"));
            if (count is { InBar: true, Count: > 0 })
            {
                bar.Append(CultureInfo.InvariantCulture, $"<i class=\"{count.CssClass}\" style=\"flex:{count.Count}\"></i>");
            }
        }

        // The tiles say the same in words, so the bar is decoration.
        return Append("</div>\n<div class=\"bar\" aria-hidden=\"true\">").Append(bar.ToString()).Append("</div>\n");
    }

    /// <summary>Opens a table with the given column headings.</summary>
    public HtmlReportPage BeginTable(params ReadOnlySpan<string> columns)
    {
        Append("<div class=\"scroll\"><table>\n<thead><tr>");
        foreach (string column in columns)
        {
            Append("<th scope=\"col\">").Append(Encode(column)).Append("</th>");
        }

        return Append("</tr></thead>\n<tbody>\n");
    }

    /// <summary>Closes the table <see cref="BeginTable"/> opened.</summary>
    public HtmlReportPage EndTable() => Append("</tbody>\n</table></div>\n");

    /// <summary>Finishes the page and writes it as UTF-8, leaving <paramref name="destination"/> open.</summary>
    public void WriteTo(Stream destination)
    {
        ArgumentNullException.ThrowIfNull(destination);
        Append("</main>\n</body>\n</html>\n");
        destination.Write(new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(_html.ToString()));
    }
}
