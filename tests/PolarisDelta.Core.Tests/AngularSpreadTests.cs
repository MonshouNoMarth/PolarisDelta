using System;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Layout;
using Xunit;

namespace PolarisDelta.Core.Tests;

public sealed class AngularSpreadTests
{
    [Fact]
    public void Separated_angles_are_unchanged()
    {
        double[] angles = [10, 50, 200, 300];
        var result = new double[4];
        AngularSpread.Spread(angles, 6, result, new int[4]);
        Assert.Equal(angles, result);
    }

    [Fact]
    public void Cluster_is_spread_symmetrically_and_keeps_order()
    {
        double[] angles = [100, 101, 102];
        var result = new double[3];
        AngularSpread.Spread(angles, 6, result, new int[3]);
        Assert.Equal(95, result[0], 6);
        Assert.Equal(101, result[1], 6);
        Assert.Equal(107, result[2], 6);
    }

    [Fact]
    public void Cluster_across_zero_degrees_is_spread()
    {
        double[] angles = [359, 1, 0.5];
        var result = new double[3];
        AngularSpread.Spread(angles, 5, result, new int[3]);
        AssertMinGap(result, 5);
        // Orden circular conservado: 359 → 0.5 → 1.
        Assert.True(AngleMath.Normalize180(result[2] - result[0]) > 0);
        Assert.True(AngleMath.Normalize180(result[1] - result[2]) > 0);
    }

    [Fact]
    public void Dense_random_sets_end_without_overlaps()
    {
        var random = new Random(7);
        var angles = new double[15];
        var result = new double[15];
        var order = new int[15];
        for (int k = 0; k < 500; k++)
        {
            double center = random.NextDouble() * 360;
            for (int i = 0; i < angles.Length; i++)
                angles[i] = center + random.NextDouble() * 60;
            AngularSpread.Spread(angles, 7, result, order);
            AssertMinGap(result, 7);
        }
    }

    [Fact]
    public void Spread_does_not_allocate()
    {
        double[] angles = [10, 11, 12, 13, 200, 201, 359, 0.2];
        var result = new double[8];
        var order = new int[8];
        AngularSpread.Spread(angles, 6, result, order);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++)
            AngularSpread.Spread(angles, 6, result, order);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    private static void AssertMinGap(double[] values, double minGap)
    {
        for (int i = 0; i < values.Length; i++)
        for (int j = i + 1; j < values.Length; j++)
            Assert.True(AngleMath.Separation(values[i], values[j]) >= minGap - 1e-6,
                $"{values[i]:F3} y {values[j]:F3} a menos de {minGap}°");
    }
}
