using System;
using System.IO;
using System.Text;
using Godot;

namespace PolarisDelta.Presentation.About;

/// <summary>
/// Textos de licencia que acompañan al programa. Van incrustados en el ensamblado (<c>Polaris Delta.csproj</c>), así
/// que un ejecutable exportado los lleva siempre, sin depender del filtro de exportación de Godot.
/// </summary>
internal static class LicenseTexts
{
    /// <summary>Licencia del programa (GNU AGPL versión 3).</summary>
    public static string Agpl() => Read("LICENSE-AGPL");

    /// <summary>Avisos de Swiss Ephemeris (ficheros de <c>ephe/</c>) y de SwissEphNet, su adaptación a .NET.</summary>
    public static string SwissEphemeris() =>
        Section("Ficheros de efemérides (Swiss Ephemeris 2.10)", Read("LICENSE-SWISSEPH.txt")) +
        Section("SwissEphNet 2.8.0.2 · Copyright © Yan Grenier 2014-2019", Read("SwissEphNet.txt"));

    /// <summary>Godot y sus componentes (los da el propio motor), .NET, SQLite, SQLitePCLRaw, las fuentes de letra y Unicode CLDR.</summary>
    public static string Others()
    {
        var text = new StringBuilder();
        text.Append(Section("Godot Engine", Engine.GetLicenseText()));
        text.Append(Section(".NET y Microsoft.Data.Sqlite",
            "Copyright (c) .NET Foundation and Contributors\n\nLicencia MIT: mismas condiciones que el texto anterior."));
        text.Append(Section("SQLite", "Dominio público (https://www.sqlite.org/copyright.html)."));
        text.Append(Section("SQLitePCLRaw · Copyright 2014-2024 SourceGear, LLC", Read("Apache-2.0.txt")));
        text.Append(Section("Fuentes · JetBrains Mono y símbolos de Noto Sans", Read("OFL-1.1.txt")));
        text.Append(Section("Nombres de países · Unicode CLDR", Read("Unicode-3.0.txt")));
        text.Append(Section("Componentes incluidos en Godot Engine", EngineComponents()));
        return text.ToString();
    }

    private static string EngineComponents()
    {
        var text = new StringBuilder();
        foreach (Godot.Collections.Dictionary component in Engine.GetCopyrightInfo())
        {
            text.Append(component["name"].AsString()).Append('\n');
            foreach (Godot.Collections.Dictionary part in component["parts"].AsGodotArray<Godot.Collections.Dictionary>())
            {
                foreach (string holder in part["copyright"].AsStringArray())
                    text.Append("  © ").Append(holder).Append('\n');
                text.Append("  Licencia: ").Append(part["license"].AsString()).Append('\n');
            }
        }

        foreach ((Variant name, Variant license) in Engine.GetLicenseInfo())
            text.Append("\n── ").Append(name.AsString()).Append(" ──\n\n").Append(license.AsString()).Append('\n');
        return text.ToString();
    }

    private static string Section(string title, string body) => "═══ " + title + " ═══\n\n" + body.Trim() + "\n\n\n";

    private static string Read(string name)
    {
        using Stream stream = typeof(LicenseTexts).Assembly.GetManifestResourceStream(name)
                              ?? throw new InvalidOperationException("Falta el recurso incrustado " + name + ".");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
