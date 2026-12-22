// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

namespace OpenTheWindows.Core.Tests;

/// <summary>
/// Tests that measure time. They run after the parallel tests of this project, so that
/// the processor time those use does not distort the measurement.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public static class TimingTestsGroup
{
    public const string Name = "Timing";
}
