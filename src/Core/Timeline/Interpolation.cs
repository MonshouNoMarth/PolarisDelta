namespace PolarisDelta.Core.Timeline;

/// <summary>
/// Interpoladores cúbicos sobre muestras equiespaciadas. <c>s</c> es la fracción [0, 1] dentro del intervalo
/// y <c>h</c> el paso (días). Todo en <c>double</c>, sin asignaciones.
/// </summary>
internal static class Interpolation
{
    /// <summary>
    /// Hermite cúbico con valores y derivadas en ambos extremos del intervalo. Devuelve el valor y escribe la
    /// derivada (misma unidad por día que <paramref name="d0"/>).
    /// </summary>
    public static double Hermite(double p0, double d0, double p1, double d1, double s, double h, out double derivative)
    {
        double s2 = s * s;
        double s3 = s2 * s;
        double h00 = 2 * s3 - 3 * s2 + 1;
        double h10 = s3 - 2 * s2 + s;
        double h01 = -2 * s3 + 3 * s2;
        double h11 = s3 - s2;

        double dh00 = 6 * s2 - 6 * s;
        double dh10 = 3 * s2 - 4 * s + 1;
        double dh01 = -dh00;
        double dh11 = 3 * s2 - 2 * s;

        derivative = (dh00 * p0 + dh10 * h * d0 + dh01 * p1 + dh11 * h * d1) / h;
        return h00 * p0 + h10 * h * d0 + h01 * p1 + h11 * h * d1;
    }

    /// <summary>
    /// Lagrange cúbico por cuatro muestras en los nodos −1, 0, 1, 2; evalúa en <paramref name="s"/> ∈ [0, 1]
    /// (entre los nodos 0 y 1). Escribe la derivada respecto al tiempo.
    /// </summary>
    public static double Lagrange4(double ym1, double y0, double y1, double y2, double s, double h,
        out double derivative)
    {
        double s2 = s * s;
        double lm1 = -s * (s - 1) * (s - 2) / 6;
        double l0 = (s + 1) * (s - 1) * (s - 2) / 2;
        double l1 = -(s + 1) * s * (s - 2) / 2;
        double l2 = (s + 1) * s * (s - 1) / 6;

        double dlm1 = -(3 * s2 - 6 * s + 2) / 6;
        double dl0 = (3 * s2 - 4 * s - 1) / 2;
        double dl1 = -(3 * s2 - 2 * s - 2) / 2;
        double dl2 = (3 * s2 - 1) / 6;

        derivative = (dlm1 * ym1 + dl0 * y0 + dl1 * y1 + dl2 * y2) / h;
        return lm1 * ym1 + l0 * y0 + l1 * y1 + l2 * y2;
    }
}
