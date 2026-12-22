// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Collections.Frozen;
using OpenTheWindows.Core.Catalog;
using OpenTheWindows.Core.Model;

namespace OpenTheWindows.App.Resources;

/// <summary>
/// Groups the settings of a category under plain-language headings, so a page of a hundred
/// entries reads as a handful of topics. The topic comes from the second segment of the
/// entry id (<c>privacy.<b>edge</b>.disable-…</c>); a test holds that every built-in entry
/// has one.
/// </summary>
internal static class SettingTopics
{
    /// <summary>The heading of an entry whose id has no topic (an entry from an extra catalog).</summary>
    public const string Other = "Other settings";

    // In display order: a topic sorts by where it is listed here.
    private static readonly (Category Category, string Title, string[] Segments)[] Topics =
    [
        (Category.Privacy, "AI, Copilot and Recall", ["recall", "ai"]),
        (Category.Privacy, "Ads, tips and suggestions", ["ads", "advertising-id", "tailored-experiences", "nags", "content", "spotlight"]),
        (Category.Privacy, "Diagnostic data and feedback", ["diagnostic-data", "diagnostics", "feedback", "ceip", "wer", "task", "defender"]),
        (Category.Privacy, "App permissions", ["permissions"]),
        (Category.Privacy, "Search and activity history", ["search", "start", "activity", "activity-history"]),
        (Category.Privacy, "Typing, speech and handwriting", ["input"]),
        (Category.Privacy, "Account and cloud sync", ["sync"]),
        (Category.Privacy, "Microsoft Edge", ["edge"]),

        (Category.Security, "Passwords and lockout", ["account"]),
        (Category.Security, "Sign-in and lock screen", ["logon"]),
        (Category.Security, "User Account Control", ["uac"]),
        (Category.Security, "Credential and identity protection", ["credentials", "identity"]),
        (Category.Security, "Microsoft Defender", ["defender"]),
        (Category.Security, "Attack surface reduction", ["asr"]),
        (Category.Security, "Exploit and app control", ["exploit", "appcontrol", "installer", "powershell", "feature"]),
        (Category.Security, "Network and firewall", ["network", "firewall", "smb"]),
        (Category.Security, "Remote access", ["remote"]),
        (Category.Security, "Removable media and AutoPlay", ["media", "autoplay"]),
        (Category.Security, "Encryption and startup", ["crypto", "boot"]),
        (Category.Security, "Audit logging", ["audit"]),
        (Category.Security, "Other hardening", ["misc"]),

        (Category.Performance, "Background services", ["services"]),
        (Category.Performance, "Scheduled tasks", ["tasks"]),
        (Category.Performance, "Visual effects", ["visual"]),
        (Category.Performance, "Power and battery", ["power"]),
        (Category.Performance, "Gaming", ["gaming"]),
        (Category.Performance, "Storage", ["storage"]),

        (Category.Debloat, "Keep removed apps away", ["policy", "content-delivery"]),
        (Category.Debloat, "Preinstalled apps", ["apps"]),
        (Category.Debloat, "Optional Windows features", ["features"]),

        (Category.Shell, "File Explorer", ["explorer"]),
        (Category.Shell, "Taskbar", ["taskbar"]),
        (Category.Shell, "Start menu", ["start"]),
        (Category.Shell, "Settings and Widgets", ["settings", "widgets"]),

        (Category.Updates, "When updates arrive", ["automatic-updates", "feature-updates", "quality-updates", "feature-release"]),
        (Category.Updates, "Restarts and notifications", ["restart", "notifications"]),
        (Category.Updates, "What updates include", ["drivers", "microsoft-update", "optional-content", "features", "insider", "store", "msrt"]),
        (Category.Updates, "Sharing downloads with other PCs", ["delivery-optimization"]),
    ];

    private static readonly FrozenDictionary<(Category Category, string Segment), int> Index = Topics
        .SelectMany((topic, order) => topic.Segments.Select(segment => (Key: (topic.Category, segment), Order: order)))
        .ToFrozenDictionary(pair => pair.Key, pair => pair.Order);

    /// <summary>The heading <paramref name="entry"/> is listed under.</summary>
    public static string TitleOf(TweakDefinition entry) => OrderOf(entry) is var order && order < Topics.Length ? Topics[order].Title : Other;

    /// <summary>Where <paramref name="entry"/>'s heading sorts; entries without a topic come last.</summary>
    public static int OrderOf(TweakDefinition entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        string[] segments = entry.Id.Value.Split('.');
        return segments.Length > 1 && Index.TryGetValue((entry.Category, segments[1]), out int order) ? order : Topics.Length;
    }
}
