using System;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Cycles;
using PolarisDelta.Core.Eclipses;
using PolarisDelta.Core.Export;
using PolarisDelta.Core.Stars;
using PolarisDelta.Core.Timeline;
using PolarisDelta.Presentation.Eclipses;
using PolarisDelta.Presentation.Text;

namespace PolarisDelta.Presentation.Export;

/// <summary>
/// Contenido de las vistas en tablas CSV (<see cref="CsvTable"/>): carta (posiciones, Fortuna, cúspides, estrellas y
/// aspectos en formato largo, una fila por elemento), eventos de Ciclos y eclipses. Los valores son los mismos que
/// muestran las tablas, con todos los decimales (ángulos en grados, instantes en UT y día juliano). Asigna memoria:
/// solo al exportar.
/// </summary>
internal static class CsvExport
{
    public static CsvTable Chart(ChartFrame frame, ChartFrame? natal)
    {
        var t = new CsvTable("seccion", "elemento", "signo", "en_signo", "longitud", "latitud", "declinacion",
            "velocidad_dia", "movimiento", "casa", "dignidad", "sol", "orbe", "fase");
        ChartFrame houseSource = natal ?? frame;
        bool hasHouses = houseSource.HasHouses;
        bool hasSun = frame.TryGet(CelestialBody.Sun, out BodyPosition sun);
        ReadOnlySpan<BodyPosition> positions = frame.Positions;
        ReadOnlySpan<int> houses = frame.HouseOfBody;
        string positionSection = natal is null ? "posicion" : frame.HasProgressedAngles ? "progresion" : "transito";
        for (int i = 0; i < positions.Length; i++)
        {
            BodyPosition p = positions[i];
            Dms dms = Dms.FromLongitude(p.Longitude);
            t.AddRow(positionSection, AstroText.Body(p.Body), AstroText.Sign(dms.Sign), InSign(p.Longitude),
                CsvTable.Number(AngleMath.Normalize360(p.Longitude)), CsvTable.Number(p.Latitude),
                CsvTable.Number(p.Declination), CsvTable.Number(p.LongitudeSpeed), p.IsRetrograde ? "Rx" : "D",
                hasHouses ? AstroText.House(houses[i]) : string.Empty,
                AstroText.Dignity(Dignities.Of(p.Body, dms.Sign)),
                hasSun ? AstroText.SolarProximity(Dignities.SolarProximityOf(p, sun.Longitude)) : string.Empty,
                string.Empty, string.Empty);
        }

        ChartFrame? fortuneSource = frame.HasHouses ? frame : natal;
        if (fortuneSource is not null && fortuneSource.TryGetFortune(out double fortune, out bool isDay))
        {
            t.AddRow("fortuna", fortuneSource == frame ? "Parte de la Fortuna" : "Parte de la Fortuna natal",
                AstroText.Sign(AngleMath.SignOf(fortune)), InSign(fortune), CsvTable.Number(fortune), string.Empty,
                string.Empty, string.Empty, string.Empty, AstroText.House(fortuneSource.Houses.HouseOf(fortune)),
                string.Empty, string.Empty, string.Empty, isDay ? "diurna" : "nocturna");
        }

        if (frame.HasProgressedAngles)
        {
            AddPoint(t, "progresion", "Ascendente progresado", frame.ProgressedAscendant);
            AddPoint(t, "progresion", "Medio cielo progresado", frame.ProgressedMidheaven);
        }

        if (hasHouses)
        {
            HouseCusps h = houseSource.Houses;
            for (int house = 1; house <= 12; house++)
                AddPoint(t, "cuspide", AstroText.House(house), h[house]);
            AddPoint(t, "cuspide", "Vértex", h.Vertex);
            t.AddRow("cuspide", "ARMC", string.Empty, string.Empty, CsvTable.Number(h.Armc), string.Empty, string.Empty,
                string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty);
        }

        foreach (FixedStarPosition s in houseSource.RoyalStars)
        {
            t.AddRow("estrella_real", s.Name, AstroText.Sign(AngleMath.SignOf(s.Longitude)), InSign(s.Longitude),
                CsvTable.Number(s.Longitude), CsvTable.Number(s.Latitude), CsvTable.Number(s.Declination),
                string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty);
        }

        ReadOnlySpan<FixedStarPosition> stars = houseSource.FixedStars;
        foreach (FixedStarPosition s in stars)
        {
            t.AddRow("estrella", s.Name, AstroText.Sign(AngleMath.SignOf(s.Longitude)), InSign(s.Longitude),
                CsvTable.Number(s.Longitude), CsvTable.Number(s.Latitude), CsvTable.Number(s.Declination),
                string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty);
        }

        string aspectSection = natal is null ? "aspecto" : "aspecto_transito_natal";
        foreach (Aspect a in frame.Aspects)
        {
            t.AddRow(aspectSection, AstroText.Body(a.First) + " " + AstroText.Aspect(a.Type) + " " + AstroText.Body(a.Second),
                string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty,
                string.Empty, string.Empty, string.Empty, CsvTable.Number(Math.Abs(a.Orb)),
                a.IsApplying ? "aplicativo" : "separativo");
        }

        return t;
    }

    /// <summary>
    /// Lista de estrellas fijas en el orden y con los filtros de la vista: nombres, magnitud, posición y conjunción
    /// (orbe ≤ 1°) con la carta y, en bi-rueda, con la natal.
    /// </summary>
    public static CsvTable Stars(FixedStarSky sky, ReadOnlySpan<int> rows, ChartFrame? frame, ChartFrame? natal,
        FixedStarSky? birthSky)
    {
        // conjuncion_natal: estrellas del instante sobre la natal; conjuncion_natal_nacimiento: estrellas en el
        // instante de la natal sobre la natal (la conjunción natal propiamente dicha).
        var t = new CsvTable("nombre", "otros_nombres", "designacion", "magnitud", "estrella_real", "signo", "en_signo",
            "longitud", "latitud", "declinacion", "conjuncion_carta", "orbe_carta", "conjuncion_natal", "orbe_natal",
            "conjuncion_natal_nacimiento", "orbe_natal_nacimiento", "longitud_nacimiento", "jd_ut", "zodiaco");
        string zodiac = AstroText.Zodiac(sky.Zodiac);
        foreach (int i in rows)
        {
            FixedStarEntry e = sky.Catalog[i];
            double longitude = sky.Longitudes[i];
            ConjunctionCells(frame, longitude, out string chartBody, out string chartOrb);
            ConjunctionCells(natal, longitude, out string natalBody, out string natalOrb);
            string birthBody = string.Empty, birthOrb = string.Empty, birthLongitude = string.Empty;
            if (natal is not null && birthSky is not null && birthSky.Available[i])
            {
                ConjunctionCells(natal, birthSky.Longitudes[i], out birthBody, out birthOrb);
                birthLongitude = CsvTable.Number(birthSky.Longitudes[i]);
            }

            t.AddRow(e.Name, e.AlternateNames, e.Nomenclature,
                double.IsNaN(e.Magnitude) ? string.Empty : CsvTable.Number(e.Magnitude),
                e.IsRoyal ? AstroText.RoyalGuardian(e.RoyalIndex) : string.Empty,
                AstroText.Sign(AngleMath.SignOf(longitude)), InSign(longitude), CsvTable.Number(longitude),
                CsvTable.Number(sky.Latitudes[i]), CsvTable.Number(sky.Declinations[i]), chartBody, chartOrb, natalBody,
                natalOrb, birthBody, birthOrb, birthLongitude, CsvTable.Number(sky.JulianDayUt), zodiac);
        }

        return t;
    }

    private static void ConjunctionCells(ChartFrame? chart, double longitude, out string body, out string orb)
    {
        body = string.Empty;
        orb = string.Empty;
        if (chart is null) return;
        int b = StarConjunction.Nearest(chart.Positions, longitude, StarConjunction.DefaultOrb, out double o);
        if (b < 0) return;
        body = AstroText.Body(chart.Positions[b].Body);
        orb = CsvTable.Number(o);
    }

    public static CsvTable Cycles(CycleEvent[] events)
    {
        var t = new CsvTable("fecha_ut", "jd_ut", "transito", "aspecto", "angulo_fase", "referencia", "fase", "pasada",
            "pasadas", "estacion", "long_transito", "vel_transito", "long_referencia", "vel_referencia",
            "distancia_aspecto");
        foreach (CycleEvent e in events)
        {
            t.AddRow(DateUt(e.JulianDayUt), CsvTable.Number(e.JulianDayUt), AstroText.Body(e.Transit),
                AstroText.Aspect(e.Aspect), CsvTable.Number(e.PhaseAngle), Target(e),
                e.IsWaxing ? "creciente" : e.IsWaning ? "menguante" : string.Empty,
                e.IsStation ? string.Empty : CsvTable.Number(e.Pass),
                e.IsStation ? string.Empty : CsvTable.Number(e.PassCount), e.IsStation ? "sí" : "no",
                CsvTable.Number(e.TransitLongitude), CsvTable.Number(e.TransitSpeed), CsvTable.Number(e.TargetLongitude),
                CsvTable.Number(e.TargetSpeed), CsvTable.Number(e.Offset));
        }

        return t;
    }

    public static CsvTable Eclipses(Eclipse[] eclipses)
    {
        var t = new CsvTable("maximo_ut", "jd_maximo", "clase", "tipo", "central", "magnitud", "magnitud_penumbral",
            "saros", "miembro", "latitud_maximo", "longitud_maximo", "inicio_jd", "fin_jd", "parcial_inicio_jd",
            "parcial_fin_jd", "total_inicio_jd", "total_fin_jd", "sol_longitud", "luna_longitud", "luna_latitud");
        foreach (Eclipse e in eclipses)
        {
            t.AddRow(DateUt(e.MaximumJd), CsvTable.Number(e.MaximumJd), e.Kind == EclipseKind.Solar ? "solar" : "lunar",
                EclipseText.Type(e.Type), e.IsCentral ? "sí" : "no", CsvTable.Number(e.Magnitude),
                CsvTable.Number(e.PenumbralMagnitude), CsvTable.Number(e.SarosSeries), CsvTable.Number(e.SarosMember),
                CsvTable.Number(e.MaximumLatitude), CsvTable.Number(e.MaximumLongitude), CsvTable.Number(e.BeginJd),
                CsvTable.Number(e.EndJd), CsvTable.Number(e.PartialBeginJd), CsvTable.Number(e.PartialEndJd),
                CsvTable.Number(e.TotalBeginJd), CsvTable.Number(e.TotalEndJd), CsvTable.Number(e.SunLongitude),
                CsvTable.Number(e.MoonLongitude), CsvTable.Number(e.MoonLatitude));
        }

        return t;
    }

    private static void AddPoint(CsvTable t, string section, string name, double longitude) =>
        t.AddRow(section, name, AstroText.Sign(AngleMath.SignOf(longitude)), InSign(longitude),
            CsvTable.Number(AngleMath.Normalize360(longitude)), string.Empty, string.Empty, string.Empty, string.Empty,
            string.Empty, string.Empty, string.Empty, string.Empty, string.Empty);

    private static string Target(CycleEvent e) => e.TargetKind switch
    {
        CycleTargetKind.NatalBody => AstroText.Body(e.Target) + " natal",
        CycleTargetKind.NatalAngle => (e.TargetAngle == ChartAngle.Ascendant ? "Ascendente" : "Medio Cielo") + " natal",
        CycleTargetKind.SignIngress => "0° " + AstroText.Sign(e.TargetSign),
        _ => AstroText.Body(e.Target),
    };

    /// <summary>Posición dentro del signo con segundos: 15°23'28".</summary>
    private static string InSign(double longitude)
    {
        Span<char> buffer = stackalloc char[24];
        int n = Dms.FromLongitude(longitude).FormatInSign(buffer);
        return new string(buffer[..n]);
    }

    private static string DateUt(double jd)
    {
        Span<char> buffer = stackalloc char[32];
        int n = CharFormat.WriteDateTime(jd, buffer);
        return new string(buffer[..n]);
    }
}
