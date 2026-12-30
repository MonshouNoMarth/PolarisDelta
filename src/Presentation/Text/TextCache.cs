namespace PolarisDelta.Presentation.Text;

/// <summary>
/// Cadenas precalculadas para dibujar texto variable en <c>_Draw</c> sin asignar: un <c>string</c> por carácter
/// (ASCII, Latin-1 y símbolos hasta U+27FF) y etiquetas numéricas frecuentes. Se crean una sola vez al cargar el tipo.
/// </summary>
public static class TextCache
{
    // ASCII, Latin-1 y los bloques de símbolos (flechas, formas, astronómicos) que usan los rótulos.
    private const int CharCount = 0x2800;
    private static readonly string[] Chars = BuildChars();

    /// <summary>"0°" … "29°".</summary>
    public static readonly string[] Degrees = BuildNumbers(30, 1, "°");

    /// <summary>"00'" … "59'".</summary>
    public static readonly string[] Minutes = BuildNumbers(60, 2, "'");

    /// <summary>Cadena de un carácter; "?" si está fuera del rango cacheado.</summary>
    public static string Char(char c) => c < CharCount ? Chars[c] : "?";

    private static string[] BuildChars()
    {
        var result = new string[CharCount];
        for (int i = 0; i < CharCount; i++)
            result[i] = ((char)i).ToString();
        return result;
    }

    private static string[] BuildNumbers(int count, int digits, string suffix)
    {
        var result = new string[count];
        for (int i = 0; i < count; i++)
            result[i] = i.ToString().PadLeft(digits, '0') + suffix;
        return result;
    }
}
