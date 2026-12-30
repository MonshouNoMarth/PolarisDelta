namespace PolarisDelta.Presentation.Places;

/// <summary>Qué elige un <see cref="PlacePicker"/>.</summary>
public enum PlacePickerMode
{
    /// <summary>Núcleo de población (coordenadas y zona de la propia ciudad).</summary>
    City,

    /// <summary>País (coordenadas y zona de su capital).</summary>
    Country,
}
