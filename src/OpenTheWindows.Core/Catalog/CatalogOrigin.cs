// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

namespace OpenTheWindows.Core.Catalog;

/// <summary>Origin of a catalog source; higher values override lower ones by id.</summary>
public enum CatalogOrigin
{
    /// <summary>Embedded in the product.</summary>
    BuiltIn = 0,

    /// <summary>Supplied by the operator (directory, profile bundle).</summary>
    Override = 1,
}
