// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

namespace OpenTheWindows.Core.Catalog;

/// <summary>Severity of a catalog validation finding.</summary>
public enum CatalogIssueSeverity
{
    /// <summary>The catalog cannot be used.</summary>
    Error = 0,

    /// <summary>Allowed but worth fixing (reported, does not fail validation).</summary>
    Warning = 1,
}
