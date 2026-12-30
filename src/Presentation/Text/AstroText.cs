using System;
using System.Globalization;
using System.Linq;
using PolarisDelta.Core.Astro;

namespace PolarisDelta.Presentation.Text;

/// <summary>Nombres y glifos en español para la interfaz.</summary>
public static class AstroText
{
    private static readonly string[] SignNames =
    [
        "Aries", "Tauro", "Géminis", "Cáncer", "Leo", "Virgo",
        "Libra", "Escorpio", "Sagitario", "Capricornio", "Acuario", "Piscis",
    ];

    // U+FE0E (selector de variación 15): presentación de texto monocroma; sin él, los signos (que Unicode
    // presenta como emoji por defecto) se dibujan con la fuente emoji en color.
    private static readonly string[] SignGlyphs =
    [
        "♈\uFE0E", "♉\uFE0E", "♊\uFE0E", "♋\uFE0E", "♌\uFE0E", "♍\uFE0E",
        "♎\uFE0E", "♏\uFE0E", "♐\uFE0E", "♑\uFE0E", "♒\uFE0E", "♓\uFE0E",
    ];

    private static readonly string[] Roman = ["I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X", "XI", "XII"];

    public static string Sign(ZodiacSign sign) => SignNames[(int)sign];

    public static string SignGlyph(ZodiacSign sign) => SignGlyphs[(int)sign];

    public static string House(int house) => house is >= 1 and <= 12 ? Roman[house - 1] : "—";

    public static string Body(CelestialBody body) => body switch
    {
        CelestialBody.Sun => "Sol",
        CelestialBody.Moon => "Luna",
        CelestialBody.Mercury => "Mercurio",
        CelestialBody.Venus => "Venus",
        CelestialBody.Mars => "Marte",
        CelestialBody.Jupiter => "Júpiter",
        CelestialBody.Saturn => "Saturno",
        CelestialBody.Uranus => "Urano",
        CelestialBody.Neptune => "Neptuno",
        CelestialBody.Pluto => "Plutón",
        CelestialBody.MeanNode => "Nodo N. medio",
        CelestialBody.TrueNode => "Nodo N. verd.",
        CelestialBody.MeanLilith => "Lilith media",
        CelestialBody.TrueLilith => "Lilith osc.",
        CelestialBody.Eris => "Eris",
        _ => body.ToString(),
    };

    public static string BodyGlyph(CelestialBody body) => body switch
    {
        CelestialBody.Sun => "☉",
        CelestialBody.Moon => "☽",
        CelestialBody.Mercury => "☿",
        CelestialBody.Venus => "♀",
        CelestialBody.Mars => "♂",
        CelestialBody.Jupiter => "♃",
        CelestialBody.Saturn => "♄",
        CelestialBody.Uranus => "♅",
        CelestialBody.Neptune => "♆",
        CelestialBody.Pluto => "♇",
        CelestialBody.MeanNode or CelestialBody.TrueNode => "☊",
        CelestialBody.MeanLilith or CelestialBody.TrueLilith => "⚸",
        CelestialBody.Eris => "⯰",
        _ => "·",
    };

    public static string AspectGlyph(AspectType type) => type switch
    {
        AspectType.Conjunction => "☌",
        AspectType.Sextile => "⚹",
        AspectType.Square => "□",
        AspectType.Trine => "△",
        AspectType.Opposition => "☍",
        _ => "·",
    };

    /// <summary>Abreviatura de 3 letras de la dignidad esencial ("" si no tiene).</summary>
    public static string DignityShort(EssentialDignity dignity) => dignity switch
    {
        EssentialDignity.Domicile => "Dom",
        EssentialDignity.Exaltation => "Exa",
        EssentialDignity.Detriment => "Det",
        EssentialDignity.Fall => "Caí",
        _ => "",
    };

    /// <summary>Cazimi o combustión respecto al Sol (columna «Sol» de la tabla).</summary>
    public static string SolarProximityShort(Core.Astro.SolarProximity proximity) => proximity switch
    {
        Core.Astro.SolarProximity.Cazimi => "Caz",
        Core.Astro.SolarProximity.Combust => "Cmb",
        _ => "",
    };

    public static string AyanamsaName(Ayanamsa ayanamsa) => ayanamsa switch
    {
        Ayanamsa.FaganBradley => "Fagan/Bradley",
        Ayanamsa.Lahiri => "Lahiri",
        Ayanamsa.DeLuce => "De Luce",
        Ayanamsa.Raman => "Raman",
        Ayanamsa.Ushashashi => "Ushashashi",
        Ayanamsa.Krishnamurti => "Krishnamurti",
        Ayanamsa.DjwhalKhul => "Djwhal Khul",
        Ayanamsa.Yukteshwar => "Yukteshwar",
        Ayanamsa.JnBhasin => "J.N. Bhasin",
        Ayanamsa.BabylonianHuber => "Babilónica (Huber)",
        Ayanamsa.Aldebaran15Tau => "Aldebarán 15° Tau",
        Ayanamsa.Hipparchos => "Hiparco",
        Ayanamsa.Sassanian => "Sasánida",
        Ayanamsa.GalacticCenter0Sag => "Centro galáctico 0° Sag",
        Ayanamsa.J2000 => "J2000",
        Ayanamsa.TrueCitra => "Citra verdadera",
        Ayanamsa.TrueRevati => "Revati verdadera",
        Ayanamsa.TruePushya => "Pushya verdadera",
        Ayanamsa.GalacticCenterCochrane => "Centro galáctico (Cochrane)",
        _ => "Ayanamsa",
    };

    public static string Aspect(AspectType type) => type switch
    {
        AspectType.Conjunction => "Conjunción",
        AspectType.Sextile => "Sextil",
        AspectType.Square => "Cuadratura",
        AspectType.Trine => "Trígono",
        AspectType.Opposition => "Oposición",
        _ => type.ToString(),
    };

    public static string Dignity(EssentialDignity dignity) => dignity switch
    {
        EssentialDignity.Domicile => "Domicilio",
        EssentialDignity.Exaltation => "Exaltación",
        EssentialDignity.Detriment => "Detrimento",
        EssentialDignity.Fall => "Caída",
        _ => "",
    };

    public static string SolarProximity(Core.Astro.SolarProximity p) => p switch
    {
        Core.Astro.SolarProximity.Cazimi => "Cazimi",
        Core.Astro.SolarProximity.Combust => "Combusto",
        _ => "",
    };

    public static string HouseSystem(Core.Astro.HouseSystem system) => system switch
    {
        Core.Astro.HouseSystem.Placidus => "Placidus",
        Core.Astro.HouseSystem.Koch => "Koch",
        Core.Astro.HouseSystem.WholeSign => "Signos enteros",
        Core.Astro.HouseSystem.Equal => "Iguales",
        Core.Astro.HouseSystem.Regiomontanus => "Regiomontanus",
        Core.Astro.HouseSystem.Campanus => "Campanus",
        Core.Astro.HouseSystem.Porphyry => "Porfirio",
        Core.Astro.HouseSystem.Topocentric => "Topocéntrico",
        Core.Astro.HouseSystem.Alcabitius => "Alcabitius",
        Core.Astro.HouseSystem.Morinus => "Morinus",
        _ => system.ToString(),
    };

    public static string Zodiac(ZodiacSettings zodiac) =>
        zodiac.IsSidereal ? "Sideral (" + AyanamsaName(zodiac.Ayanamsa) + ")" : "Tropical";

    /// <summary>
    /// Coordenadas geográficas para la interfaz: <c>40.4165°N 3.7026°W</c> con <paramref name="decimals"/>
    /// decimales. Asigna: solo para acciones del usuario, no para <c>_Draw</c>.
    /// </summary>
    public static string Coordinates(double latitude, double longitude, int decimals = 4)
    {
        string format = decimals switch { 2 => "F2", 5 => "F5", _ => "F4" };
        return Math.Abs(latitude).ToString(format, CultureInfo.InvariantCulture) + (latitude >= 0 ? "°N " : "°S ") +
               Math.Abs(longitude).ToString(format, CultureInfo.InvariantCulture) + (longitude >= 0 ? "°E" : "°W");
    }

    /// <summary>Longitud dentro del signo y signo: <c>Leo 12°34'56"</c> (redondeo al segundo, como las tablas).</summary>
    public static string ZodiacalShort(double longitude)
    {
        Dms dms = Dms.FromLongitude(longitude);
        return Sign(dms.Sign) + " " + dms;
    }

    // ───────────────────────── Estrellas fijas ─────────────────────────

    private static readonly string[] RoyalNames = ["Aldebarán", "Régulo", "Antares", "Fomalhaut"];
    private static readonly string[] RoyalGuardians = ["Este", "Norte", "Oeste", "Sur"];
    private static readonly string[] RoyalPersianNames = ["Tascheter", "Venant", "Satevis", "Haftorang"];
    private static readonly string[] RoyalSeasonPoints =
        ["equinoccio de primavera", "solsticio de verano", "equinoccio de otoño", "solsticio de invierno"];

    /// <summary>Nombre en español de la Estrella Real <paramref name="index"/> (orden de <see cref="Core.Stars.RoyalStars"/>).</summary>
    public static string RoyalStar(int index) => RoyalNames[index];

    /// <summary>Punto cardinal que custodiaba en la tradición persa (Este, Norte, Oeste, Sur).</summary>
    public static string RoyalGuardian(int index) => RoyalGuardians[index];

    /// <summary>Nombre persa tradicional (Tascheter, Venant, Satevis, Haftorang).</summary>
    public static string RoyalPersianName(int index) => RoyalPersianNames[index];

    /// <summary>Punto equinoccial o solsticial cercano hacia el 3000 a. C.</summary>
    public static string RoyalSeasonPoint(int index) => RoyalSeasonPoints[index];

    private static readonly (string Abbreviation, string Letter)[] GreekLetters =
    [
        ("omi", "ο"), ("ome", "ω"), ("al", "α"), ("be", "β"), ("ga", "γ"), ("de", "δ"), ("ep", "ε"), ("ze", "ζ"),
        ("et", "η"), ("th", "θ"), ("io", "ι"), ("ka", "κ"), ("la", "λ"), ("mu", "μ"), ("nu", "ν"), ("xi", "ξ"),
        ("pi", "π"), ("rh", "ρ"), ("si", "σ"), ("ta", "τ"), ("up", "υ"), ("ph", "φ"), ("ch", "χ"), ("ps", "ψ"),
    ];

    private const string Superscripts = "⁰¹²³⁴⁵⁶⁷⁸⁹";

    /// <summary>
    /// Designación de <c>sefstars.txt</c> legible: <c>alTau</c> → «α Tau», <c>al-2Cap</c> → «α² Cap», <c>alCMa</c> →
    /// «α CMa», <c>109Vir</c> → «109 Vir», <c>gEri</c> → «g Eri», <c>61CygA</c> → «61 Cyg A»; el resto (M31, SgrA*,
    /// HD168442) sin cambios. Asigna: se llama al cargar el catálogo.
    /// </summary>
    public static string StarDesignation(string nomenclature)
    {
        // Constelación: abreviatura IAU de 3 letras (mayúscula inicial) y, opcionalmente, la componente A/B.
        int k = 0;
        while (k < nomenclature.Length && !char.IsUpper(nomenclature[k])) k++;
        string head = nomenclature[..k];
        string rest = nomenclature[k..];
        if (head.Length == 0 || !(rest.Length == 3 || (rest.Length == 4 && rest[3] is 'A' or 'B')) ||
            !rest.All(char.IsLetter))
            return nomenclature;
        string constellation = rest.Length == 4 ? rest[..3] + " " + rest[3] : rest;

        if (head.All(char.IsDigit)) return head + " " + constellation; // Flamsteed
        if (head.Length == 1 && char.IsLower(head[0])) return head + " " + constellation; // Bayer latina
        foreach ((string abbreviation, string letter) in GreekLetters)
        {
            if (!head.StartsWith(abbreviation, StringComparison.Ordinal)) continue;
            string index = head[abbreviation.Length..];
            if (index.Length == 0) return letter + " " + constellation;
            if (index.Length >= 2 && index[0] == '-' && index[1..].All(char.IsDigit))
                return letter + string.Concat(index[1..].Select(c => Superscripts[c - '0'])) + " " + constellation;
        }

        return nomenclature;
    }
}
