// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Globalization;

namespace OpenTheWindows.App.ViewModels;

/// <summary>One step of the apply dialog's progress strip.</summary>
/// <param name="Number">The step's number, from 1.</param>
/// <param name="Title">What happens in the step.</param>
/// <param name="IsCurrent">True for the step the dialog is showing.</param>
/// <param name="IsDone">True for a step that is behind the user.</param>
internal sealed record ApplyStep(int Number, string Title, bool IsCurrent, bool IsDone)
{
    /// <summary>Spoken by screen readers for the step.</summary>
    public override string ToString() => string.Create(CultureInfo.CurrentCulture, $"Step {Number}, {Title}{(IsCurrent ? ", current step" : string.Empty)}");
}
