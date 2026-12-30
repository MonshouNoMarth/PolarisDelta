using PolarisDelta.Core.Astro;

namespace PolarisDelta.Core.Cycles;

/// <summary>
/// Selección predefinida de la vista Ciclos de Mundial: cuerpos entre los que se buscan los ciclos (todos los pares,
/// sin puntos natales), aspectos e ingresiones.
/// </summary>
public sealed class MundaneCyclePreset
{
    /// <summary>Gran conjunción: Júpiter–Saturno, conjunción (~19,86 años).</summary>
    public static readonly MundaneCyclePreset GreatConjunction = new(
        "Gran conj.", "Gran conjunción, Júpiter–Saturno: conjunciones (~19,9 años).",
        [CelestialBody.Jupiter, CelestialBody.Saturn],
        [AspectType.Conjunction]);

    /// <summary>Ciclos lentos: Júpiter a Plutón, conjunción, cuadratura y oposición.</summary>
    public static readonly MundaneCyclePreset SlowCycles = new(
        "Lentos", "Júpiter a Plutón: conjunciones, cuadraturas y oposiciones entre todos los pares.",
        [CelestialBody.Jupiter, CelestialBody.Saturn, CelestialBody.Uranus, CelestialBody.Neptune, CelestialBody.Pluto],
        [AspectType.Conjunction, AspectType.Square, AspectType.Opposition]);

    /// <summary>Transpersonales: Urano, Neptuno y Plutón con todos los aspectos mayores.</summary>
    public static readonly MundaneCyclePreset Outer = new(
        "Transpers.", "Urano, Neptuno y Plutón: todos los aspectos mayores.",
        [CelestialBody.Uranus, CelestialBody.Neptune, CelestialBody.Pluto],
        [AspectType.Conjunction, AspectType.Sextile, AspectType.Square, AspectType.Trine, AspectType.Opposition]);

    /// <summary>Marte a Plutón: conjunciones y oposiciones.</summary>
    public static readonly MundaneCyclePreset MarsToPluto = new(
        "Marte–Plutón", "Marte a Plutón: conjunciones y oposiciones entre todos los pares.",
        [CelestialBody.Mars, CelestialBody.Jupiter, CelestialBody.Saturn, CelestialBody.Uranus, CelestialBody.Neptune,
            CelestialBody.Pluto],
        [AspectType.Conjunction, AspectType.Opposition]);

    /// <summary>Ingresiones cardinales del Sol (equinoccios y solsticios en tropical).</summary>
    public static readonly MundaneCyclePreset CardinalIngresses = new(
        "Ingresiones", "Sol en 0° de Aries, Cáncer, Libra y Capricornio (en sideral, del zodiaco sideral).",
        [CelestialBody.Sun], [], IngressPoints.Cardinal);

    /// <summary>Preselecciones en el orden en que se ofrecen.</summary>
    public static readonly MundaneCyclePreset[] All =
        [GreatConjunction, SlowCycles, Outer, MarsToPluto, CardinalIngresses];

    private MundaneCyclePreset(string name, string description, CelestialBody[] bodies, AspectType[] aspects,
        IngressPoints ingresses = IngressPoints.None)
    {
        Name = name;
        Description = description;
        Bodies = bodies;
        Aspects = aspects;
        Ingresses = ingresses;
    }

    public string Name { get; }

    public string Description { get; }

    /// <summary>Cuerpos (array compartido: no modificar).</summary>
    public CelestialBody[] Bodies { get; }

    /// <summary>Aspectos (array compartido: no modificar).</summary>
    public AspectType[] Aspects { get; }

    /// <summary>Comienzos de signo que se buscan como ingresiones de cada cuerpo.</summary>
    public IngressPoints Ingresses { get; }

    /// <summary>Consulta de ciclos mundiales: todos los pares entre <see cref="Bodies"/> y sus ingresiones, sin
    /// puntos natales.</summary>
    public CycleQuery ToQuery(double startJd, double endJd, ZodiacSettings zodiac) => new()
    {
        TransitBodies = (CelestialBody[])Bodies.Clone(),
        IncludeTransitPairs = true,
        Aspects = (AspectType[])Aspects.Clone(),
        Ingresses = Ingresses,
        StartJd = startJd,
        EndJd = endJd,
        Zodiac = zodiac,
    };
}
