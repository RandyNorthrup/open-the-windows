// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Globalization;
using OpenTheWindows.App.Controls;
using OpenTheWindows.App.Navigation;
using OpenTheWindows.App.Resources;
using OpenTheWindows.Core;
using OpenTheWindows.Core.Abstractions;
using OpenTheWindows.Core.Catalog;
using OpenTheWindows.Core.Profiles;

namespace OpenTheWindows.App.ViewModels;

/// <summary>
/// One profile on the Profiles page: its identity, scope, signing state, the
/// entries it resolves to on this machine, and any validation errors.
/// </summary>
internal sealed class ProfileItemViewModel
{
    /// <summary>Projects a profile, resolving the entries it selects on this machine when it is valid.</summary>
    public ProfileItemViewModel(
        Profile profile,
        TweakCatalog catalog,
        OperatingSystemFacts facts,
        ProfileSignatureStatus signature,
        bool isBuiltIn,
        IReadOnlyList<string> errors)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(errors);
        Profile = profile;
        Name = profile.Name;
        Description = profile.Description;
        ScopeLabel = DisplayLabels.For(profile.Scope);
        Signature = signature;
        SignatureLabel = DisplayLabels.For(signature);
        SignatureTone = Tones.For(signature);
        Glyph = GlyphFor(profile.Id);
        IsBuiltIn = isBuiltIn;
        Errors = errors;
        IsValid = errors.Count == 0;
        ResolvedEntries = IsValid ? ProfileResolver.Resolve(profile, catalog, facts) : [];
        EntryCount = ResolvedEntries.Count;
        Categories = [.. CategoryPages.DisplayOrder.Select(category => new ProfileCategoryViewModel(
            category, profile.LevelFor(category), ResolvedEntries.Count(e => e.Category == category)))];
        OptionLines = BuildOptionLines(profile);
        EntryCountLabel = IsValid
            ? string.Create(CultureInfo.CurrentCulture, $"{Quantity.Of(EntryCount, "setting")} on this PC")
            : "Cannot be applied (see errors)";
    }

    // The built-in profiles have an icon each; an imported or captured one gets the generic one.
    private static string GlyphFor(string profileId) => profileId switch
    {
        "home" => Glyphs.Home,
        "gamer" => Glyphs.Game,
        "power-user" => Glyphs.Lightning,
        "developer" => Glyphs.Code,
        "privacy-max" => Glyphs.Lock,
        "enterprise-workstation" => Glyphs.Briefcase,
        "kiosk-shared" => Glyphs.Screen,
        _ => Glyphs.Document,
    };

    private static List<string> BuildOptionLines(Profile profile)
    {
        ProfileOptions options = profile.Options;
        List<string> lines = [];
        if (options.AllowBreaking)
        {
            lines.Add("Includes Breaking changes. You confirm each one by typing its id.");
        }
        else if (options.AllowAdvanced)
        {
            lines.Add("Includes Advanced changes, which you confirm first. Leaves Breaking ones out.");
        }
        else
        {
            lines.Add("Safe and Caution changes only.");
        }

        if (profile.IncludeDraft)
        {
            lines.Add("Includes drafts: settings not yet verified on a test PC.");
        }

        if (options.RestorePoint)
        {
            lines.Add("Creates a System Restore point before applying.");
        }

        if (options.RestartExplorer)
        {
            lines.Add("Restarts Explorer when a change needs it.");
        }

        if (profile.Include.Count > 0)
        {
            lines.Add(string.Create(CultureInfo.CurrentCulture, $"Always includes {Quantity.Of(profile.Include.Count, "more setting")}."));
        }

        if (profile.Exclude.Count > 0)
        {
            lines.Add(string.Create(CultureInfo.CurrentCulture, $"Leaves out {Quantity.Of(profile.Exclude.Count, "setting")} on purpose."));
        }

        return lines;
    }

    /// <summary>The underlying profile.</summary>
    public Profile Profile { get; }

    /// <summary>The profile name.</summary>
    public string Name { get; }

    /// <summary>What the profile is for.</summary>
    public string Description { get; }

    /// <summary>The profile's apply scope.</summary>
    public string ScopeLabel { get; }

    /// <summary>The profile's signing state.</summary>
    public ProfileSignatureStatus Signature { get; }

    /// <summary>The localized signing-state label.</summary>
    public string SignatureLabel { get; }

    /// <summary>The signing state's badge color.</summary>
    public Tone SignatureTone { get; }

    /// <summary>The profile's icon.</summary>
    public string Glyph { get; }

    /// <summary>True for a built-in profile.</summary>
    public bool IsBuiltIn { get; }

    /// <summary>Validation errors, if any.</summary>
    public IReadOnlyList<string> Errors { get; }

    /// <summary>The joined error text, or null when valid.</summary>
    public string? ErrorsText => Errors.Count == 0 ? null : string.Join("; ", Errors);

    /// <summary>Whether the profile is valid and can be applied.</summary>
    public bool IsValid { get; }

    /// <summary>The entries the profile resolves to on this machine.</summary>
    public IReadOnlyList<TweakDefinition> ResolvedEntries { get; }

    /// <summary>How many entries the profile would apply.</summary>
    public int EntryCount { get; }

    /// <summary>A plain-language "N settings on this PC" (or the cannot-apply reason).</summary>
    public string EntryCountLabel { get; }

    /// <summary>What the profile does in each category, in display order: its level and how many settings it selects here.</summary>
    public IReadOnlyList<ProfileCategoryViewModel> Categories { get; }

    /// <summary>Plain-language lines for how the profile applies (risk ceiling, Draft, restore point, includes/excludes).</summary>
    public IReadOnlyList<string> OptionLines { get; }

    /// <summary>Spoken by screen readers for the list item.</summary>
    public override string ToString() => string.Create(CultureInfo.CurrentCulture, $"{Name}, {SignatureLabel}");
}
