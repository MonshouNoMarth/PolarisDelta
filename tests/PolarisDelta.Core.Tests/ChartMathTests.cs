using PolarisDelta.Core.Astro;
using Xunit;

namespace PolarisDelta.Core.Tests;

public sealed class ChartMathTests
{
    [Theory]
    [InlineData(100, 50, true)]   // Sol entre ASC-180 y ASC por el lado de las casas XII..VII → diurna
    [InlineData(100, 290, true)]  // Sol cerca del MC (ASC + 270 ≈ casa X)
    [InlineData(100, 190, false)] // Sol en casa IV
    [InlineData(0, 270, true)]
    [InlineData(0, 90, false)]
    [InlineData(300, 100, false)]
    public void IsDayChart_uses_sun_above_horizon(double asc, double sun, bool expected) =>
        Assert.Equal(expected, ArabicParts.IsDayChart(sun, asc));

    [Fact]
    public void Prototype_day_night_bug_case()
    {
        // Con ASC 100° y Sol 50° el prototipo decía "nocturna" (50 > 280 es falso); el Sol está en casa XII.
        Assert.True(ArabicParts.IsDayChart(50, 100));
        // Fortuna diurna = ASC + Luna − Sol
        Assert.Equal(AngleMath.Normalize360(100 + 200 - 50), ArabicParts.PartOfFortune(100, 50, 200), 12);
    }

    [Fact]
    public void Night_fortune_reverses_luminaries()
    {
        Assert.Equal(AngleMath.Normalize360(0 + 90 - 300), ArabicParts.PartOfFortune(0, 90, 300), 12);
    }

    [Fact]
    public void Dignities_classification()
    {
        Assert.Equal(EssentialDignity.Domicile, Dignities.Of(CelestialBody.Mars, ZodiacSign.Scorpio));
        Assert.Equal(EssentialDignity.Exaltation, Dignities.Of(CelestialBody.Saturn, ZodiacSign.Libra));
        Assert.Equal(EssentialDignity.Detriment, Dignities.Of(CelestialBody.Venus, ZodiacSign.Aries));
        Assert.Equal(EssentialDignity.Fall, Dignities.Of(CelestialBody.Sun, ZodiacSign.Libra));
        Assert.Equal(EssentialDignity.None, Dignities.Of(CelestialBody.Jupiter, ZodiacSign.Leo));
    }

    [Fact]
    public void Cazimi_and_combust()
    {
        var mercury = new BodyPosition(CelestialBody.Mercury, 100.2, 0, 1, 1, 0);
        Assert.Equal(SolarProximity.Cazimi, Dignities.SolarProximityOf(mercury, 100));
        var venus = new BodyPosition(CelestialBody.Venus, 108, 0, 1, 1, 0);
        Assert.Equal(SolarProximity.Combust, Dignities.SolarProximityOf(venus, 100));
        var node = new BodyPosition(CelestialBody.TrueNode, 100, 0, 1, -0.05, 0);
        Assert.Equal(SolarProximity.None, Dignities.SolarProximityOf(node, 100));
        var pluto = new BodyPosition(CelestialBody.Pluto, 101, 0, 30, 0.02, 0);
        Assert.Equal(SolarProximity.None, Dignities.SolarProximityOf(pluto, 100));
    }
}
