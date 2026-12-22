// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using OpenTheWindows.App.Resources;
using OpenTheWindows.Core.Model;

namespace OpenTheWindows.App.ViewModels;

/// <summary>One position of the level dial: its name and what picking it means.</summary>
/// <param name="Value">The level.</param>
internal sealed record LevelOption(Level Value)
{
    /// <summary>Every level, lowest first.</summary>
    public static IReadOnlyList<LevelOption> All { get; } =
        [new(Level.Off), new(Level.Basic), new(Level.Balanced), new(Level.Strict), new(Level.Paranoid)];

    /// <summary>The level's name.</summary>
    public string Label => DisplayLabels.For(Value);

    /// <summary>What picking the level means.</summary>
    public string Description => DisplayLabels.Explain(Value);

    /// <summary>Spoken by screen readers for the dial position.</summary>
    public override string ToString() => $"{Label}. {Description}";
}
