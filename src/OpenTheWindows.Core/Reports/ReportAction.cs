// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

namespace OpenTheWindows.Core.Reports;

/// <summary>One action's observed state in a report.</summary>
internal sealed record ReportAction(
    string Kind,
    string State,
    string Actual,
    string Desired,
    string Managed);
