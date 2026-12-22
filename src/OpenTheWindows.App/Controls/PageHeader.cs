// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Windows;
using System.Windows.Controls;
using OpenTheWindows.App.Navigation;

namespace OpenTheWindows.App.Controls;

/// <summary>
/// The heading every page starts with: its icon, title and a sentence saying what the page is
/// for, with the page's main actions (the content) on the right. The text comes from the
/// page's <see cref="NavigationItem"/>, so the rail and the page always agree.
/// </summary>
internal sealed class PageHeader : ContentControl
{
    private static readonly DependencyPropertyKey PagePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(Page), typeof(NavigationItem), typeof(PageHeader), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies <see cref="Page"/>.</summary>
    public static readonly DependencyProperty PageProperty = PagePropertyKey.DependencyProperty;

    /// <summary>Identifies <see cref="PageKey"/>.</summary>
    public static readonly DependencyProperty PageKeyProperty = DependencyProperty.Register(
        nameof(PageKey), typeof(string), typeof(PageHeader), new FrameworkPropertyMetadata(string.Empty, OnPageKeyChanged));

    /// <summary>The key of the page this heads.</summary>
    public string PageKey
    {
        get => (string)GetValue(PageKeyProperty);
        set => SetValue(PageKeyProperty, value);
    }

    /// <summary>The page <see cref="PageKey"/> names, or <see langword="null"/> before it is set.</summary>
    public NavigationItem? Page => (NavigationItem?)GetValue(PageProperty);

    private static void OnPageKeyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => d.SetValue(PagePropertyKey, e.NewValue is string { Length: > 0 } key ? ShellNavigation.Find(key) : null);
}
