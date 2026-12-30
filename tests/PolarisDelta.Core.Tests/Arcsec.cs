using System;
using PolarisDelta.Core.Astro;
using Xunit;

namespace PolarisDelta.Core.Tests;

internal static class Arcsec
{
    public const double OneArcsecond = 1.0 / 3600.0;

    public static void AngleEqual(double expected, double actual, double toleranceArcsec, string what)
    {
        double diff = Math.Abs(AngleMath.Normalize180(actual - expected)) * 3600.0;
        Assert.True(diff <= toleranceArcsec,
            $"{what}: esperado {expected:F7}°, obtenido {actual:F7}°, diferencia {diff:F3}\" > {toleranceArcsec}\"");
    }

    public static void ValueEqual(double expected, double actual, double toleranceArcsec, string what)
    {
        double diff = Math.Abs(actual - expected) * 3600.0;
        Assert.True(diff <= toleranceArcsec,
            $"{what}: esperado {expected:F7}, obtenido {actual:F7}, diferencia {diff:F3}\" > {toleranceArcsec}\"");
    }
}
