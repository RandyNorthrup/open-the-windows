// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

namespace OpenTheWindows.App.ViewModels;

/// <summary>A question or step of the guide with its answer.</summary>
/// <param name="Glyph">The icon (a <see cref="Resources.Glyphs"/> value).</param>
/// <param name="Title">The question or step.</param>
/// <param name="Text">The answer, in plain words.</param>
internal sealed record GuideTopic(string Glyph, string Title, string Text)
{
    /// <summary>Spoken by screen readers for the row.</summary>
    public override string ToString() => $"{Title}. {Text}";
}
