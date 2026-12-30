using System;
using Godot;

namespace PolarisDelta.Presentation.Text;

/// <summary>
/// Texto dibujado carácter a carácter con <see cref="Font.DrawChar(Rid, Vector2, long, int, Color?, float)"/>, que
/// recibe el código del carácter: sin <c>string</c> que convertir ni texto que maquetar. <c>DrawString</c> guarda el
/// texto maquetado en una caché pequeña por fuente; con los cientos de rótulos distintos de una carta esa caché se
/// renueva sin parar y cada rótulo se vuelve a maquetar en cada frame (~9 µs por rótulo medidos, frente a ~0,5 µs
/// por carácter aquí). Sin asignaciones tras el primer uso de cada carácter.
/// </summary>
/// <remarks>
/// <c>DrawChar</c> solo busca el glifo en la fuente y sus reservas explícitas, no en las del sistema. Los caracteres
/// que ninguna de ellas tiene (p. ej. ⚹ si falta en la fuente de símbolos instalada) se dibujan con
/// <c>DrawString</c>, que sí recurre al sistema; cuál es el caso se averigua una vez por carácter.
/// </remarks>
public static class GlyphRun
{
    private const byte Unknown = 0;
    private const byte Direct = 1;
    private const byte SystemFallback = 2;

    private static readonly byte[] State = new byte[char.MaxValue + 1];
    private static Font? _font;
    private static Rid[] _rids = [];
    private static TextServer? _textServer;

    /// <summary>Texto variable a paso fijo (fuente monoespaciada); los espacios no se dibujan.</summary>
    /// <param name="canvasItem"><c>GetCanvasItem()</c> del control que se está dibujando.</param>
    /// <param name="baseline">Ordenada de la línea base.</param>
    /// <param name="advance">Paso fijo entre caracteres.</param>
    public static void Draw(Font font, Rid canvasItem, float x, float baseline, ReadOnlySpan<char> text, float advance,
        int fontSize, Color color)
    {
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (c == ' ') continue;
            DrawOne(font, canvasItem, new Vector2(x + i * advance, baseline), c, fontSize, color);
        }
    }

    /// <summary>Rótulo fijo a paso fijo.</summary>
    public static void Draw(Font font, Rid canvasItem, float x, float baseline, string text, float advance,
        int fontSize, Color color) => Draw(font, canvasItem, x, baseline, text.AsSpan(), advance, fontSize, color);

    /// <summary>
    /// Texto corto centrado en <paramref name="at"/> (glifos de la rueda: símbolos de ancho propio y cifras). El ancho
    /// es la suma de los avances de cada carácter. <paramref name="middle"/> es (ascenso − descenso) / 2 de la fuente
    /// a ese tamaño.
    /// </summary>
    public static void DrawCentered(Font font, Rid canvasItem, string text, Vector2 at, int fontSize, float middle,
        Color color)
    {
        float width = 0;
        for (int i = 0; i < text.Length; i++)
            width += Advance(font, text[i], fontSize);

        float x = at.X - width / 2;
        float baseline = at.Y + middle;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            DrawOne(font, canvasItem, new Vector2(x, baseline), c, fontSize, color);
            x += Advance(font, c, fontSize);
        }
    }

    private static void DrawOne(Font font, Rid canvasItem, Vector2 position, char c, int fontSize, Color color)
    {
        if (StateOf(font, c) == Direct)
            font.DrawChar(canvasItem, position, c, fontSize, color);
        else
            font.DrawString(canvasItem, position, TextCache.Char(c), HorizontalAlignment.Left, -1, fontSize, color);
    }

    private static float Advance(Font font, char c, int fontSize) => StateOf(font, c) == Direct
        ? font.GetCharSize(c, fontSize).X
        : font.GetStringSize(TextCache.Char(c), HorizontalAlignment.Left, -1, fontSize).X;

    /// <summary>Si la fuente (o una reserva explícita suya) tiene el glifo; se consulta una vez por carácter.</summary>
    private static byte StateOf(Font font, char c)
    {
        if (!ReferenceEquals(font, _font)) Bind(font);
        byte state = State[c];
        if (state != Unknown) return state;

        state = SystemFallback;
        foreach (Rid rid in _rids)
        {
            if (!_textServer!.FontHasChar(rid, c)) continue;
            state = Direct;
            break;
        }

        State[c] = state;
        return state;
    }

    private static void Bind(Font font)
    {
        _font = font;
        _textServer = TextServerManager.GetPrimaryInterface();
        Godot.Collections.Array<Rid> rids = font.GetRids();
        _rids = new Rid[rids.Count];
        for (int i = 0; i < _rids.Length; i++) _rids[i] = rids[i];
        Array.Clear(State);
    }
}
