using System;

namespace PolarisDelta.Core.Astro;

/// <summary>Utilidades angulares en grados (double).</summary>
public static class AngleMath
{
    /// <summary>Normaliza a [0, 360).</summary>
    public static double Normalize360(double degrees)
    {
        double r = degrees % 360.0;
        if (r < 0) r += 360.0;
        // -1e-15 % 360 + 360 puede redondear a 360 exacto.
        return r >= 360.0 ? 0.0 : r;
    }

    /// <summary>Normaliza a (-180, 180].</summary>
    public static double Normalize180(double degrees)
    {
        double r = Normalize360(degrees);
        return r > 180.0 ? r - 360.0 : r;
    }

    /// <summary>Separación angular mínima entre dos longitudes, en [0, 180].</summary>
    public static double Separation(double a, double b) => Math.Abs(Normalize180(b - a));

    public static ZodiacSign SignOf(double longitude) => (ZodiacSign)((int)(Normalize360(longitude) / 30.0) % 12);
}
