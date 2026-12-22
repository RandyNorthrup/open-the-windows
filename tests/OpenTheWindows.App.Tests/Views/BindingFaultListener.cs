// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Diagnostics;

namespace OpenTheWindows.App.Tests.Views;

/// <summary>Collects what WPF reports about bindings and resources it cannot resolve, which it otherwise only traces.</summary>
internal sealed class BindingFaultListener : TraceListener
{
    /// <summary>The reported faults.</summary>
    public List<string> Faults { get; } = [];

    /// <summary>Starts listening to the binding and resource traces.</summary>
    public static BindingFaultListener Attach()
    {
        BindingFaultListener listener = new();
        PresentationTraceSources.Refresh();
        foreach (TraceSource source in new[] { PresentationTraceSources.DataBindingSource, PresentationTraceSources.ResourceDictionarySource })
        {
            source.Switch.Level = SourceLevels.Warning;
            source.Listeners.Add(listener);
        }

        return listener;
    }

    /// <inheritdoc />
    public override void Write(string? message)
    {
        // The header WPF writes before each message; the message itself comes through WriteLine.
    }

    /// <inheritdoc />
    public override void WriteLine(string? message) => Faults.Add(message ?? string.Empty);
}
