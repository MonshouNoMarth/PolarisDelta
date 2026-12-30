using PolarisDelta.Core.Astro;

namespace PolarisDelta.Core.Modules;

/// <summary>Posición de un cuerpo en la carta y la casa en que cae (0 si la carta no tiene casas).</summary>
public readonly struct ChartPoint
{
    public ChartPoint(in BodyPosition position, int house)
    {
        Position = position;
        House = house;
    }

    public BodyPosition Position { get; }

    public int House { get; }
}
