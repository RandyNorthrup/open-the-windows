// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.IO;
using OpenTheWindows.App.Controls;
using OpenTheWindows.Core.Startup;

namespace OpenTheWindows.App.ViewModels;

/// <summary>One startup app in the Startup page list.</summary>
internal sealed class StartupAppItemViewModel
{
    private const string ShortcutExtension = ".lnk";

    /// <summary>Projects a startup app.</summary>
    public StartupAppItemViewModel(StartupApp app)
    {
        ArgumentNullException.ThrowIfNull(app);
        App = app;
        Name = string.Equals(Path.GetExtension(app.Name), ShortcutExtension, StringComparison.OrdinalIgnoreCase)
            ? Path.GetFileNameWithoutExtension(app.Name)
            : app.Name;
        LocationLabel = app.Location switch
        {
            StartupLocation.MachineRun => "All users (registry)",
            StartupLocation.MachineRun32 => "All users (registry, 32-bit)",
            StartupLocation.UserRun => "You (registry)",
            StartupLocation.MachineStartupFolder => "All users (Startup folder)",
            StartupLocation.UserStartupFolder => "You (Startup folder)",
            _ => app.Location.ToString(),
        };
    }

    /// <summary>The app this item shows.</summary>
    public StartupApp App { get; }

    /// <summary>The app's name (a shortcut's file name without its extension).</summary>
    public string Name { get; }

    /// <summary>What it runs.</summary>
    public string Command => App.Command;

    /// <summary>Where it is registered, in plain words.</summary>
    public string LocationLabel { get; }

    /// <summary>Whether it starts at sign-in.</summary>
    public bool Enabled => App.Enabled;

    /// <summary>"On" or "Off".</summary>
    public string StateLabel => App.Enabled ? "On" : "Off";

    /// <summary>The on/off badge's color.</summary>
    public Tone StateTone => App.Enabled ? Tone.Positive : Tone.Neutral;

    /// <summary>Spoken by screen readers for the list item.</summary>
    public override string ToString() => string.Create(CultureInfo.CurrentCulture, $"{Name}, {StateLabel}, {LocationLabel}");
}
