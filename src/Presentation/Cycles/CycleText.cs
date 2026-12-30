using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Cycles;
using PolarisDelta.Presentation.Text;

namespace PolarisDelta.Presentation.Cycles;

/// <summary>Textos cortos y fijos de la vista de ciclos (cadenas estáticas: se dibujan sin asignar).</summary>
internal static class CycleText
{
    private static readonly string[] ShortNames =
        ["Sol", "Lun", "Mer", "Ven", "Mar", "Júp", "Sat", "Ura", "Nep", "Plu", "NNm", "NNv", "Lil", "Lio", "Eri"];

    private static readonly string[] SignShortNames =
        ["Ari", "Tau", "Gém", "Cán", "Leo", "Vir", "Lib", "Esc", "Sag", "Cap", "Acu", "Pis"];

    private static readonly string[] PassText = BuildPasses();

    /// <summary>Nombre de 3 letras de un cuerpo.</summary>
    public static string Short(CelestialBody body) => ShortNames[(int)body];

    /// <summary>Glifo de la referencia: cuerpo, «AC»/«MC» o signo que empieza.</summary>
    public static string TargetGlyph(CycleTargetKind kind, CelestialBody body, ChartAngle angle, ZodiacSign sign) =>
        kind switch
        {
            CycleTargetKind.NatalAngle => angle == ChartAngle.Ascendant ? "AC" : "MC",
            CycleTargetKind.SignIngress => AstroText.SignGlyph(sign),
            _ => AstroText.BodyGlyph(body),
        };

    /// <summary>Nombre corto de la referencia (3 letras; vacío en los ángulos, cuyo glifo ya es el nombre).</summary>
    public static string TargetShort(CycleTargetKind kind, CelestialBody body, ChartAngle angle, ZodiacSign sign) =>
        kind switch
        {
            CycleTargetKind.NatalAngle => string.Empty, // el glifo «AC»/«MC» ya es el nombre
            CycleTargetKind.SignIngress => SignShortNames[(int)sign],
            _ => ShortNames[(int)body],
        };

    /// <summary>"n/N" para pasadas de 1 a 9 sobre totales de 2 a 9; "—" si la serie no se repite.</summary>
    public static string Pass(int pass, int count)
    {
        if (count <= 1) return "—";
        if (count > 9 || pass > 9) return "n/N";
        return PassText[(count - 2) * 9 + pass - 1];
    }

    private static string[] BuildPasses()
    {
        var result = new string[8 * 9];
        for (int count = 2; count <= 9; count++)
        for (int pass = 1; pass <= 9; pass++)
            result[(count - 2) * 9 + pass - 1] = pass + "/" + count;
        return result;
    }
}
