// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using OpenTheWindows.App.Controls;
using OpenTheWindows.Core;
using OpenTheWindows.Core.Engine;

namespace OpenTheWindows.App.ViewModels;

/// <summary>How many settings a scan found in place, not applied, managed, or in no readable state.</summary>
/// <param name="InPlace">Settings this PC already has.</param>
/// <param name="NotApplied">Settings this PC does not have yet.</param>
/// <param name="Managed">Settings an organization controls.</param>
/// <param name="Other">Settings that do not apply here or could not be read.</param>
internal sealed record ComplianceTally(int InPlace, int NotApplied, int Managed, int Other)
{
    /// <summary>Counts the scanned states; settings that were never scanned are left out.</summary>
    public static ComplianceTally Of(IEnumerable<ComplianceState?> states)
    {
        ArgumentNullException.ThrowIfNull(states);
        ILookup<ComplianceState, ComplianceState> known = states.OfType<ComplianceState>().ToLookup(state => state);
        return new ComplianceTally(
            known[ComplianceState.Compliant].Count(),
            known[ComplianceState.Drift].Count(),
            known[ComplianceState.Managed].Count(),
            known[ComplianceState.NotApplicable].Count() + known[ComplianceState.Unknown].Count());
    }

    /// <summary>How many settings were scanned.</summary>
    public int Total => InPlace + NotApplied + Managed + Other;

    /// <summary>The counts as chart parts, in-place first.</summary>
    public IReadOnlyList<ChartSegment> Segments
        => [new(InPlace, Tone.Positive, "In place"), new(NotApplied, Tone.Neutral, "Not applied"), new(Managed, Tone.Accent, "Managed")];

    /// <summary>The counts in words, leaving out what there is none of: "3 in place, 104 not applied".</summary>
    public override string ToString()
    {
        List<string> parts = [Quantity.Of(InPlace, "in place", "in place"), Quantity.Of(NotApplied, "not applied", "not applied")];
        if (Managed > 0)
        {
            parts.Add(Quantity.Of(Managed, "managed by your organization", "managed by your organization"));
        }

        if (Other > 0)
        {
            parts.Add(Quantity.Of(Other, "could not be read or does not apply", "could not be read or do not apply"));
        }

        return string.Join(", ", parts);
    }
}
