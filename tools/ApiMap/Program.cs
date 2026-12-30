using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace PolarisDelta.Tools.ApiMap;

/// <summary>
/// Recorre los <c>.cs</c> de <c>src/</c> y <c>tests/</c> y escribe un índice Markdown con tipos, campos y
/// propiedades no privados, eventos y la firma de todos los constructores y métodos (sin cuerpos), con su línea.
/// Análisis solo sintáctico (Roslyn): no necesita compilar el proyecto ni Godot.
/// </summary>
internal static class Program
{
    private const int MaxSummary = 110;

    private static int Main(string[] args)
    {
        string root = args.Length > 0 ? Path.GetFullPath(args[0]) : FindRepositoryRoot();
        string output = args.Length > 1 ? args[1] : Path.Combine(root, "docs", "API_MAP.md");

        var sb = new StringBuilder();
        sb.AppendLine("# Mapa de API — PolarisDelta");
        sb.AppendLine();
        sb.AppendLine("Índice **generado** de cada script: tipos, campos/propiedades/eventos no privados y la firma de todos los");
        sb.AppendLine("constructores y métodos (cualquier visibilidad), sin cuerpos. `Lnn` = línea en el fichero.");
        sb.AppendLine("Consultarlo antes de abrir los `.cs`; abrir el fichero solo para leer o cambiar un cuerpo concreto.");
        sb.AppendLine();
        sb.AppendLine("Regenerar tras cada cambio de firmas: `dotnet run --project tools/ApiMap` (no editar a mano).");
        sb.AppendLine("Leyenda: `+` público · `~` internal · `#` protected · `-` privado. Los tests solo listan sus casos.");
        sb.AppendLine();

        string[] sections = ["src/Core", "src/Presentation", "tests"];
        foreach (string section in sections)
        {
            string dir = Path.Combine(root, section);
            if (!Directory.Exists(dir)) continue;
            string[] files = Directory.GetFiles(dir, "*.cs", SearchOption.AllDirectories)
                .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}") &&
                            !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
                .OrderBy(f => f, StringComparer.Ordinal)
                .ToArray();
            sb.AppendLine($"## {section}/ ({files.Length} ficheros)");
            sb.AppendLine();
            bool isTests = section == "tests";
            foreach (string file in files)
                AppendFile(sb, root, file, isTests);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(output)!);
        File.WriteAllText(output, sb.ToString().Replace("\r\n", "\n"), new UTF8Encoding(false));
        Console.WriteLine($"Escrito {output}");
        return 0;
    }

    private static void AppendFile(StringBuilder sb, string root, string file, bool isTests)
    {
        string relative = Path.GetRelativePath(root, file).Replace('\\', '/');
        SyntaxTree tree = CSharpSyntaxTree.ParseText(File.ReadAllText(file),
            new CSharpParseOptions(LanguageVersion.Preview));
        var rootNode = (CompilationUnitSyntax)tree.GetRoot();
        string? ns = rootNode.Members.OfType<BaseNamespaceDeclarationSyntax>().FirstOrDefault()?.Name.ToString();

        sb.Append("### `").Append(relative).Append('`');
        if (ns is not null) sb.Append("  ·  ns `").Append(ns).Append('`');
        sb.AppendLine();
        foreach (BaseTypeDeclarationSyntax type in rootNode.DescendantNodes().OfType<BaseTypeDeclarationSyntax>())
            AppendType(sb, type, isTests);
        sb.AppendLine();
    }

    private static void AppendType(StringBuilder sb, BaseTypeDeclarationSyntax type, bool isTests)
    {
        string header = TypeHeader(type);
        string summary = Summary(type);
        sb.Append("- **`").Append(header).Append("`**");
        if (type.Parent is BaseTypeDeclarationSyntax parent) sb.Append(" (anidado en `").Append(parent.Identifier).Append("`)");
        if (summary.Length > 0) sb.Append(" — ").Append(summary);
        sb.AppendLine();

        if (type is EnumDeclarationSyntax e)
        {
            sb.Append("  - ").AppendLine(string.Join(", ", e.Members.Select(m => Clean(m.ToString().Split("///")[0]))
                .Select(StripComments)));
            return;
        }

        if (type is not TypeDeclarationSyntax t) return;
        foreach (MemberDeclarationSyntax member in t.Members)
        {
            if (member is BaseTypeDeclarationSyntax) continue; // los anidados se listan aparte
            if (isTests)
            {
                if (member is MethodDeclarationSyntax m && m.AttributeLists.Any(a => a.ToString().Contains("Fact") ||
                        a.ToString().Contains("Theory")))
                    sb.Append("  - L").Append(Line(m)).Append(' ').Append(m.Identifier).AppendLine();
                continue;
            }

            string? signature = Signature(member, t);
            if (signature is null) continue;
            sb.Append("  - L").Append(Line(member)).Append(" `").Append(signature).Append('`');
            string s = Summary(member);
            if (s.Length > 0) sb.Append(" — ").Append(s);
            sb.AppendLine();
        }
    }

    private static string TypeHeader(BaseTypeDeclarationSyntax type)
    {
        var parts = new List<string>();
        string attrs = Attributes(type.AttributeLists);
        if (attrs.Length > 0) parts.Add(attrs);
        parts.Add(type.Modifiers.ToString());
        parts.Add(type switch
        {
            RecordDeclarationSyntax r => r.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword) ? "record struct" : "record",
            ClassDeclarationSyntax => "class",
            StructDeclarationSyntax => "struct",
            InterfaceDeclarationSyntax => "interface",
            EnumDeclarationSyntax => "enum",
            _ => type.Kind().ToString(),
        });
        string name = type.Identifier.Text;
        if (type is TypeDeclarationSyntax { TypeParameterList: { } tp }) name += tp.ToString();
        if (type is TypeDeclarationSyntax { ParameterList: { } pl }) name += Clean(pl.ToString());
        parts.Add(name);
        if (type.BaseList is { } bl) parts.Add(Clean(bl.ToString()));
        return string.Join(' ', parts.Where(p => p.Length > 0));
    }

    private static string? Signature(MemberDeclarationSyntax member, TypeDeclarationSyntax owner)
    {
        bool inInterface = owner is InterfaceDeclarationSyntax;
        string mods = member.Modifiers.ToString();
        string access = Access(mods, inInterface);
        string attrs = Attributes(member.AttributeLists);
        string prefix = (attrs.Length > 0 ? attrs + " " : "") + access + " ";
        string rest = StripAccess(mods);
        if (rest.Length > 0) rest += " ";

        switch (member)
        {
            case MethodDeclarationSyntax m:
                return prefix + rest + Clean(m.ReturnType.ToString()) + " " + m.Identifier + m.TypeParameterList +
                       Clean(m.ParameterList.ToString()) + Constraints(m.ConstraintClauses);
            case ConstructorDeclarationSyntax c:
                return prefix + rest + c.Identifier + Clean(c.ParameterList.ToString());
            case DestructorDeclarationSyntax d:
                return "~" + d.Identifier + "()";
            case OperatorDeclarationSyntax o:
                return prefix + rest + Clean(o.ReturnType.ToString()) + " operator " + o.OperatorToken +
                       Clean(o.ParameterList.ToString());
            case ConversionOperatorDeclarationSyntax co:
                return prefix + rest + co.ImplicitOrExplicitKeyword + " operator " + Clean(co.Type.ToString()) +
                       Clean(co.ParameterList.ToString());
            case PropertyDeclarationSyntax p when access != "-":
                return prefix + rest + Clean(p.Type.ToString()) + " " + p.Identifier + " " + Accessors(p.AccessorList);
            case IndexerDeclarationSyntax ix when access != "-":
                return prefix + rest + Clean(ix.Type.ToString()) + " this" + Clean(ix.ParameterList.ToString()) + " " +
                       Accessors(ix.AccessorList);
            case EventFieldDeclarationSyntax ef when access != "-":
                return prefix + rest + "event " + Clean(ef.Declaration.Type.ToString()) + " " +
                       string.Join(", ", ef.Declaration.Variables.Select(v => v.Identifier.Text));
            case FieldDeclarationSyntax f when access != "-":
                return prefix + rest + Clean(f.Declaration.Type.ToString()) + " " +
                       string.Join(", ", f.Declaration.Variables.Select(v =>
                           v.Identifier.Text + (rest.Contains("const") && v.Initializer is { } init
                               ? " = " + Truncate(Clean(init.Value.ToString()), 40)
                               : "")));
            default:
                return null;
        }
    }

    private static string Accessors(AccessorListSyntax? list)
    {
        if (list is null) return "{ get; }"; // expresión: => …
        return "{ " + string.Join(" ", list.Accessors.Select(a =>
            (a.Modifiers.Count > 0 ? a.Modifiers + " " : "") + a.Keyword.Text + ";")) + " }";
    }

    private static string Access(string modifiers, bool inInterface)
    {
        if (modifiers.Contains("public")) return "+";
        if (modifiers.Contains("protected") && modifiers.Contains("internal")) return "#~";
        if (modifiers.Contains("protected")) return "#";
        if (modifiers.Contains("internal")) return "~";
        return inInterface ? "+" : "-";
    }

    private static string StripAccess(string modifiers) => string.Join(' ', modifiers
        .Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .Where(m => m is not ("public" or "private" or "internal" or "protected")));

    private static string Attributes(SyntaxList<AttributeListSyntax> lists)
    {
        // Solo atributos que cambian el contrato o el comportamiento en Godot / xUnit.
        string[] keep = ["Export", "ExportGroup", "Signal", "InlineArray", "Flags", "GlobalClass", "Tool"];
        var found = lists.SelectMany(l => l.Attributes)
            .Where(a => keep.Any(k => a.Name.ToString() == k || a.Name.ToString() == k + "Attribute"))
            .Select(a => "[" + Clean(a.ToString()) + "]");
        return string.Join("", found);
    }

    private static string Constraints(SyntaxList<TypeParameterConstraintClauseSyntax> clauses) =>
        clauses.Count == 0 ? "" : " " + Clean(clauses.ToString());

    private static string Summary(SyntaxNode node)
    {
        DocumentationCommentTriviaSyntax? doc = node.GetLeadingTrivia()
            .Select(t => t.GetStructure()).OfType<DocumentationCommentTriviaSyntax>().FirstOrDefault();
        if (doc is null) return "";
        XmlElementSyntax? summary = doc.Content.OfType<XmlElementSyntax>()
            .FirstOrDefault(x => x.StartTag.Name.ToString() == "summary");
        if (summary is null) return "";

        var text = new StringBuilder();
        foreach (XmlNodeSyntax part in summary.Content)
        {
            switch (part)
            {
                case XmlTextSyntax xt:
                    foreach (SyntaxToken token in xt.TextTokens) text.Append(token.Text);
                    break;
                case XmlEmptyElementSyntax empty:
                    XmlAttributeSyntax? cref = empty.Attributes.FirstOrDefault();
                    text.Append(cref switch
                    {
                        XmlCrefAttributeSyntax c => c.Cref.ToString(),
                        XmlNameAttributeSyntax n => n.Identifier.ToString(),
                        _ => "",
                    });
                    break;
                case XmlElementSyntax inner:
                    text.Append(string.Concat(inner.Content.OfType<XmlTextSyntax>()
                        .SelectMany(x => x.TextTokens).Select(t => t.Text)));
                    break;
            }
        }

        string clean = Clean(text.ToString().Replace("&lt;", "<").Replace("&gt;", ">").Replace("&amp;", "&"));
        int dot = FirstSentenceEnd(clean);
        if (dot > 0) clean = clean[..(dot + 1)];
        return Truncate(clean, MaxSummary).Replace("|", "\\|");
    }

    /// <summary>Fin de la primera frase: «. » seguido de mayúscula, sin cortar abreviaturas («p. ej.», «sin.»).</summary>
    private static int FirstSentenceEnd(string text)
    {
        for (int i = text.IndexOf(". ", StringComparison.Ordinal); i > 0;
             i = text.IndexOf(". ", i + 1, StringComparison.Ordinal))
        {
            int wordStart = text.LastIndexOf(' ', i - 1) + 1;
            bool abbreviation = i - wordStart <= 2;
            if (!abbreviation && i + 2 < text.Length && char.IsUpper(text[i + 2])) return i;
        }

        return -1;
    }

    private static string StripComments(string text)
    {
        int at = text.IndexOf("//", StringComparison.Ordinal);
        return (at >= 0 ? text[..at] : text).Trim();
    }

    private static string Truncate(string text, int max) => text.Length <= max ? text : text[..(max - 1)].TrimEnd() + "…";

    private static string Clean(string text) =>
        string.Join(' ', text.Split((char[])[' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries));

    private static int Line(SyntaxNode node)
    {
        // Línea de la declaración (sin la documentación ni los atributos que la preceden).
        SyntaxToken first = node switch
        {
            MemberDeclarationSyntax m when m.Modifiers.Count > 0 => m.Modifiers[0],
            _ => node.GetFirstToken(),
        };
        return first.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
    }

    private static string FindRepositoryRoot()
    {
        for (DirectoryInfo? dir = new(Directory.GetCurrentDirectory()); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "CLAUDE.md"))) return dir.FullName;
        throw new DirectoryNotFoundException("No se encontró la raíz del repositorio (CLAUDE.md).");
    }
}
