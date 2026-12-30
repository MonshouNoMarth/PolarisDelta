using PolarisDelta.Core.Astro;

namespace PolarisDelta.Core.Cycles;

/// <summary>
/// Instante exacto en que la fase entre un cuerpo en tránsito y otro punto (otro tránsito, un punto natal o el
/// comienzo de un signo) alcanza un ángulo de aspecto.
/// </summary>
public readonly struct CycleEvent
{
    /// <param name="target">Cuerpo de referencia (solo para <see cref="CycleTargetKind.TransitBody"/> y
    /// <see cref="CycleTargetKind.NatalBody"/>).</param>
    /// <param name="targetAngle">Ángulo natal (solo para <see cref="CycleTargetKind.NatalAngle"/>).</param>
    /// <param name="targetSign">Signo que empieza (solo para <see cref="CycleTargetKind.SignIngress"/>).</param>
    /// <param name="isStation">Estación que toca el aspecto sin cruzarlo (ver <see cref="IsStation"/>).</param>
    public CycleEvent(double julianDayUt, CelestialBody transit, CycleTargetKind targetKind, CelestialBody target,
        ChartAngle targetAngle, ZodiacSign targetSign, double phaseAngle, AspectType aspect, double transitLongitude,
        double transitSpeed, double targetLongitude, double targetSpeed, double residualArcsec, bool isStation = false)
    {
        IsStation = isStation;
        JulianDayUt = julianDayUt;
        Transit = transit;
        TargetKind = targetKind;
        Target = target;
        TargetAngle = targetAngle;
        TargetSign = targetSign;
        PhaseAngle = phaseAngle;
        Aspect = aspect;
        TransitLongitude = transitLongitude;
        TransitSpeed = transitSpeed;
        TargetLongitude = targetLongitude;
        TargetSpeed = targetSpeed;
        ResidualArcsec = residualArcsec;
        Pass = 1;
        PassCount = 1;
    }

    private CycleEvent(in CycleEvent source, int pass, int passCount)
    {
        this = source;
        Pass = pass;
        PassCount = passCount;
    }

    /// <summary>Instante exacto (día juliano UT).</summary>
    public double JulianDayUt { get; }

    /// <summary>Cuerpo en tránsito (primer término de la fase).</summary>
    public CelestialBody Transit { get; }

    public CycleTargetKind TargetKind { get; }

    /// <summary>Cuerpo de referencia (natal fijo u otro tránsito); sin significado para ángulos e ingresiones.</summary>
    public CelestialBody Target { get; }

    /// <summary>Ángulo natal de referencia; solo con <see cref="CycleTargetKind.NatalAngle"/>.</summary>
    public ChartAngle TargetAngle { get; }

    /// <summary>Signo cuyo comienzo se cruza; solo con <see cref="CycleTargetKind.SignIngress"/>.</summary>
    public ZodiacSign TargetSign { get; }

    /// <summary>La referencia es un punto de la carta natal (cuerpo o ángulo).</summary>
    public bool TargetIsNatal => TargetKind is CycleTargetKind.NatalBody or CycleTargetKind.NatalAngle;

    /// <summary>La referencia es una longitud fija (punto natal o comienzo de signo), no otro tránsito.</summary>
    public bool TargetIsFixed => TargetKind != CycleTargetKind.TransitBody;

    /// <summary>Clave entera de la referencia (tipo + cuerpo, ángulo o signo), para agrupar sin asignar.</summary>
    public int TargetKey => TargetKeyOf(TargetKind, TargetKind switch
    {
        CycleTargetKind.NatalAngle => (int)TargetAngle,
        CycleTargetKind.SignIngress => (int)TargetSign,
        _ => (int)Target,
    });

    /// <summary>Clave de <see cref="TargetKey"/> para un tipo y su cuerpo, ángulo o signo (como entero).</summary>
    public static int TargetKeyOf(CycleTargetKind kind, int id) => (int)kind * 64 + id;

    /// <summary>
    /// Ángulo de fase λ(tránsito) − λ(referencia) en [0, 360): 90 es la cuadratura creciente y 270 la menguante.
    /// </summary>
    public double PhaseAngle { get; }

    public AspectType Aspect { get; }

    /// <summary>Fase creciente (0° &lt; fase &lt; 180°).</summary>
    public bool IsWaxing => PhaseAngle > 0 && PhaseAngle < 180;

    /// <summary>Fase menguante (180° &lt; fase &lt; 360°).</summary>
    public bool IsWaning => PhaseAngle > 180;

    /// <summary>Longitud del tránsito en el zodiaco de la búsqueda.</summary>
    public double TransitLongitude { get; }

    /// <summary>Velocidad en longitud del tránsito (°/día); negativa si está retrógrado.</summary>
    public double TransitSpeed { get; }

    public double TargetLongitude { get; }

    /// <summary>Velocidad de la referencia (0 si es una longitud fija).</summary>
    public double TargetSpeed { get; }

    /// <summary>Velocidad de la fase (°/día): positiva si el tránsito avanza respecto a la referencia.</summary>
    public double RelativeSpeed => TransitSpeed - TargetSpeed;

    /// <summary>|fase − ángulo| en el instante devuelto, en segundos de arco (comprobación del refinado); 0 en las
    /// estaciones, que no alcanzan el aspecto (ver <see cref="Offset"/>).</summary>
    public double ResidualArcsec { get; }

    /// <summary>
    /// Estación que toca el aspecto sin cruzarlo: la fase se detiene (velocidad relativa 0) a menos del orbe pedido
    /// (<see cref="CycleQuery.StationOrb"/>) y se da la vuelta antes de llegar al ángulo. Con una referencia fija es
    /// la estación del propio cuerpo en tránsito.
    /// </summary>
    public bool IsStation { get; }

    /// <summary>Fase real − ángulo del aspecto (grados, en (−180, 180]): ~0 en un cruce exacto; en una estación, lo
    /// que le faltó para alcanzar el aspecto.</summary>
    public double Offset => AngleMath.Normalize180(TransitLongitude - TargetLongitude - PhaseAngle);

    /// <summary>Pasada dentro de la serie (1-based): una retrogradación repite el aspecto 3 o más veces.</summary>
    public int Pass { get; }

    /// <summary>Pasadas de la serie dentro del rango buscado (1 si el aspecto no se repite).</summary>
    public int PassCount { get; }

    internal CycleEvent WithPass(int pass, int passCount) => new(this, pass, passCount);
}
