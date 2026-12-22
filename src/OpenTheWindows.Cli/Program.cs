// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.CommandLine;

namespace OpenTheWindows.Cli;

internal static class Program
{
    private static int Main(string[] args)
    {
        RootCommand root = CommandLineBuilder.Build();
        return CliRunner.Invoke(root.Parse(args));
    }
}
