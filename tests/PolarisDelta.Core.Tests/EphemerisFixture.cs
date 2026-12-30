using System;
using System.IO;
using PolarisDelta.Core.Ephemeris;
using Xunit;

namespace PolarisDelta.Core.Tests;

/// <summary>Una sola instancia de <see cref="EphemerisService"/> para todos los tests (como en la aplicación).</summary>
public sealed class EphemerisFixture : IDisposable
{
    public EphemerisFixture()
    {
        Service = new EphemerisService(FindEpheDirectory());
    }

    public EphemerisService Service { get; }

    public void Dispose() => Service.Dispose();

    public static string FindEpheDirectory()
    {
        for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            string candidate = Path.Combine(dir.FullName, "ephe");
            if (File.Exists(Path.Combine(candidate, "sepl_18.se1")))
                return candidate;
        }

        throw new DirectoryNotFoundException("No se encontró la carpeta ephe/ del repositorio.");
    }
}

[CollectionDefinition(Name)]
public sealed class EphemerisCollection : ICollectionFixture<EphemerisFixture>
{
    public const string Name = "Ephemeris";
}
