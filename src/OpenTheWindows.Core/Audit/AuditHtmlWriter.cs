// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Globalization;
using OpenTheWindows.Core.Reports;

namespace OpenTheWindows.Core.Audit;

/// <summary>
/// Writes an audit report as a single self-contained HTML file (see <see cref="HtmlReportPage"/>).
/// An executive summary (score and outcome counts) is followed by one table per severity present.
/// </summary>
public sealed class AuditHtmlWriter : IAuditReportWriter
{
    /// <inheritdoc />
    public string Extension => "html";

    /// <inheritdoc />
    public void Write(AuditReport report, Stream destination)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(destination);

        AuditSummary summary = report.Summary;
        HtmlReportPage page = new HtmlReportPage("Audit report")
            .AppendFacts($"Baseline <strong>{HtmlReportPage.Encode(report.BaselineTitle)}</strong> ({HtmlReportPage.Encode(report.BaselineId)})", report.At, report.Os)
            .Append(string.Create(CultureInfo.InvariantCulture, $"<p class=\"score\">Score: {report.Score} / 100</p>\n"))
            .Append("<p class=\"muted\">More severe rules count for more. Rules that do not apply, need a person to decide or could not be read are listed but do not change the score.</p>\n")
            .AppendCounts(
                new("Total", summary.Total, string.Empty, InBar: false),
                new("Pass", summary.Pass, "pass"),
                new("Fail", summary.Fail, "fail"),
                new("Not applicable", summary.NotApplicable, "muted", InBar: false),
                new("Manual", summary.Manual, "manual"),
                new("Unknown", summary.Unknown, "none"));

        foreach (IGrouping<BaselineSeverity, AuditRuleResult> group in report.Results.GroupBy(r => r.Severity).OrderBy(g => g.Key))
        {
            AppendGroup(page, group);
        }

        page.WriteTo(destination);
    }

    private static void AppendGroup(HtmlReportPage page, IGrouping<BaselineSeverity, AuditRuleResult> group)
    {
        page.Append($"<h2>{HtmlReportPage.Encode(BaselineSeverityText.Label(group.Key))}</h2>\n")
            .BeginTable("Rule", "Outcome", "Title", "Evidence");
        foreach (AuditRuleResult rule in group)
        {
            page.Append($"<tr><td>{HtmlReportPage.Encode(rule.RuleId)}</td>")
                .Append($"<td class=\"{OutcomeClass(rule.Outcome)}\">{rule.Outcome}</td>")
                .Append($"<td>{HtmlReportPage.Encode(rule.Title)}</td>")
                .Append($"<td>{HtmlReportPage.Encode(rule.Evidence)}</td></tr>\n");
        }

        page.EndTable();
    }

    private static string OutcomeClass(AuditOutcome outcome) => outcome switch
    {
        AuditOutcome.Fail => "fail",
        AuditOutcome.Pass => "pass",
        AuditOutcome.Manual => "manual",
        _ => "muted",
    };
}
