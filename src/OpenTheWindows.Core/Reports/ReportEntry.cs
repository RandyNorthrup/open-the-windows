// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

namespace OpenTheWindows.Core.Reports;

/// <summary>One catalog entry's observed state in a report.</summary>
internal sealed record ReportEntry(
    string Id,
    string State,
    string Risk,
    IReadOnlyList<ReportAction> Actions);
