// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using OpenTheWindows.Core.Engine;

namespace OpenTheWindows.Core.Reports;

/// <summary>Writes a scan report as a single self-contained HTML file (see <see cref="HtmlReportPage"/>).</summary>
public sealed class HtmlReportWriter : IReportWriter
{
    /// <inheritdoc />
    public string Extension => "html";

    /// <inheritdoc />
    public void Write(ScanReport report, Stream destination)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(destination);

        ReportDocument document = ReportProjection.From(report);
        ReportSummary summary = document.Summary;
        HtmlReportPage page = new HtmlReportPage("Scan report")
            .AppendFacts($"Profile <strong>{HtmlReportPage.Encode(document.Profile)}</strong>", report.At, report.Os)
            .AppendCounts(
                new("Total", summary.Total, string.Empty, InBar: false),
                new("Compliant", summary.Compliant, "compliant"),
                new("Drift", summary.Drift, "drift"),
                new("Managed", summary.Managed, "managed"),
                new("Not applicable", summary.NotApplicable, "muted", InBar: false),
                new("Unknown", summary.Unknown, "none"))
            .Append(summary.IsCompliant
                ? "<p>No setting has drifted from the profile.</p>\n"
                : "<p>“Drift” means this PC does not have the value the profile asks for.</p>\n");

        AppendResults(page, document.Results);
        page.WriteTo(destination);
    }

    private static void AppendResults(HtmlReportPage page, IReadOnlyList<ReportEntry> results)
    {
        page.BeginTable("Id", "State", "Risk", "Actions");
        foreach (ReportEntry entry in results)
        {
            page.Append($"<tr><td>{HtmlReportPage.Encode(entry.Id)}</td>")
                .Append($"<td class=\"{StateClass(entry.State)}\">{HtmlReportPage.Encode(entry.State)}</td>")
                .Append($"<td>{HtmlReportPage.Encode(entry.Risk)}</td>")
                .Append($"<td>{Actions(entry.Actions)}</td></tr>\n");
        }

        page.EndTable();
    }

    private static string Actions(IReadOnlyList<ReportAction> actions) => actions.Count == 0
        ? "<span class=\"muted\">—</span>"
        : string.Join("<br>\n", actions.Select(action => HtmlReportPage.Encode(
            $"{action.Kind}: {action.State} (actual {action.Actual}, desired {action.Desired})")));

    private static string StateClass(string state) => state switch
    {
        "Drift" => "drift",
        "Compliant" => "compliant",
        "Managed" => "managed",
        _ => "muted",
    };
}
