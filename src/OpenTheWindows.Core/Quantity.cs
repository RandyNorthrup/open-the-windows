// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Globalization;

namespace OpenTheWindows.Core;

/// <summary>Writes a count with its noun in the right number: "1 change", "4 changes".</summary>
public static class Quantity
{
    /// <summary>
    /// <paramref name="count"/> followed by <paramref name="singular"/>, or by
    /// <paramref name="plural"/> (by default the singular with an "s") when it is not one.
    /// </summary>
    public static string Of(int count, string singular, string? plural = null)
        => string.Create(CultureInfo.CurrentCulture, $"{count:N0} {(count == 1 ? singular : plural ?? (singular + "s"))}");
}
