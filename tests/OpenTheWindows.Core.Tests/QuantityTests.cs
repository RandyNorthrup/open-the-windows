// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

namespace OpenTheWindows.Core.Tests;

/// <summary>A count is written with its noun in the right number.</summary>
public sealed class QuantityTests
{
    [Theory]
    [InlineData(0, "0 changes")]
    [InlineData(1, "1 change")]
    [InlineData(2, "2 changes")]
    public void The_noun_follows_the_count(int count, string expected) => Assert.Equal(expected, Quantity.Of(count, "change"));

    [Fact]
    public void An_irregular_plural_is_given()
    {
        Assert.Equal("1 thing needs", Quantity.Of(1, "thing needs", "things need"));
        Assert.Equal("3 things need", Quantity.Of(3, "thing needs", "things need"));
    }
}
