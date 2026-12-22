// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OpenTheWindows.App.Controls;
using OpenTheWindows.App.Resources;
using OpenTheWindows.Core.Diagnostics;

namespace OpenTheWindows.App.ViewModels;

/// <summary>
/// Presents the pre-flight <see cref="SystemReport"/>. Refreshable so the
/// user can re-check after elevating or after an OS update.
/// </summary>
internal sealed partial class DoctorViewModel : ObservableObject
{
    private readonly DoctorService _doctorService;

    [ObservableProperty]
    private string _operatingSystemSummary = string.Empty;

    [ObservableProperty]
    private string _editionSummary = string.Empty;

    [ObservableProperty]
    private string _userSummary = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusLabel))]
    private SupportStatus _status;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ReadyLabel), nameof(ReadyTone))]
    private bool _canApply;

    public DoctorViewModel(DoctorService doctorService)
    {
        ArgumentNullException.ThrowIfNull(doctorService);
        _doctorService = doctorService;
        Refresh();
    }

    /// <summary>Whether changes can be applied, in words.</summary>
    public string ReadyLabel => CanApply ? "Allowed" : "Look only: changes cannot be applied";

    /// <summary>The badge color of <see cref="ReadyLabel"/>.</summary>
    public Tone ReadyTone => CanApply ? Tone.Positive : Tone.Caution;

    /// <summary>Whether this version of Windows is supported, in words.</summary>
    public string StatusLabel => DisplayLabels.For(Status);

    /// <summary>Human-readable findings from the last <see cref="Refresh"/>.</summary>
    public ObservableCollection<string> Notes { get; } = [];

    /// <summary>Re-runs the doctor and updates every bound property.</summary>
    [RelayCommand]
    public void Refresh()
    {
        SystemReport report = _doctorService.Run();

        OperatingSystemSummary =
            $"{report.OperatingSystem.ProductName} {report.OperatingSystem.DisplayVersion} " +
            $"(build {report.OperatingSystem.FullBuild}, {report.OperatingSystem.Architecture})";
        EditionSummary = $"{report.OperatingSystem.EditionId} / {report.OperatingSystem.InstallationType}";
        UserSummary = $"{report.ProcessUserName} ({(report.IsElevated ? "with administrator rights" : "without administrator rights")})";
        Status = report.Status;
        CanApply = report.CanApply;

        Notes.Clear();
        foreach (string note in report.Notes)
        {
            Notes.Add(note);
        }
    }
}
