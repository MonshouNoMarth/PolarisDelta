namespace PolarisDelta.Presentation;

/// <summary>Módulos navegables de la aplicación.</summary>
public enum AppModule
{
    World,
    Country,
    City,
    Natal,
    Transits,

    /// <summary>Revolución solar de la carta natal elegida (carta fija, como <see cref="Natal"/>).</summary>
    SolarReturn,

    /// <summary>Progresiones secundarias sobre la carta natal elegida (bi-rueda con el tiempo en marcha).</summary>
    Progressions,
}
