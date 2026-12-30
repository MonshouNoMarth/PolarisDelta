using System;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Ephemeris;
using Xunit;

namespace PolarisDelta.Core.Tests;

/// <summary>Política Zero-GC: las rutas pensadas para bucles por frame no deben asignar memoria.</summary>
[Collection(EphemerisCollection.Name)]
public sealed class ZeroAllocationTests
{
    private readonly EphemerisService _eph;

    public ZeroAllocationTests(EphemerisFixture fixture)
    {
        _eph = fixture.Service;
    }

    [Fact]
    public void Aspects_and_formatting_do_not_allocate()
    {
        BodyPosition[] positions =
        [
            new(CelestialBody.Sun, 10, 0, 1, 1, 0), new(CelestialBody.Moon, 130, 0, 1, 13, 0),
            new(CelestialBody.Mars, 190, 0, 1, 0.5, 0), new(CelestialBody.Saturn, 100, 0, 1, -0.03, 0),
        ];
        AspectDefinition[] defs = AspectDefinition.Major;
        var buffer = new Aspect[16];
        char[] text = new char[32];

        Run(positions, defs, buffer, text); // calentamiento (JIT)
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++)
            Run(positions, defs, buffer, text);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void SwissEphNet_calc_allocations_are_bounded()
    {
        // LIMITACIÓN CONOCIDA: SwissEphNet (port C#) asigna internamente ~7 KB por swe_calc_ut aunque el wrapper
        // use buffers preasignados. Por eso el scrubbing por frame no debe llamar a Swiss Ephemeris directamente
        // (ver PROGRESS.md: caché/interpolación de posiciones). Este test fija la cota para detectar regresiones.
        var options = CalculationOptions.Geocentric(ZodiacSettings.Tropical);
        double jd = _eph.JulianDay(2026, 12, 10, 0);
        for (int i = 0; i < 50; i++)
            _eph.TryCalculate(jd + i * 0.01, CelestialBody.Moon, options, out _, out _);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++)
            _eph.TryCalculate(jd + i * 0.001, CelestialBody.Moon, options, out _, out _);
        long perCall = (GC.GetAllocatedBytesForCurrentThread() - before) / 1000;
        Assert.InRange(perCall, 0, 8192);
    }

    private static void Run(BodyPosition[] positions, AspectDefinition[] defs, Aspect[] buffer, char[] text)
    {
        AspectCalculator.FindWithin(positions, defs, buffer);
        for (int i = 0; i < positions.Length; i++)
        {
            Dms.FromLongitude(positions[i].Longitude).FormatInSign(text);
            Dms.FormatSigned(positions[i].LongitudeSpeed, text);
        }
    }
}
