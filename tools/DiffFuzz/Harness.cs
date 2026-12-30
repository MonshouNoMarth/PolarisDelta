using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;

namespace PolarisDelta.DiffFuzz;

/// <summary>Magnitud comparada: cómo se resta y con qué tolerancia (segundos de arco salvo <see cref="Unit"/>).</summary>
internal readonly record struct Metric(string Name, double Tolerance, bool Circular = true, double Scale = 3600, string Unit = "\"");

/// <summary>
/// Un caso: consulta al oráculo y resultado de la aplicación (null = la aplicación informa de error). Con
/// <see cref="Check"/> la comparación es propia del dominio: recibe la respuesta del oráculo y devuelve null o el fallo.
/// </summary>
internal sealed class Case
{
    public required string Domain { get; init; }
    public required string Query { get; init; }
    public Func<double[]?>? App { get; init; }
    public Metric[] Metrics { get; init; } = [];
    public Func<double[]?, string?>? Check { get; init; }
    public string Label { get; init; } = "";
    public double[]? Actual { get; set; }

    /// <summary>La consulta es anterior a 1800 (fichero sepl_12).</summary>
    public bool Early { get; init; }
    public Exception? Crash { get; set; }
}

/// <summary>Máximo error, casos y fallos por dominio y magnitud.</summary>
internal sealed class Report
{
    private readonly SortedDictionary<string, (long N, double Max, string Unit, double Tol, long Fail)> _metrics = new(StringComparer.Ordinal);
    private readonly SortedDictionary<string, List<string>> _failures = new(StringComparer.Ordinal);
    private readonly SortedDictionary<string, Dictionary<string, (long N, double Max, string Worst)>> _groups = new(StringComparer.Ordinal);
    private readonly SortedDictionary<string, long> _cases = new(StringComparer.Ordinal);

    public int FailureCount => _failures.Sum(f => f.Value.Count);

    public void Count(string domain, long n = 1) => _cases[domain] = _cases.GetValueOrDefault(domain) + n;

    public void Measure(string domain, Metric m, double error, string context)
    {
        string key = domain + " · " + m.Name;
        var x = _metrics.GetValueOrDefault(key, (0, 0, m.Unit, m.Tolerance, 0));
        bool bad = !(error <= m.Tolerance);
        _metrics[key] = (x.Item1 + 1, Math.Max(x.Item2, double.IsNaN(error) ? double.PositiveInfinity : error), m.Unit,
            Math.Max(m.Tolerance, x.Item4), x.Item5 + (bad ? 1 : 0));
        if (bad) Fail(domain, FormattableString.Invariant($"{error:G5}{m.Unit} > {m.Tolerance}{m.Unit}  {context}"), m.Name + " " + Group(context), error);
    }

    /// <summary>Etiqueta del caso: lo que precede a la consulta.</summary>
    private static string Group(string context) => context.Split('[')[0].Trim();

    public void Fail(string domain, string text, string? group = null, double error = 0)
    {
        group ??= text.Split("  ")[0].Split(':')[0] + " " + Group(text.Contains("  ") ? text[(text.LastIndexOf("  ") + 2)..] : "");
        if (!_groups.TryGetValue(domain, out var groups)) _groups[domain] = groups = new(StringComparer.Ordinal);
        var g = groups.GetValueOrDefault(group, (0, -1, ""));
        // Un error NaN no supera a ninguno en una comparación: sin esto el grupo se quedaba sin ejemplo.
        if (double.IsNaN(error)) error = double.PositiveInfinity;
        groups[group] = (g.Item1 + 1, Math.Max(error, g.Item2), error > g.Item2 || g.Item3.Length == 0 ? text : g.Item3);
        if (!_failures.TryGetValue(domain, out List<string>? list)) _failures[domain] = list = [];
        list.Add(text);
    }

    public void Print(TextWriter w, int maxPerDomain)
    {
        w.WriteLine("| Dominio | Casos | Fallos |\n|---|---:|---:|");
        foreach ((string d, long n) in _cases)
            w.WriteLine($"| {d} | {n} | {(_failures.TryGetValue(d, out var f) ? f.Count : 0)} |");
        w.WriteLine("\n| Magnitud | Comparaciones | Error máximo | Tolerancia |\n|---|---:|---:|---:|");
        foreach ((string k, var m) in _metrics)
            w.WriteLine(FormattableString.Invariant($"| {k} | {m.N} | {m.Max:G4}{m.Unit} | {m.Tol:G4}{m.Unit} |"));
        foreach ((string d, var groups) in _groups)
        {
            w.WriteLine($"\n[{d}] {_failures[d].Count} fallos, por tipo:");
            foreach ((string g, var x) in groups.OrderByDescending(x => x.Value.N).Take(maxPerDomain))
                w.WriteLine($"  {x.N} × {g}; p. ej. {x.Worst}");
        }
    }
}

/// <summary>Lanza el oráculo con todas las consultas y devuelve sus respuestas en orden.</summary>
internal static class Oracle
{
    public static double[]?[] Ask(string executable, string ephe, IReadOnlyList<string> queries)
    {
        int workers = Math.Clamp(Environment.ProcessorCount - 1, 1, 4);
        var answers = new double[]?[queries.Count];
        // Ordenadas por el bloque de efemérides no hace falta: el oráculo reabre la biblioteca al cambiar. Reparto alterno.
        System.Threading.Tasks.Parallel.For(0, workers, w =>
        {
            int[] mine = Enumerable.Range(0, queries.Count).Where(i => i % workers == w).ToArray();
            if (mine.Length == 0) return;
            string input = Path.GetTempFileName();
            File.WriteAllLines(input, mine.Select(i => queries[i]));
            try
            {
                var info = new ProcessStartInfo("/bin/sh") { RedirectStandardOutput = true };
                info.ArgumentList.Add("-c");
                info.ArgumentList.Add("exec \"$0\" \"$1\" < \"$2\"");
                info.ArgumentList.Add(executable);
                info.ArgumentList.Add(ephe);
                info.ArgumentList.Add(input);
                using Process p = Process.Start(info)!;
                foreach (int i in mine)
                {
                    string line = p.StandardOutput.ReadLine() ??
                        throw new InvalidOperationException("El oráculo terminó antes de responder a: " + queries[i]);
                    answers[i] = line.StartsWith("ok", StringComparison.Ordinal) ? Parse(line) : null;
                }

                p.WaitForExit();
                if (p.ExitCode != 0) throw new InvalidOperationException($"El oráculo terminó con código {p.ExitCode}.");
            }
            finally
            {
                File.Delete(input);
            }
        });
        return answers;
    }

    private static double[] Parse(string line) =>
        line.Split(' ', StringSplitOptions.RemoveEmptyEntries).Skip(1)
            .Select(s => s switch { "X" => double.PositiveInfinity, "S" => double.NegativeInfinity, _ => double.Parse(s, CultureInfo.InvariantCulture) })
            .ToArray();
}
