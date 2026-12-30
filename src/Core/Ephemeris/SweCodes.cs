using System;
using PolarisDelta.Core.Astro;
using SwissEphNet;

namespace PolarisDelta.Core.Ephemeris;

/// <summary>Traducción de los tipos de Core a las constantes de Swiss Ephemeris.</summary>
internal static class SweCodes
{
    public static int BodyId(CelestialBody body) => body switch
    {
        CelestialBody.Sun => SwissEph.SE_SUN,
        CelestialBody.Moon => SwissEph.SE_MOON,
        CelestialBody.Mercury => SwissEph.SE_MERCURY,
        CelestialBody.Venus => SwissEph.SE_VENUS,
        CelestialBody.Mars => SwissEph.SE_MARS,
        CelestialBody.Jupiter => SwissEph.SE_JUPITER,
        CelestialBody.Saturn => SwissEph.SE_SATURN,
        CelestialBody.Uranus => SwissEph.SE_URANUS,
        CelestialBody.Neptune => SwissEph.SE_NEPTUNE,
        CelestialBody.Pluto => SwissEph.SE_PLUTO,
        CelestialBody.MeanNode => SwissEph.SE_MEAN_NODE,
        CelestialBody.TrueNode => SwissEph.SE_TRUE_NODE,
        CelestialBody.MeanLilith => SwissEph.SE_MEAN_APOG,
        CelestialBody.TrueLilith => SwissEph.SE_OSCU_APOG,
        CelestialBody.Eris => SwissEph.SE_AST_OFFSET + 136199,
        _ => throw new ArgumentOutOfRangeException(nameof(body), body, null),
    };

    public static char HouseSystemCode(HouseSystem system) => system switch
    {
        HouseSystem.Placidus => 'P',
        HouseSystem.Koch => 'K',
        HouseSystem.WholeSign => 'W',
        HouseSystem.Equal => 'E',
        HouseSystem.Regiomontanus => 'R',
        HouseSystem.Campanus => 'C',
        HouseSystem.Porphyry => 'O',
        HouseSystem.Topocentric => 'T',
        HouseSystem.Alcabitius => 'B',
        HouseSystem.Morinus => 'M',
        _ => throw new ArgumentOutOfRangeException(nameof(system), system, null),
    };

    /// <summary>
    /// Cuerpos que Swiss Ephemeris calcula analíticamente: el resultado no lleva el bit SEFLG_SWIEPH aunque
    /// los ficheros estén presentes, así que no se puede usar ese bit para detectar la caída a Moshier.
    /// </summary>
    public static bool IsAnalytic(CelestialBody body) =>
        body is CelestialBody.MeanNode or CelestialBody.MeanLilith;

    /// <summary>Ayanamsas que Swiss Ephemeris define por la posición de una estrella (o del centro galáctico).</summary>
    public static bool IsStarBased(Ayanamsa ayanamsa) =>
        ayanamsa is Ayanamsa.TrueCitra or Ayanamsa.TrueRevati or Ayanamsa.TruePushya or Ayanamsa.GalacticCenter0Sag
            or Ayanamsa.GalacticCenterCochrane;
}
