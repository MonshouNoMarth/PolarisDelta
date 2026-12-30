using System;
using PolarisDelta.Core.Astro;
using Xunit;

namespace PolarisDelta.Core.Tests;

public sealed class AngleAndFormatTests
{
    [Theory]
    [InlineData(370, 10)]
    [InlineData(-10, 350)]
    [InlineData(360, 0)]
    [InlineData(-1e-15, 0)]
    public void Normalize360_wraps(double input, double expected) =>
        Assert.Equal(expected, AngleMath.Normalize360(input), 12);

    [Theory]
    [InlineData(359, 1, 2)]
    [InlineData(1, 359, 2)]
    [InlineData(10, 190, 180)]
    [InlineData(100, 280, 180)]
    public void Separation_is_minimal_arc(double a, double b, double expected) =>
        Assert.Equal(expected, AngleMath.Separation(a, b), 12);

    [Fact]
    public void Dms_rounds_to_nearest_arcsecond_with_carry_into_next_sign()
    {
        // 29°59'59.6" Aries → 0°00'00" Tauro
        Dms dms = Dms.FromLongitude(29 + 59 / 60.0 + 59.6 / 3600.0);
        Assert.Equal(ZodiacSign.Taurus, dms.Sign);
        Assert.Equal((0, 0, 0), (dms.Degrees, dms.Minutes, dms.Seconds));
    }

    [Fact]
    public void Dms_formats_degrees_minutes_seconds()
    {
        Dms dms = Dms.FromLongitude(281.4828663); // Sol natal de referencia: 11°28'58" Capricornio
        Assert.Equal(ZodiacSign.Capricorn, dms.Sign);
        Assert.Equal("11°28'58\"", dms.ToString());
    }

    [Fact]
    public void Dms_wraps_360_to_aries()
    {
        Dms dms = Dms.FromLongitude(359.99999);
        Assert.Equal(ZodiacSign.Aries, dms.Sign);
        Assert.Equal(0, dms.Degrees);
    }

    [Theory]
    [InlineData(-20.2247576, "-20°13'29\"")]
    [InlineData(2.5, "+02°30'00\"")]
    [InlineData(-0.0000001, "+00°00'00\"")]
    public void FormatSigned_writes_sign_and_dms(double value, string expected)
    {
        Span<char> buffer = stackalloc char[16];
        int n = Dms.FormatSigned(value, buffer);
        Assert.Equal(expected, new string(buffer[..n]));
    }
}
