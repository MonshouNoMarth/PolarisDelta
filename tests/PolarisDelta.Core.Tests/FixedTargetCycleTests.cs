using System;
using System.Collections.Generic;
using System.Linq;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Cycles;
using PolarisDelta.Core.Ephemeris;
using Xunit;

namespace PolarisDelta.Core.Tests;

/// <summary>
/// Ciclos con referencias fijas frente a Swiss Ephemeris C 2.10.03: ingresiones del Sol (comparadas con
/// <c>swe_solcross_ut</c>, un algoritmo independiente), ingresos de signo de Marte y aspectos a ASC/MC natales
/// (calculados con <c>swe_houses_ex</c>), en tropical y Lahiri.
/// </summary>
[Collection(EphemerisCollection.Name)]
public sealed class FixedTargetCycleTests
{
    private readonly EphemerisService _eph;

    public FixedTargetCycleTests(EphemerisFixture fixture)
    {
        _eph = fixture.Service;
    }

    private static FixedReferenceCase[] AllCases =>
        [.. CycleReferenceData.FixedCases, .. EarlyCycleReferenceData.FixedCases];

    public static TheoryData<string> CaseNames()
    {
        var data = new TheoryData<string>();
        foreach (FixedReferenceCase c in AllCases) data.Add(c.Name);
        return data;
    }

    [Theory]
    [MemberData(nameof(CaseNames))]
    public void Finds_the_same_instants_as_swiss_ephemeris_c(string name)
    {
        FixedReferenceCase c = AllCases.Single(x => x.Name == name);
        CycleSearchResult result = new CycleSearch(_eph).Run(QueryFor(c));

        Assert.Equal(c.Events.Length, result.Events.Length);
        for (int i = 0; i < c.Events.Length; i++)
        {
            FixedReferenceEvent expected = c.Events[i];
            CycleEvent actual = result.Events[i];
            Assert.Equal(expected.Angle, actual.PhaseAngle);
            if (c.Kind == "Angles")
            {
                Assert.Equal(CycleTargetKind.NatalAngle, actual.TargetKind);
                Assert.Equal((ChartAngle)expected.Key, actual.TargetAngle);
                Assert.True(actual.TargetIsNatal);
            }
            else
            {
                Assert.Equal(CycleTargetKind.SignIngress, actual.TargetKind);
                Assert.Equal((ZodiacSign)expected.Key, actual.TargetSign);
                Assert.Equal(30.0 * expected.Key, actual.TargetLongitude);
                Assert.False(actual.TargetIsNatal);
            }

            Assert.True(actual.TargetIsFixed);
            Assert.Equal(0, actual.TargetSpeed);
            double arcsec = Math.Abs(actual.JulianDayUt - expected.JulianDayUt) * Math.Abs(actual.RelativeSpeed) * 3600;
            Assert.True(arcsec < 1.0, $"{c.Name} #{i}: {arcsec:F3}\" (Δt {(actual.JulianDayUt - expected.JulianDayUt) * 86400:F1} s)");
            Assert.True(actual.ResidualArcsec < 0.001, $"{c.Name} #{i}: residuo {actual.ResidualArcsec}\"");
        }
    }

    [Fact]
    public void Retrograde_sign_ingresses_form_series()
    {
        // Marte retrógrado en 2027 cruza tres veces el comienzo de Virgo (ingreso, retroceso a Leo, reingreso).
        FixedReferenceCase c = CycleReferenceData.FixedCases.Single(x => x.Name == "MarsSignIngresses2026to2028");
        CycleSearchResult result = new CycleSearch(_eph).Run(QueryFor(c));
        CycleEvent[] virgo = result.Events.Where(e => e.TargetSign == ZodiacSign.Virgo).ToArray();
        Assert.Equal([1, 2, 3], virgo.Select(e => e.Pass));
        Assert.All(virgo, e => Assert.Equal(3, e.PassCount));
        Assert.True(virgo[1].TransitSpeed < 0);
    }

    [Fact]
    public void Ingresses_ignore_the_aspect_selection_and_need_no_aspects()
    {
        var q = new CycleQuery
        {
            TransitBodies = [CelestialBody.Sun], Ingresses = IngressPoints.Cardinal, StartJd = 2461041.5,
            EndJd = 2461041.5 + 365.25,
        };
        Assert.Null(q.Validate());
        Assert.Equal(4, q.PairCount);
        CycleSearchResult result = new CycleSearch(_eph).Run(q);
        Assert.Equal([ZodiacSign.Aries, ZodiacSign.Cancer, ZodiacSign.Libra, ZodiacSign.Capricorn],
            result.Events.Select(e => e.TargetSign));
        Assert.All(result.Events, e => Assert.Equal(AspectType.Conjunction, e.Aspect));

        // Con aspectos elegidos sigue habiendo solo cruces (no cuadraturas al comienzo de Aries).
        CycleSearchResult withAspects = new CycleSearch(_eph).Run(new CycleQuery
        {
            TransitBodies = q.TransitBodies, Ingresses = q.Ingresses, StartJd = q.StartJd, EndJd = q.EndJd,
            Aspects = [AspectType.Square],
        });
        Assert.Equal(result.Events.Select(e => e.JulianDayUt), withAspects.Events.Select(e => e.JulianDayUt));
    }

    [Fact]
    public void Natal_angles_require_birth_place()
    {
        var q = new CycleQuery
        {
            TransitBodies = [CelestialBody.Jupiter], NatalAngles = [ChartAngle.Ascendant],
            NatalJulianDayUt = CycleReferenceData.NatalJd, Aspects = [AspectType.Conjunction], StartJd = 2461041.5,
            EndJd = 2461041.5 + 365,
        };
        Assert.Contains("lugar natal", q.Validate());
        Assert.Contains("Ángulo repetido", new CycleQuery
        {
            TransitBodies = q.TransitBodies, NatalAngles = [ChartAngle.Midheaven, ChartAngle.Midheaven],
            NatalJulianDayUt = q.NatalJulianDayUt, NatalLocation = new GeoLocation(40, -3), Aspects = q.Aspects,
            StartJd = q.StartJd, EndJd = q.EndJd,
        }.Validate());
    }

    [Fact]
    public void Target_keys_are_distinct_per_kind()
    {
        var keys = new HashSet<int>();
        foreach (CycleTargetKind kind in Enum.GetValues<CycleTargetKind>())
        for (int id = 0; id < 15; id++)
            Assert.True(keys.Add(CycleEvent.TargetKeyOf(kind, id)));
    }

    private static CycleQuery QueryFor(FixedReferenceCase c)
    {
        var aspects = new List<AspectType>();
        foreach (int angle in c.Angles)
        {
            AspectType a = CycleSearch.AspectOf(angle);
            if (!aspects.Contains(a)) aspects.Add(a);
        }

        bool angles = c.Kind == "Angles";
        return new CycleQuery
        {
            TransitBodies = [c.Transit],
            NatalAngles = angles ? [ChartAngle.Ascendant, ChartAngle.Midheaven] : [],
            NatalJulianDayUt = angles ? CycleReferenceData.NatalJd : null,
            NatalLocation = angles
                ? new GeoLocation(CycleReferenceData.NatalLatitude, CycleReferenceData.NatalLongitude)
                : null,
            Ingresses = c.Kind switch
            {
                "Cardinal" => IngressPoints.Cardinal,
                "AllSigns" => IngressPoints.AllSigns,
                _ => IngressPoints.None,
            },
            Aspects = angles ? aspects.ToArray() : [],
            StartJd = c.StartJd,
            EndJd = c.EndJd,
            Zodiac = c.Lahiri ? ZodiacSettings.Sidereal(Ayanamsa.Lahiri) : ZodiacSettings.Tropical,
        };
    }
}
