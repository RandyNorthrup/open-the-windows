// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Windows;
using OpenTheWindows.App.Converters;
using OpenTheWindows.App.ViewModels;

namespace OpenTheWindows.App.Tests.Converters;

/// <summary>An element shows for the listed enum names, for a switched-off flag, and for an empty count.</summary>
public sealed class EnumToVisibilityConverterTests
{
    private static readonly EnumToVisibilityConverter Converter = new();

    [Theory]
    [InlineData(ApplyFlowStage.Preview, "Preview", Visibility.Visible)]
    [InlineData(ApplyFlowStage.Preview, "Planning, Preview", Visibility.Visible)]
    [InlineData(ApplyFlowStage.Failed, "Planning,Preview", Visibility.Collapsed)]
    [InlineData(false, "False", Visibility.Visible)]
    [InlineData(true, "False", Visibility.Collapsed)]
    [InlineData(0, "0", Visibility.Visible)]
    [InlineData(3, "0", Visibility.Collapsed)]
    [InlineData(null, "0", Visibility.Collapsed)]
    public void Shows_the_element_only_for_a_listed_value(object? value, string parameter, Visibility expected)
        => Assert.Equal(expected, Converter.Convert(value, typeof(Visibility), parameter, CultureInfo.InvariantCulture));

    [Fact]
    public void Does_not_convert_back()
        => Assert.Throws<NotSupportedException>(() => Converter.ConvertBack(Visibility.Visible, typeof(bool), null, CultureInfo.InvariantCulture));
}
