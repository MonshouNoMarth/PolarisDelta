using System;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Modules;
using Xunit;

namespace PolarisDelta.Core.Tests;

public sealed class CivilTimeTests
{
    [Fact]
    public void Madrid_winter_is_utc_plus_one()
    {
        DateTime utc = CivilTime.ToUtc(new DateTime(2001, 1, 1, 21, 0, 0), "Europe/Madrid");
        Assert.Equal(new DateTime(2001, 1, 1, 20, 0, 0, DateTimeKind.Utc), utc);
        Assert.Equal(DateTimeKind.Utc, utc.Kind);
    }

    [Fact]
    public void Madrid_summer_is_utc_plus_two()
    {
        DateTime utc = CivilTime.ToUtc(new DateTime(2026, 7, 1, 12, 0, 0), "Europe/Madrid");
        Assert.Equal(new DateTime(2026, 7, 1, 10, 0, 0, DateTimeKind.Utc), utc);
    }

    [Fact]
    public void Historical_rules_are_used_not_current_ones()
    {
        // EE. UU. cambió las fechas del horario de verano en 2007.
        Assert.Equal(new DateTime(2007, 3, 11, 7, 30, 0, DateTimeKind.Utc),
            CivilTime.ToUtc(new DateTime(2007, 3, 11, 3, 30, 0), "America/New_York"));
        Assert.Equal(new DateTime(2006, 3, 20, 17, 0, 0, DateTimeKind.Utc),
            CivilTime.ToUtc(new DateTime(2006, 3, 20, 12, 0, 0), "America/New_York"));
    }

    [Fact]
    public void Nonexistent_spring_forward_time_is_rejected()
    {
        Assert.Throws<ArgumentException>(() =>
            CivilTime.ToUtc(new DateTime(2026, 3, 29, 2, 30, 0), "Europe/Madrid"));
    }

    [Fact]
    public void Ambiguous_fall_back_time_requires_a_policy()
    {
        var local = new DateTime(2026, 10, 25, 2, 30, 0);
        Assert.Throws<ArgumentException>(() => CivilTime.ToUtc(local, "Europe/Madrid"));
        Assert.Equal(new DateTime(2026, 10, 25, 0, 30, 0, DateTimeKind.Utc),
            CivilTime.ToUtc(local, "Europe/Madrid", AmbiguousTimePolicy.PreferDaylightTime));
        Assert.Equal(new DateTime(2026, 10, 25, 1, 30, 0, DateTimeKind.Utc),
            CivilTime.ToUtc(local, "Europe/Madrid", AmbiguousTimePolicy.PreferStandardTime));
    }

    [Fact]
    public void Local_mean_time_uses_the_longitude_of_the_place()
    {
        // Madrid (3,70256° O): la hora local media va 14 min 48,6144 s por detrás de Greenwich.
        var local = new DateTime(1600, 1, 1, 12, 0, 0);
        DateTime utc = CivilTime.ToUtc(local, "LMT", -3.70256);
        Assert.Equal(DateTimeKind.Utc, utc.Kind);
        Assert.Equal(new DateTime(1600, 1, 1, 12, 14, 48, DateTimeKind.Utc).AddTicks(6_144_000), utc);
        // Este: Pekín (116,39723° E) adelanta 7 h 45 min 35,3352 s.
        Assert.Equal(new DateTime(1700, 1, 1, 4, 14, 24, DateTimeKind.Utc).AddTicks(6_648_000),
            CivilTime.ToUtc(new DateTime(1700, 1, 1, 12, 0, 0), "lmt", 116.39723));
        // Sin longitud no hay hora local media; con una zona IANA la longitud no cuenta.
        Assert.Throws<ArgumentException>(() => CivilTime.ToUtc(local, "LMT"));
        Assert.Equal(CivilTime.ToUtc(new DateTime(2026, 6, 1, 12, 0, 0), "Europe/Madrid"),
            CivilTime.ToUtc(new DateTime(2026, 6, 1, 12, 0, 0), "Europe/Madrid", 100.0));
        var birth = new BirthData(local, CivilTime.LocalMeanTime, new GeoLocation(40.4165, -3.70256));
        Assert.Equal(utc, birth.ToUtc());
    }

    [Theory]
    [InlineData(1492, 10, 12, 1492, 10, 21)]
    [InlineData(1582, 10, 4, 1582, 10, 14)]
    [InlineData(1700, 2, 29, 1700, 3, 11)]
    [InlineData(1752, 9, 2, 1752, 9, 13)]
    [InlineData(1200, 2, 29, 1200, 3, 7)]
    public void Julian_calendar_dates_convert_to_the_proleptic_gregorian_calendar(int y, int m, int d, int gy, int gm,
        int gd)
    {
        Assert.Equal(new DateTime(gy, gm, gd), JulianDate.JulianCalendarToGregorian(y, m, d));
    }

    [Fact]
    public void Julian_calendar_day_numbers_match_swe_julday()
    {
        // swe_julday(..., SE_JUL_CAL) de Swiss Ephemeris C 2.10.03 (pyswisseph).
        Assert.Equal(2266296.0, JulianDate.ToJulianDayFromJulianCalendar(1492, 10, 12, 12), 9);
        Assert.Equal(2159782.7708333335, JulianDate.ToJulianDayFromJulianCalendar(1201, 2, 29, 6.5), 9);
        Assert.Equal(2299159.5, JulianDate.ToJulianDayFromJulianCalendar(1582, 10, 4, 0), 9);
        Assert.Throws<ArgumentOutOfRangeException>(() => JulianDate.JulianCalendarToGregorian(1300, 2, 30));
        Assert.Throws<ArgumentOutOfRangeException>(() => JulianDate.JulianCalendarToGregorian(1301, 2, 29));
    }
}
