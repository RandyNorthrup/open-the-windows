// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using OpenTheWindows.App.Navigation;
using OpenTheWindows.App.Resources;
using OpenTheWindows.Core.Engine;
using OpenTheWindows.Core.Journal;
using OpenTheWindows.Core.Model;

namespace OpenTheWindows.App.ViewModels;

/// <summary>
/// The Guide page: the four steps from looking to undoing, what the levels, risk badges and
/// results mean, and answers to common questions. The words and colors come from
/// <see cref="DisplayLabels"/> and <see cref="Tones"/>, so the guide matches the other pages.
/// </summary>
internal sealed class GuideViewModel : IPageViewModel
{
    /// <summary>The four steps of using the app, shared with the dashboard.</summary>
    public static IReadOnlyList<GuideTopic> Steps { get; } =
    [
        new(Glyphs.Search, "1. Look", "Check this PC to see what is already set. Checking only reads; it changes nothing."),
        new(Glyphs.Checklist, "2. Choose", "Pick a profile for a sensible set, or open a page and tick the settings you want."),
        new(Glyphs.CheckCircle, "3. Review and apply", "See exactly what will change. Nothing happens until you confirm."),
        new(Glyphs.Undo, "4. Undo any time", "Every change is recorded with the value it replaced. History puts it back."),
    ];

    /// <inheritdoc />
    public string Key => PageKeys.Guide;

    /// <inheritdoc />
    public string Title => Strings.Nav_Guide;

    /// <summary>The levels, lowest first.</summary>
    public IReadOnlyList<LevelOption> Levels { get; } = LevelOption.All;

    /// <summary>The risk badges, mildest first.</summary>
    public IReadOnlyList<GuideTerm> Risks { get; } =
        [.. new[] { RiskTier.Safe, RiskTier.Caution, RiskTier.Advanced, RiskTier.Breaking }
            .Select(risk => new GuideTerm(DisplayLabels.For(risk), Tones.For(risk), DisplayLabels.Explain(risk)))];

    /// <summary>What a scan can say about a setting.</summary>
    public IReadOnlyList<GuideTerm> ScanResults { get; } =
    [
        Term(ComplianceState.Compliant, "This PC already has the setting."),
        Term(ComplianceState.Drift, "This PC does not have it. That is a choice, not a fault."),
        Term(ComplianceState.Managed, "Your organization controls it, so this app leaves it alone."),
        Term(ComplianceState.NotApplicable, "It does not exist on this edition or build of Windows."),
        Term(ComplianceState.Unknown, "The current value could not be read."),
    ];

    /// <summary>What can happen to a setting in a run.</summary>
    public IReadOnlyList<GuideTerm> RunResults { get; } =
    [
        Term(ApplyState.Applied, "The setting was changed, checked and recorded."),
        Term(ApplyState.Skipped, "It was already set, so there was nothing to do."),
        Term(ApplyState.Managed, "Your organization controls it, so it was left alone."),
        Term(ApplyState.Refused, "It was not attempted. The result says why."),
        Term(ApplyState.RolledBack, "Something in the run failed, so this change was put back."),
        Term(ApplyState.Failed, "It could not be changed. The rest of the run was put back."),
    ];

    /// <summary>Common questions.</summary>
    public IReadOnlyList<GuideTopic> Questions { get; } =
    [
        new(Glyphs.Undo, "Something stopped working after I applied changes. What now?",
            "Open History, select the run and choose “Undo run”. If you know which setting it was, select it and choose “Undo setting” instead. “Undo everything” puts back every run this app made."),
        new(Glyphs.Apps, "Can removed apps be put back?",
            "Not by this app: Windows has no undo for removing one. Most can be installed again from the Microsoft Store. Each setting says how under “How to undo it”, so check there before you apply."),
        new(Glyphs.Restart, "Why does it ask for a restart?",
            "Windows reads some settings only when you sign in or start up. The badge on a setting says which restart it needs, and the result says what the whole run needs."),
        new(Glyphs.Briefcase, "What does “Managed” mean?",
            "A company, school or management tool sets that value by policy. This app leaves it alone."),
        new(Glyphs.Document, "What is a draft?",
            "A setting that has sources but was not yet verified on a test PC. Levels and built-in profiles do not select drafts. You can still tick one yourself."),
        new(Glyphs.Shield, "Will it turn off Windows Update or Microsoft Defender?",
            "No. You can pause updates or stay on a release, but this app never disables Windows Update, Microsoft Defender or User Account Control."),
        new(Glyphs.Lock, "Does this app send anything?",
            "No. It has no telemetry. It goes online only when you ask it to check for a new version. Windows itself may go online when you hide an update or put an optional feature back."),
        new(Glyphs.Code, "Can I do this from the command line?",
            "Yes. The otw command covers the same settings, profiles and history, which helps with scripts and with many PCs. Run “otw --help” to start."),
    ];

    private static GuideTerm Term(ComplianceState state, string description) => new(DisplayLabels.For(state), Tones.For(state), description);

    private static GuideTerm Term(ApplyState state, string description) => new(DisplayLabels.For(state), Tones.For(state), description);
}
