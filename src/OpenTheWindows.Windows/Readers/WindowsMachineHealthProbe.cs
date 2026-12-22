using System.ComponentModel;
using System.Globalization;
using System.Management;
using System.Runtime.Versioning;
using System.Security;
using System.ServiceProcess;
using System.Xml;
using System.Xml.Linq;
using Microsoft.Win32;
using OpenTheWindows.Core;
using OpenTheWindows.Core.Abstractions;
using OpenTheWindows.Core.Catalog.Actions;
using OpenTheWindows.Windows.Interop;
using OpenTheWindows.Windows.Writers;

namespace OpenTheWindows.Windows.Readers;

/// <summary>
/// Runs the read-only machine health checks (research 04 §5): Secure Boot, TPM,
/// Defender, BitLocker, VBS/HVCI/Credential Guard, LSA PPL, firewall, SMB, and
/// so on. Every check only reads; nothing here changes machine state. Checks
/// that need a source only an administrator can read report
/// <see cref="HealthStatus.Unknown"/> with an explanation rather than failing or
/// inventing a value.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsMachineHealthProbe : IMachineHealthProbe
{
    private const string CcsControl = @"SYSTEM\CurrentControlSet\Control";
    private const string CcsServices = @"SYSTEM\CurrentControlSet\Services";
    private const string CurrentVersion = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion";
    private const string DefenderScope = @"\\.\root\Microsoft\Windows\Defender";
    private const uint VbsRunning = 2;
    private const int CredentialGuardService = 1;
    private const int MemoryIntegrityService = 2;
    private const long BytesPerMegabyte = 1024 * 1024;
    private const string DeviceGuardScope = @"\\.\root\Microsoft\Windows\DeviceGuard";

    /// <inheritdoc />
    public IReadOnlyList<HealthCheckResult> Run() => [
        Guard(HealthCheckIds.DefenderRealtime, "Defender real-time protection", CheckDefenderRealtime),
        Guard(HealthCheckIds.TamperProtection, "Tamper Protection", CheckTamperProtection),
        Guard(HealthCheckIds.SecureBoot, "Secure Boot", CheckSecureBoot),
        Guard(HealthCheckIds.Tpm, "TPM present and ready", CheckTpm),
        Guard(HealthCheckIds.BitLockerOsVolume, "BitLocker on the OS volume", CheckBitLocker),
        Guard(HealthCheckIds.VbsDeviceGuard, "Virtualization-based security", CheckVbs),
        Guard(HealthCheckIds.LsaPpl, "LSA protection (RunAsPPL)", CheckLsaPpl),
        Guard(HealthCheckIds.KernelDma, "Kernel DMA protection", CheckKernelDma),
        Guard(HealthCheckIds.BuildSupport, "Windows build in support", CheckBuildSupport),
        Guard(HealthCheckIds.LocalAdmins, "Local administrators", CheckLocalAdmins),
        Guard(HealthCheckIds.JoinState, "Device join state", CheckJoinState),
        Guard(HealthCheckIds.WindowsHello, "Windows Hello enrollment", CheckWindowsHello),
        Guard(HealthCheckIds.FirewallProfiles, "Firewall enabled on all profiles", CheckFirewall),
        Guard(HealthCheckIds.Rdp, "Remote Desktop exposure", CheckRdp),
        Guard(HealthCheckIds.SmbHardening, "SMB hardening", CheckSmb),
        Guard(HealthCheckIds.RemoteManagementServices, "Remote-management services", CheckRemoteServices),
        Guard(HealthCheckIds.SudoDevMode, "Sudo and Developer Mode", CheckSudoDevMode),
        Guard(HealthCheckIds.AppControlPolicy, "Smart App Control / WDAC", CheckAppControl),
        Guard(HealthCheckIds.DriverBlocklist, "Vulnerable-driver blocklist", CheckDriverBlocklist),
        Guard(HealthCheckIds.CoreIsolationHvci, "Core isolation (HVCI)", CheckCoreIsolation),
        Guard(HealthCheckIds.EditionSupport, "Supported Windows edition", CheckEdition),
        Guard(HealthCheckIds.WinRe, "Windows Recovery Environment", CheckWinRe),
        Guard(HealthCheckIds.NetworkExposure, "Host/port-proxy exposure", CheckNetworkExposure),
        Guard(HealthCheckIds.EventLogSecuritySize, "Security event-log size", CheckEventLog),
        Guard(HealthCheckIds.DefenderExclusions, "Defender exclusions", CheckDefenderExclusions),
        Guard(HealthCheckIds.LocalSecurityPolicy, "Local security policy snapshot", CheckLocalSecurityPolicy),
        Guard(HealthCheckIds.ThirdPartyAv, "Registered antivirus products", CheckThirdPartyAv),
        Guard(HealthCheckIds.MdmEnrollment, "MDM enrollment", CheckMdmEnrollment),
    ];

    private static HealthCheckResult Guard(string id, string title, Func<(HealthStatus Status, string Detail)> check)
    {
        try
        {
            (HealthStatus status, string detail) = check();
            return new HealthCheckResult(id, title, status, detail, null);
        }
        catch (Exception ex) when (IsExpected(ex))
        {
            return new HealthCheckResult(id, title, HealthStatus.Unknown, "Unavailable: " + ex.Message.Trim(), null);
        }
    }

    private static bool IsExpected(Exception ex) => ex is ManagementException
        or UnauthorizedAccessException or IOException or InvalidOperationException
        or Win32Exception or SecurityException or FormatException;

    // ----- checks -------------------------------------------------------------

    private static (HealthStatus, string) CheckDefenderRealtime() => WmiRead(
        DefenderScope, "SELECT * FROM MSFT_MpComputerStatus", status =>
        {
            if (status is null)
            {
                return (HealthStatus.Unknown, "Defender status unavailable.");
            }

            bool rtp = status["RealTimeProtectionEnabled"] is true;
            string mode = status["AMRunningMode"] as string ?? "unknown";
            string age = status["AntivirusSignatureAge"] is uint days and <= int.MaxValue ? Quantity.Of((int)days, "day") : "unknown";
            string detail = string.Create(CultureInfo.InvariantCulture,
                $"Real-time protection {(rtp ? "on" : "off")}, mode {mode}, signature age {age}.");
            return (rtp ? HealthStatus.Pass : HealthStatus.Fail, detail);
        });

    private static (HealthStatus, string) CheckTamperProtection() => WmiRead(
        DefenderScope, "SELECT * FROM MSFT_MpComputerStatus", status =>
        {
            if (status is null)
            {
                return (HealthStatus.Unknown, "Defender status unavailable.");
            }

            bool tamper = status["IsTamperProtected"] is true;
            return (tamper ? HealthStatus.Pass : HealthStatus.Warn,
                tamper ? "Tamper Protection is on." : "Tamper Protection is off.");
        });

    private static (HealthStatus, string) CheckSecureBoot()
    {
        if (HklmDword($@"{CcsControl}\SecureBoot\State", "UEFISecureBootEnabled") is not { } enabled)
        {
            return (HealthStatus.NotApplicable, "No Secure Boot state (legacy BIOS or not exposed).");
        }

        return enabled == 1
            ? (HealthStatus.Pass, "Secure Boot is enabled.")
            : (HealthStatus.Fail, "Secure Boot is disabled.");
    }

    private static (HealthStatus, string) CheckTpm() => WmiRead(
        @"\\.\root\CIMV2\Security\MicrosoftTpm", "SELECT * FROM Win32_Tpm", tpm =>
        {
            if (tpm is null)
            {
                return (HealthStatus.Fail, "No TPM detected.");
            }

            string spec = tpm["SpecVersion"] as string ?? "?";
            bool enabled = tpm["IsEnabled_InitialValue"] is true;
            bool activated = tpm["IsActivated_InitialValue"] is true;
            bool twoOh = spec.Contains("2.0", StringComparison.Ordinal);
            string version = spec.Split(',')[0].Trim();
            if (!enabled || !activated)
            {
                return (HealthStatus.Warn, $"TPM {version} is present but {(enabled ? "not activated" : "turned off")}.");
            }

            return (twoOh ? HealthStatus.Pass : HealthStatus.Warn, $"TPM {version} is ready.");
        });

    private static (HealthStatus, string) CheckBitLocker()
    {
        string systemDrive = (Path.GetPathRoot(Environment.SystemDirectory) ?? "C:\\").TrimEnd('\\');
        string query = string.Create(CultureInfo.InvariantCulture,
            $"SELECT ProtectionStatus, DriveLetter FROM Win32_EncryptableVolume WHERE DriveLetter='{systemDrive}'");
        return WmiRead(@"\\.\root\CIMV2\Security\MicrosoftVolumeEncryption", query, volume =>
        {
            if (volume is null)
            {
                return (HealthStatus.Unknown, "BitLocker status needs elevation or is unavailable.");
            }

            uint status = Convert.ToUInt32(volume["ProtectionStatus"] ?? 0u, CultureInfo.InvariantCulture);
            return status switch
            {
                0 => (HealthStatus.Warn, $"BitLocker does not protect drive {systemDrive} because it is off or suspended."),
                1 => (HealthStatus.Pass, $"BitLocker protects drive {systemDrive}."),
                _ => (HealthStatus.Warn, $"BitLocker does not report whether drive {systemDrive} is protected."),
            };
        });
    }

    private static (HealthStatus, string) CheckVbs() => WmiRead(
        DeviceGuardScope, "SELECT * FROM Win32_DeviceGuard", guard =>
        {
            if (guard is null)
            {
                return (HealthStatus.Unknown, "Device Guard status unavailable.");
            }

            uint vbs = Convert.ToUInt32(guard["VirtualizationBasedSecurityStatus"] ?? 0u, CultureInfo.InvariantCulture);
            if (vbs != VbsRunning)
            {
                return (HealthStatus.Warn, "Virtualization-based security is not running.");
            }

            List<int> running = ToIntList(guard["SecurityServicesRunning"]);
            return (HealthStatus.Pass, "Virtualization-based security is running. "
                + $"Credential Guard is {OnOff(running.Contains(CredentialGuardService))}, memory integrity is {OnOff(running.Contains(MemoryIntegrityService))}.");
        });

    private static (HealthStatus, string) CheckLsaPpl()
    {
        int ppl = HklmDword($@"{CcsControl}\Lsa", "RunAsPPL") ?? 0;
        return ppl is 1 or 2
            ? (HealthStatus.Pass, "LSA runs as a protected process.")
            : (HealthStatus.Warn, "LSA is not running as a protected process.");
    }

    private static (HealthStatus, string) CheckKernelDma() => WmiRead(
        DeviceGuardScope, "SELECT * FROM Win32_DeviceGuard", guard =>
        {
            if (guard is null)
            {
                return (HealthStatus.Unknown, "Device Guard status unavailable.");
            }

            bool available = ToIntList(guard["AvailableSecurityProperties"]).Contains(3);
            return (available ? HealthStatus.Pass : HealthStatus.Warn,
                available ? "Kernel DMA protection is available." : "Kernel DMA protection is not reported available.");
        });

    private static (HealthStatus, string) CheckBuildSupport()
    {
        int build = ToInt(Hklm(CurrentVersion, "CurrentBuild"));
        string display = Hklm(CurrentVersion, "DisplayVersion") as string ?? "?";
        string detail = string.Create(CultureInfo.InvariantCulture, $"Build {build} ({display}).");
        return build >= OperatingSystemFacts.FirstWindows11Build
            ? (HealthStatus.Pass, detail)
            : (HealthStatus.Warn, detail + " Below the first Windows 11 build.");
    }

    private static (HealthStatus, string) CheckLocalAdmins()
    {
        string machine = Environment.MachineName;
        string query = string.Create(CultureInfo.InvariantCulture,
            $"SELECT PartComponent FROM Win32_GroupUser WHERE GroupComponent=\"Win32_Group.Domain='{machine}',Name='Administrators'\"");
        int count = WmiCount(@"\\.\root\CIMV2", query);
        string detail = string.Create(CultureInfo.InvariantCulture, $"{Quantity.Of(count, "member")} of the local Administrators group.");
        return count <= 3 ? (HealthStatus.Pass, detail) : (HealthStatus.Warn, detail);
    }

    private static (HealthStatus, string) CheckJoinState() => WmiRead(
        @"\\.\root\CIMV2", "SELECT PartOfDomain, Domain FROM Win32_ComputerSystem", cs =>
        {
            if (cs is null)
            {
                return (HealthStatus.Unknown, "Computer system information unavailable.");
            }

            bool domain = cs["PartOfDomain"] is true;
            string name = cs["Domain"] as string ?? "?";
            return (HealthStatus.NotApplicable,
                domain ? $"Domain-joined to {name}." : $"Workgroup member ({name}).");
        });

    private static (HealthStatus, string) CheckWindowsHello()
    {
        return (HealthStatus.NotApplicable, "Windows Hello enrollment is per-user and is not evaluated at machine scope.");
    }

    private static (HealthStatus, string) CheckFirewall()
    {
        const string Root = @"SYSTEM\CurrentControlSet\Services\SharedAccess\Parameters\FirewallPolicy";
        (string Name, string Sub)[] profiles =
        [
            ("Domain", "DomainProfile"),
            ("Private", "StandardProfile"),
            ("Public", "PublicProfile"),
        ];

        var off = new List<string>();
        foreach ((string name, string sub) in profiles)
        {
            if ((HklmDword($@"{Root}\{sub}", "EnableFirewall") ?? 0) != 1)
            {
                off.Add(name);
            }
        }

        return off.Count == 0
            ? (HealthStatus.Pass, "Firewall is enabled on all profiles.")
            : (HealthStatus.Fail, "Firewall disabled on: " + string.Join(", ", off) + ".");
    }

    private static (HealthStatus, string) CheckRdp()
    {
        int deny = HklmDword($@"{CcsControl}\Terminal Server", "fDenyTSConnections") ?? 1;
        if (deny == 1)
        {
            return (HealthStatus.Pass, "Remote Desktop is disabled.");
        }

        int nla = HklmDword($@"{CcsControl}\Terminal Server\WinStations\RDP-Tcp", "UserAuthentication") ?? 0;
        return nla == 1
            ? (HealthStatus.Warn, "Remote Desktop is enabled with Network Level Authentication.")
            : (HealthStatus.Fail, "Remote Desktop is enabled without Network Level Authentication.");
    }

    private static (HealthStatus, string) CheckSmb()
    {
        int smb1Start = HklmDword($@"{CcsServices}\mrxsmb10", "Start") ?? 4;
        bool smb1Disabled = smb1Start == 4;
        int signing = HklmDword($@"{CcsServices}\LanmanServer\Parameters", "RequireSecuritySignature") ?? 0;
        string detail = $"SMB version 1 is {OnOff(!smb1Disabled)}. File sharing {(signing == 1 ? "requires" : "does not require")} signed connections.";
        return smb1Disabled ? (HealthStatus.Pass, detail) : (HealthStatus.Fail, detail);
    }

    private static (HealthStatus, string) CheckRemoteServices()
    {
        string[] names = ["WinRM", "RemoteRegistry", "Spooler"];
        var parts = new List<string>();
        foreach (string name in names)
        {
            parts.Add($"{name} is {DescribeService(name)}");
        }

        return (HealthStatus.NotApplicable, string.Join(", ", parts) + ".");
    }

    private static (HealthStatus, string) CheckSudoDevMode()
    {
        int sudo = HklmDword(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Sudo", "Enabled") ?? 0;
        int dev = HklmDword(@"SOFTWARE\Microsoft\Windows\CurrentVersion\AppModelUnlock", "AllowDevelopmentWithoutDevLicense") ?? 0;
        bool ok = sudo == 0 && dev == 0;
        string detail = $"Sudo is {OnOff(sudo != 0)}, Developer Mode is {OnOff(dev != 0)}.";
        return ok ? (HealthStatus.Pass, detail) : (HealthStatus.Warn, detail);
    }

    private static (HealthStatus, string) CheckAppControl()
    {
        int state = HklmDword($@"{CcsControl}\CI\Policy", "VerifiedAndReputablePolicyState") ?? -1;
        string label = state switch
        {
            0 => "off",
            1 => "enforced",
            2 => "evaluation",
            _ => "unknown",
        };
        return (HealthStatus.NotApplicable, $"Smart App Control: {label}.");
    }

    private static (HealthStatus, string) CheckDriverBlocklist()
    {
        int enabled = HklmDword($@"{CcsControl}\CI\Config", "VulnerableDriverBlocklistEnable") ?? 0;
        return enabled == 1
            ? (HealthStatus.Pass, "Vulnerable-driver blocklist is enabled.")
            : (HealthStatus.Warn, "Vulnerable-driver blocklist is not enabled.");
    }

    private static (HealthStatus, string) CheckCoreIsolation()
    {
        int hvci = HklmDword($@"{CcsControl}\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity", "Enabled") ?? 0;
        return hvci == 1
            ? (HealthStatus.Pass, "Memory integrity (HVCI) is enabled.")
            : (HealthStatus.Warn, "Memory integrity (HVCI) is not enabled.");
    }

    private static (HealthStatus, string) CheckEdition()
    {
        string installation = Hklm(CurrentVersion, "InstallationType") as string ?? "?";
        string edition = Hklm(CurrentVersion, "EditionID") as string ?? "?";
        if (string.Equals(installation, "Server", StringComparison.OrdinalIgnoreCase))
        {
            return (HealthStatus.Fail, $"Windows Server ({edition}) is not supported.");
        }

        return (HealthStatus.Pass, $"Client edition {edition}.");
    }

    private static (HealthStatus, string) CheckWinRe()
    {
        string configuration = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "Recovery", "ReAgent.xml");
        try
        {
            return RecoveryStatus(XDocument.Load(configuration));
        }
        catch (UnauthorizedAccessException)
        {
            return (HealthStatus.Unknown, "Reading the Windows RE status needs administrator rights.");
        }
        catch (XmlException ex)
        {
            return (HealthStatus.Unknown, "The Windows RE configuration could not be read: " + ex.Message);
        }
    }

    /// <summary>
    /// Reads the Windows RE status from the configuration <c>reagentc /info</c> reports: install
    /// state 1 is "Enabled" and 0 is "Disabled".
    /// </summary>
    internal static (HealthStatus Status, string Detail) RecoveryStatus(XDocument configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        return configuration.Descendants("InstallState").FirstOrDefault()?.Attribute("state")?.Value switch
        {
            "1" => (HealthStatus.Pass, "Windows RE is enabled."),
            "0" => (HealthStatus.Warn, "Windows RE is disabled. Run 'reagentc /enable' as administrator to turn it on."),
            _ => (HealthStatus.Unknown, "Windows RE reports no known state."),
        };
    }

    private static (HealthStatus, string) CheckNetworkExposure()
    {
        int portProxies = 0;
        using (var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
        using (RegistryKey? tcp = baseKey.OpenSubKey($@"{CcsServices}\PortProxy\v4tov4\tcp", writable: false))
        {
            portProxies = tcp?.GetValueNames().Length ?? 0;
        }

        string hosts = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "drivers", "etc", "hosts");
        int hostEntries = 0;
        if (File.Exists(hosts))
        {
            foreach (string line in File.ReadLines(hosts))
            {
                string trimmed = line.TrimStart();
                if (trimmed.Length > 0 && !trimmed.StartsWith('#'))
                {
                    hostEntries++;
                }
            }
        }

        string detail = string.Create(CultureInfo.InvariantCulture,
            $"{Quantity.Of(portProxies, "port-proxy rule")}; {Quantity.Of(hostEntries, "active hosts-file entry", "active hosts-file entries")}.");
        return portProxies == 0 ? (HealthStatus.Pass, detail) : (HealthStatus.Warn, detail);
    }

    private static (HealthStatus, string) CheckEventLog()
    {
        // A DWORD: a size of 2 GB or more reads as a negative int.
        long maxSize = unchecked((uint)(HklmDword($@"{CcsServices}\EventLog\Security", "MaxSize") ?? 0));
        const long MinBytes = 32 * BytesPerMegabyte;
        string detail = string.Create(CultureInfo.InvariantCulture, $"The Security log keeps up to {maxSize / BytesPerMegabyte} MB.");
        return maxSize >= MinBytes ? (HealthStatus.Pass, detail) : (HealthStatus.Warn, detail);
    }

    private static (HealthStatus, string) CheckDefenderExclusions() => WmiRead(
        DefenderScope, "SELECT ExclusionPath FROM MSFT_MpPreference", pref =>
        {
            if (pref is null)
            {
                return (HealthStatus.Unknown, "Defender preferences unavailable.");
            }

            if (pref["ExclusionPath"] is not string[] paths)
            {
                return (HealthStatus.Pass, "No path exclusions (or not visible).");
            }

            return (paths.Length == 0 ? HealthStatus.Pass : HealthStatus.Warn,
                string.Create(CultureInfo.InvariantCulture, $"{Quantity.Of(paths.Length, "path exclusion")} reported."));
        });

    private static (HealthStatus, string) CheckLocalSecurityPolicy()
    {
        if (!new WindowsElevationContext().IsElevated)
        {
            return (HealthStatus.Unknown, "Reading the local security policy needs administrator rights.");
        }

        WindowsSecurityPolicyManager policy = new(new WindowsCommandRunner());
        return LocalPolicyStatus(
            policy.Read(SecurityPolicySection.SystemAccess, "MinimumPasswordLength"),
            policy.Read(SecurityPolicySection.SystemAccess, "LockoutBadCount"));
    }

    /// <summary>Describes the password and lockout policy; what is right depends on the PC, so it is information, not a verdict.</summary>
    internal static (HealthStatus Status, string Detail) LocalPolicyStatus(string? minimumLength, string? lockoutCount)
    {
        string length = ToInt(minimumLength) is int characters and > 0
            ? $"at least {Quantity.Of(characters, "character")}"
            : "no minimum password length";
        string lockout = ToInt(lockoutCount) is int attempts and > 0
            ? $"lockout after {Quantity.Of(attempts, "failed sign-in")}"
            : "no lockout after failed sign-ins";
        return (HealthStatus.NotApplicable, $"Local accounts: {length}, {lockout}.");
    }

    private static (HealthStatus, string) CheckThirdPartyAv()
    {
        List<string> products = WmiStrings(@"\\.\root\SecurityCenter2", "SELECT displayName FROM AntiVirusProduct", "displayName");
        return products.Count == 0
            ? (HealthStatus.Warn, "No antivirus product registered with Security Center.")
            : (HealthStatus.Pass, "Registered antivirus: " + string.Join(", ", products) + ".");
    }

    private static (HealthStatus, string) CheckMdmEnrollment()
    {
        return (HealthStatus.NotApplicable, DeviceManagement.IsMdmEnrolled() ? "Device is MDM-enrolled." : "No active MDM enrollment.");
    }

    // ----- helpers ------------------------------------------------------------

    private static string OnOff(bool on) => on ? "on" : "off";

    private static string DescribeService(string name)
    {
        try
        {
            using var controller = new ServiceController(name);
            return string.Create(CultureInfo.InvariantCulture, $"{controller.Status} (start type {controller.StartType})");
        }
        catch (InvalidOperationException)
        {
            return "absent";
        }
    }

    private static object? Hklm(string subKey, string valueName)
    {
        using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
        using RegistryKey? key = baseKey.OpenSubKey(subKey, writable: false);
        return key?.GetValue(valueName);
    }

    private static int? HklmDword(string subKey, string valueName) => Hklm(subKey, valueName) is int value ? value : null;

    private static int ToInt(object? value)
    {
        if (value is int i)
        {
            return i;
        }

        return int.TryParse(value as string, CultureInfo.InvariantCulture, out int parsed) ? parsed : 0;
    }

    private static List<int> ToIntList(object? value)
    {
        if (value is not System.Collections.IEnumerable sequence || value is string)
        {
            return [];
        }

        var items = new List<int>();
        foreach (object? item in sequence)
        {
            items.Add(Convert.ToInt32(item, CultureInfo.InvariantCulture));
        }

        return items;
    }

    private static T WmiRead<T>(string scope, string query, Func<ManagementBaseObject?, T> read)
    {
        using var searcher = new ManagementObjectSearcher(new ManagementScope(scope), new ObjectQuery(query));
        using ManagementObjectCollection results = searcher.Get();
        using ManagementBaseObject? first = results.Cast<ManagementBaseObject>().FirstOrDefault();
        return read(first);
    }

    private static int WmiCount(string scope, string query)
    {
        using var searcher = new ManagementObjectSearcher(new ManagementScope(scope), new ObjectQuery(query));
        using ManagementObjectCollection results = searcher.Get();
        return results.Count;
    }

    private static List<string> WmiStrings(string scope, string query, string property)
    {
        using var searcher = new ManagementObjectSearcher(new ManagementScope(scope), new ObjectQuery(query));
        using ManagementObjectCollection results = searcher.Get();
        var values = new List<string>();
        foreach (ManagementBaseObject item in results)
        {
            using (item)
            {
                if (item[property] is string text && !string.IsNullOrWhiteSpace(text))
                {
                    values.Add(text);
                }
            }
        }

        return values;
    }
}
