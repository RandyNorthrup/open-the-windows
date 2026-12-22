// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Diagnostics;
using System.Globalization;
using System.Runtime.Versioning;
using System.Text;
using OpenTheWindows.Core.Abstractions;
using OpenTheWindows.Core.Catalog.Actions;
using OpenTheWindows.Core.Engine;

namespace OpenTheWindows.Windows.Writers;

/// <summary>
/// Runs an allow-listed executable with an explicit argument vector. This is the
/// only component in the product that starts a process; the executable is
/// resolved to <c>%SystemRoot%\System32</c> when a bare file name is given, no
/// shell is used, and output is captured with a hard timeout.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsCommandRunner : ICommandRunner
{
    private const int TimedOutExitCode = -1;

    /// <summary>
    /// Every executable the product may start: the catalog's command allow-list plus the
    /// tools the engine's own writers drive (DISM for optional features, secedit for
    /// security policy, the Update Session Orchestrator client for a scan after resume).
    /// Anything else, or any rooted path, is refused here as well as upstream.
    /// </summary>
    public static IReadOnlySet<string> AllowedExecutables { get; } =
        new HashSet<string>(CommandAction.AllowedExecutables.Concat(["dism.exe", "secedit.exe", "usoclient.exe"]), StringComparer.OrdinalIgnoreCase);

    /// <inheritdoc />
    public CommandResult Run(string executable, IReadOnlyList<string> args, TimeSpan timeout)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executable);
        ArgumentNullException.ThrowIfNull(args);

        string path = ResolveExecutable(executable);
        var stdout = new StringBuilder();
        var stderr = new StringBuilder();

        // RS0030: System.Diagnostics.Process is banned in src/ except here — this guarded runner is
        // the single sanctioned process host (BannedSymbols.txt).
#pragma warning disable RS0030
        using var process = new Process();
        process.StartInfo = new ProcessStartInfo
        {
            FileName = path,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };
        foreach (string arg in args)
        {
            process.StartInfo.ArgumentList.Add(arg);
        }

        process.OutputDataReceived += (_, e) => Append(stdout, e.Data);
        process.ErrorDataReceived += (_, e) => Append(stderr, e.Data);
        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        int budget = (int)Math.Clamp(timeout.TotalMilliseconds, 0, int.MaxValue);
        if (!process.WaitForExit(budget))
        {
            process.Kill(entireProcessTree: true);
            return new CommandResult(TimedOutExitCode, stdout.ToString().Trim(), stderr.ToString().Trim(), TimedOut: true);
        }

        // A second wait with no timeout flushes any pending asynchronous output events.
        process.WaitForExit();
        return new CommandResult(process.ExitCode, stdout.ToString().Trim(), stderr.ToString().Trim(), TimedOut: false);
#pragma warning restore RS0030
    }

    private static void Append(StringBuilder buffer, string? line)
    {
        if (line is not null)
        {
            buffer.AppendLine(line);
        }
    }

    private static string ResolveExecutable(string executable)
    {
        if (Path.IsPathRooted(executable) || executable.Contains(Path.DirectorySeparatorChar, StringComparison.Ordinal)
            || executable.Contains(Path.AltDirectorySeparatorChar, StringComparison.Ordinal)
            || !AllowedExecutables.Contains(executable))
        {
            throw new RefusedOperationException(string.Create(CultureInfo.InvariantCulture,
                $"Executable '{executable}' is not on the product's allow-list of System32 tools."));
        }

        // Bare file names resolve to System32 so a spoofed executable on PATH cannot be run.
        return Path.Join(Environment.SystemDirectory, executable);
    }
}
