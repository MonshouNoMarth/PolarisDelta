using PolarisDelta.Core.Eclipses;

namespace PolarisDelta.Core.Tests;

/// <summary>Eclipse de referencia (ver <see cref="EclipseReferenceData"/>); contactos ausentes = NaN.</summary>
internal sealed record EclipseReference(EclipseKind Kind, EclipseType Type, bool Central, double MaximumJd,
    double BeginJd, double EndJd, double TotalBeginJd, double TotalEndJd, double Magnitude, double PenumbralMagnitude,
    double MaximumLatitude, double MaximumLongitude, int SarosSeries, int SarosMember);
