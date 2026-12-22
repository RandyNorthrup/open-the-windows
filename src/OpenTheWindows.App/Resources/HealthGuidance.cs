// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Collections.Frozen;
using OpenTheWindows.Core.Abstractions;

namespace OpenTheWindows.App.Resources;

/// <summary>
/// Says in plain words what each machine health check looks at and why it matters. The probe
/// reports the technical finding; this is the part a person who is not an administrator needs.
/// </summary>
internal static class HealthGuidance
{
    private static readonly FrozenDictionary<string, string> Texts = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        [HealthCheckIds.DefenderRealtime] = "Scans files and programs as they are opened, so malware is stopped before it runs.",
        [HealthCheckIds.TamperProtection] = "Stops malware from switching Microsoft Defender off. You turn it on in the Windows Security app.",
        [HealthCheckIds.SecureBoot] = "Lets only trusted software start before Windows does. It is a setting in the PC's firmware (UEFI).",
        [HealthCheckIds.Tpm] = "The security chip that keeps encryption keys and Windows Hello sign-in safe.",
        [HealthCheckIds.BitLockerOsVolume] = "Encrypts the Windows drive, so a lost or stolen PC does not give up its files.",
        [HealthCheckIds.VbsDeviceGuard] = "Keeps the most sensitive parts of Windows in an isolated area that malware cannot reach.",
        [HealthCheckIds.LsaPpl] = "Protects the process that holds your sign-in secrets from being read by other programs.",
        [HealthCheckIds.KernelDma] = "Blocks devices plugged into ports such as Thunderbolt from reading memory directly.",
        [HealthCheckIds.BuildSupport] = "Checks that this is a Windows 11 build, which this app needs.",
        [HealthCheckIds.LocalAdmins] = "Every administrator account can change the whole PC, so fewer is safer.",
        [HealthCheckIds.JoinState] = "Whether this PC belongs to a workgroup or to an organization's domain.",
        [HealthCheckIds.WindowsHello] = "Sign-in with a PIN, face or fingerprint. Each user sets it up for themselves.",
        [HealthCheckIds.FirewallProfiles] = "Blocks unwanted connections from the network. It should be on for every type of network.",
        [HealthCheckIds.Rdp] = "Lets someone sign in to this PC over the network. Leave it off unless you use it.",
        [HealthCheckIds.SmbHardening] = "SMB version 1 is an old file-sharing protocol with known attacks. It should be off.",
        [HealthCheckIds.RemoteManagementServices] = "Services an administrator can use to manage this PC from another one.",
        [HealthCheckIds.SudoDevMode] = "Developer conveniences that loosen protections. They are fine to keep if you use them.",
        [HealthCheckIds.AppControlPolicy] = "Smart App Control blocks apps that are unknown or not trusted.",
        [HealthCheckIds.DriverBlocklist] = "Stops drivers with known security holes from loading.",
        [HealthCheckIds.CoreIsolationHvci] = "Memory integrity checks drivers and system code before they run.",
        [HealthCheckIds.EditionSupport] = "Checks that this is a client edition of Windows, which this app needs.",
        [HealthCheckIds.WinRe] = "The recovery tools you use when Windows will not start.",
        [HealthCheckIds.NetworkExposure] = "Port-forwarding rules can send traffic to places you do not expect.",
        [HealthCheckIds.EventLogSecuritySize] = "A larger security log keeps more history to look at after an incident.",
        [HealthCheckIds.DefenderExclusions] = "Folders Defender skips. Malware can hide there, so keep the list short.",
        [HealthCheckIds.LocalSecurityPolicy] = "The password and lockout rules set on this PC.",
        [HealthCheckIds.ThirdPartyAv] = "The antivirus Windows knows about. There should be one.",
        [HealthCheckIds.MdmEnrollment] = "Whether an organization manages this PC and may set some settings for you.",
    }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>What the check <paramref name="checkId"/> looks at, or an empty string for a check this version does not know.</summary>
    public static string For(string checkId) => Texts.GetValueOrDefault(checkId, string.Empty);
}
