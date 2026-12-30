using PolarisDelta.Core.Astro;
using Xunit;

namespace PolarisDelta.Core.Tests;

public sealed class AspectTests
{
    private static BodyPosition At(CelestialBody body, double lon, double speed) =>
        new(body, lon, 0, 1, speed, 0);

    [Fact]
    public void Orb_is_distance_to_exact_angle_not_separation()
    {
        // Defecto del prototipo: una oposición mostraba "orbe" ≈ 178°.
        Assert.True(AspectCalculator.TryFind(At(CelestialBody.Sun, 10, 1), At(CelestialBody.Mars, 188, 0.5),
            AspectDefinition.Major, out Aspect a));
        Assert.Equal(AspectType.Opposition, a.Type);
        Assert.Equal(178, a.Separation, 10);
        Assert.Equal(2, a.Orb, 10);
    }

    [Fact]
    public void Aspect_carries_max_orb_of_its_definition()
    {
        // La rueda gradúa el grosor con el orbe de la definición que detectó el aspecto, no con una tabla fija.
        AspectDefinition[] custom = [new(AspectType.Square, 90, 2)];
        Assert.True(AspectCalculator.TryFind(At(CelestialBody.Sun, 0, 1), At(CelestialBody.Mars, 91, 0.5), custom,
            out Aspect a));
        Assert.Equal(2, a.MaxOrb, 10);
        Assert.Equal(0.5, a.Exactness, 10);
    }

    [Fact]
    public void Conjunction_across_zero_aries()
    {
        Assert.True(AspectCalculator.TryFind(At(CelestialBody.Venus, 359, 1.2), At(CelestialBody.Mars, 2, 0.7),
            AspectDefinition.Major, out Aspect a));
        Assert.Equal(AspectType.Conjunction, a.Type);
        Assert.Equal(3, a.Orb, 10);
        // Venus (más rápida) va detrás de Marte y lo alcanza: aplicativo.
        Assert.True(a.IsApplying);
    }

    [Fact]
    public void Faster_body_past_exact_is_separating()
    {
        Assert.True(AspectCalculator.TryFind(At(CelestialBody.Moon, 95, 13), At(CelestialBody.Saturn, 3, 0.03),
            AspectDefinition.Major, out Aspect a));
        Assert.Equal(AspectType.Square, a.Type);
        Assert.Equal(2, a.Orb, 10);
        Assert.False(a.IsApplying);
    }

    [Fact]
    public void Opposition_approaching_180_is_applying()
    {
        // Separación 176° y creciendo → hacia 180°.
        Assert.True(AspectCalculator.TryFind(At(CelestialBody.Sun, 0, 1), At(CelestialBody.Moon, 176, 13),
            AspectDefinition.Major, out Aspect a));
        Assert.Equal(AspectType.Opposition, a.Type);
        Assert.True(a.IsApplying);

        // Mismo caso medido por el otro lado (delta negativo).
        Assert.True(AspectCalculator.TryFind(At(CelestialBody.Sun, 0, 1), At(CelestialBody.Moon, 184, -13),
            AspectDefinition.Major, out Aspect b));
        Assert.True(b.IsApplying);
    }

    [Fact]
    public void Retrograde_body_moving_away_is_separating()
    {
        // Mercurio retrógrado 2° por delante de Venus directa: se acercan, aplicativo.
        Assert.True(AspectCalculator.TryFind(At(CelestialBody.Venus, 100, 1.2), At(CelestialBody.Mercury, 102, -0.5),
            AspectDefinition.Major, out Aspect a));
        Assert.True(a.IsApplying);
        // Mercurio retrógrado 2° por detrás de Venus directa → se alejan: separativo.
        Assert.True(AspectCalculator.TryFind(At(CelestialBody.Venus, 100, 1.2), At(CelestialBody.Mercury, 98, -0.5),
            AspectDefinition.Major, out Aspect b));
        Assert.False(b.IsApplying);
    }

    [Fact]
    public void Out_of_orb_returns_false()
    {
        Assert.False(AspectCalculator.TryFind(At(CelestialBody.Sun, 0, 1), At(CelestialBody.Mars, 45, 0.5),
            AspectDefinition.Major, out _));
    }

    [Fact]
    public void FindWithin_reports_every_pair_once()
    {
        BodyPosition[] p =
        [
            At(CelestialBody.Sun, 0, 1), At(CelestialBody.Moon, 120, 13), At(CelestialBody.Mars, 240, 0.5),
        ];
        var buffer = new Aspect[3];
        int n = AspectCalculator.FindWithin(p, AspectDefinition.Major, buffer);
        Assert.Equal(3, n); // gran trígono
        foreach (Aspect a in buffer)
            Assert.Equal(AspectType.Trine, a.Type);
    }
}
