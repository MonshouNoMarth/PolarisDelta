namespace PolarisDelta.Core.Geo;

/// <summary>País del catálogo: nombre en español y capital (índice en <see cref="PlaceCatalog"/>).</summary>
public readonly struct CountryEntry
{
    public CountryEntry(string code, string name, int capitalIndex)
    {
        Code = code;
        Name = name;
        CapitalIndex = capitalIndex;
    }

    /// <summary>Código ISO 3166-1 alfa-2.</summary>
    public string Code { get; }

    /// <summary>Nombre en español (Unicode CLDR).</summary>
    public string Name { get; }

    /// <summary>Índice de la capital en el catálogo, o −1 si no figura (se usa entonces la ciudad más poblada).</summary>
    public int CapitalIndex { get; }
}
