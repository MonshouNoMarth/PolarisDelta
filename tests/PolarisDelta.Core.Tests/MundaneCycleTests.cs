using System;
using System.Linq;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Cycles;
using PolarisDelta.Core.Ephemeris;
using Xunit;

namespace PolarisDelta.Core.Tests;

/// <summary>Ciclos de Mundial: preselecciones y grandes conjunciones frente a Swiss Ephemeris C 2.10.03.</summary>
[Collection(EphemerisCollection.Name)]
public sealed class MundaneCycleTests
{
    private readonly EphemerisService _eph;

    public MundaneCycleTests(EphemerisFixture fixture)
    {
        _eph = fixture.Service;
    }

    [Fact]
    public void Every_preset_builds_a_valid_query_of_all_pairs_without_natal_points()
    {
        foreach (MundaneCyclePreset preset in MundaneCyclePreset.All)
        {
            CycleQuery q = preset.ToQuery(2451544.5, 2451544.5 + 3650, ZodiacSettings.Tropical);
            Assert.Null(q.Validate());
            Assert.Empty(q.NatalBodies);
            Assert.True(q.IncludeTransitPairs);
            int n = preset.Bodies.Length;
            Assert.Equal(n * (n - 1) / 2 + n * q.IngressCount, q.PairCount);
            Assert.Equal(preset.Ingresses, q.Ingresses);
            // La consulta no comparte los arrays de la preselección.
            Assert.NotSame(preset.Bodies, q.TransitBodies);
            if (preset.Aspects.Length == 0) continue;
            Assert.NotSame(preset.Aspects, q.Aspects);
        }
    }

    [Fact]
    public void Great_conjunction_preset_matches_two_centuries_of_swiss_ephemeris_c()
    {
        CycleReferenceCase c = CycleReferenceData.Cases.Single(x => x.Name == "JupiterSaturnGreatConjunctions1801to2000");
        CycleSearchResult result = new CycleSearch(_eph)
            .Run(MundaneCyclePreset.GreatConjunction.ToQuery(c.StartJd, c.EndJd, ZodiacSettings.Tropical));

        Assert.Equal(c.Events.Length, result.Events.Length);
        for (int i = 0; i < c.Events.Length; i++)
        {
            CycleEvent e = result.Events[i];
            double arcsec = Math.Abs(e.JulianDayUt - c.Events[i].JulianDayUt) * Math.Abs(e.RelativeSpeed) * 3600;
            Assert.True(arcsec < 1.0, $"#{i}: {arcsec:F3}\"");
            Assert.Equal(CelestialBody.Jupiter, e.Transit);
            Assert.Equal(CelestialBody.Saturn, e.Target);
            Assert.False(e.TargetIsNatal);
        }

        // 1940–41 y 1980–81 son triples (retrogradación): una serie de 3 pasadas cada una.
        Assert.Equal(2, result.RepeatedSeriesCount);
    }
}
