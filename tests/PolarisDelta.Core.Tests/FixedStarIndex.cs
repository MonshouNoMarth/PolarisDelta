using System.Collections.Generic;
using System.Globalization;
using System.IO;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Ephemeris;
using PolarisDelta.Core.Stars;

namespace PolarisDelta.Core.Tests;

/// <summary>Designación de cada estrella (<c>alVir</c>) → número de registro, como recorre el catálogo la vista Estrellas.</summary>
internal static class FixedStarIndex
{
    public static Dictionary<string, string> Load(EphemerisService ephemeris)
    {
        var records = new Dictionary<string, string>();
        int count = FixedStarCatalog.Load(Path.Combine(EphemerisFixture.FindEpheDirectory(), "sefstars.txt")).RecordCount;
        for (int n = 1; n <= count; n++)
        {
            string record = n.ToString(CultureInfo.InvariantCulture);
            if (!ephemeris.TryCalculateFixedStar(2451545, record, ZodiacSettings.Tropical, out FixedStarPosition p, out _)) break;
            records.TryAdd(p.Name[(p.Name.IndexOf(',') + 1)..].Trim(), record);
        }

        return records;
    }
}
