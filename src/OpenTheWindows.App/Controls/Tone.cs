// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

namespace OpenTheWindows.App.Controls;

/// <summary>
/// The meaning a badge, icon or chart segment carries. Styles map each tone to the Fluent
/// theme's own status brushes, so light, dark and high-contrast themes all stay legible.
/// </summary>
internal enum Tone
{
    /// <summary>Plain information, or nothing to say.</summary>
    Neutral,

    /// <summary>Highlighted, in the user's accent color.</summary>
    Accent,

    /// <summary>Good: in place, passed, safe.</summary>
    Positive,

    /// <summary>Worth a look.</summary>
    Caution,

    /// <summary>A problem, or a change that can disrupt something.</summary>
    Critical,

    /// <summary>The strongest warning, shown as a solid badge.</summary>
    CriticalStrong,
}
