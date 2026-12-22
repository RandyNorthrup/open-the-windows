// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

namespace OpenTheWindows.Core.Reports;

/// <summary>Serializable projection of a scan report (the JSON/HTML shape).</summary>
internal sealed record ReportDocument(
    string SchemaVersion,
    DateTimeOffset GeneratedAt,
    string Profile,
    ReportOs Os,
    ReportSummary Summary,
    IReadOnlyList<ReportEntry> Results);
