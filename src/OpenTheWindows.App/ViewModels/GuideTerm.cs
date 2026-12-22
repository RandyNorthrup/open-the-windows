// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using OpenTheWindows.App.Controls;

namespace OpenTheWindows.App.ViewModels;

/// <summary>A word or badge the app uses, with its meaning, as listed in the guide.</summary>
/// <param name="Label">The word as the app shows it.</param>
/// <param name="Tone">The badge color it is shown in.</param>
/// <param name="Description">What it means.</param>
internal sealed record GuideTerm(string Label, Tone Tone, string Description)
{
    /// <summary>Spoken by screen readers for the row.</summary>
    public override string ToString() => $"{Label}: {Description}";
}
