// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using OpenTheWindows.Core.Catalog;
using OpenTheWindows.Core.Engine;

namespace OpenTheWindows.App.Services;

/// <summary>
/// Opens the modal review-and-apply dialog for a selection of entries. The UI
/// seam that a page view model calls; a fake records the request in tests.
/// </summary>
internal interface IApplyFlowLauncher
{
    /// <summary>
    /// Shows the review-and-apply dialog for <paramref name="entries"/> under <paramref name="options"/>.
    /// Returns once it is closed: <see langword="true"/> when the user started the run, so what
    /// is known about this PC may be out of date; <see langword="false"/> when they canceled.
    /// </summary>
    bool Launch(string title, IReadOnlyList<TweakDefinition> entries, ApplyOptions options);
}
