using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Ephemeris;
using Xunit;

namespace PolarisDelta.Core.Tests;

[Collection(EphemerisCollection.Name)]
public sealed class HouseOfTests
{
    private readonly EphemerisService _eph;

    public HouseOfTests(EphemerisFixture fixture)
    {
        _eph = fixture.Service;
    }

    [Fact]
    public void HouseOf_assigns_by_cusp_arcs_including_wrap_through_aries()
    {
        // Carta de referencia J2000 Buenos Aires: ASC 320.15°, cúspide III 11.95° (la casa II cruza 0° Aries).
        double jd = _eph.JulianDay(2000, 1, 1, 12);
        HouseCusps h = _eph.CalculateHouses(jd, new GeoLocation(-34.6037, -58.3816, 25), HouseSystem.Placidus,
            ZodiacSettings.Tropical);
        Assert.Equal(1, h.HouseOf(h.Ascendant + 0.001));
        Assert.Equal(12, h.HouseOf(h.Ascendant - 0.001));
        Assert.Equal(2, h.HouseOf(0.0));
        Assert.Equal(2, h.HouseOf(359.0));
        Assert.Equal(10, h.HouseOf(h.Midheaven + 0.001));
        for (int i = 1; i <= 12; i++)
            Assert.Equal(i, h.HouseOf(h[i] + 0.0001));
    }
}
