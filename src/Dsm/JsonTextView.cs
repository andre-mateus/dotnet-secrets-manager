using Dsm.Core;
using Dsm.Themes;
using Terminal.Gui.Drawing;
using Terminal.Gui.Views;
using Attr = Terminal.Gui.Drawing.Attribute;

#pragma warning disable CS0618 // TextView is marked obsolete in this version; see Dialogs.cs

namespace Dsm;

/// <summary>A text editor that colours JSON (with comments) as it draws, using the colours of the active theme.</summary>
sealed class JsonTextView : TextView
{
    // Above this many characters the colouring is switched off: it re-reads the whole text after every change.
    // shortcut: whole-text rescan on each edit; upgrade to rescanning only the changed lines if big files feel slow.
    const int MaxColouredChars = 200_000;

    readonly SyntaxStyle _style;
    JsonToken[][]? _tokens; // one array per line; null means "out of date, scan again before drawing"

    public JsonTextView(SyntaxStyle style)
    {
        _style = style;
        ContentsChanged += (_, _) => _tokens = null;
    }

    protected override void OnDrawNormalColor(List<Cell> line, int idxCol, int idxRow)
    {
        var field = GetAttributeForRole(VisualRole.Editable); // what ordinary text in this field looks like
        var tokens = _tokens ??= Scan();
        var foreground = idxRow < tokens.Length && idxCol < tokens[idxRow].Length ? _style.ForegroundFor(tokens[idxRow][idxCol]) : null;
        SetAttribute(foreground is { } colour ? new Attr(colour, field.Background) : field);
    }

    JsonToken[][] Scan()
    {
        var rows = new JsonToken[Lines][];
        var inBlockComment = false;
        var total = 0;
        for (var row = 0; row < rows.Length; row++)
        {
            var cells = GetLine(row);
            total += cells.Count;
            if (total > MaxColouredChars) { rows[row] = []; continue; }
            // One character per cell, so the tokens line up with the columns; anything unusual (emoji, combining marks) becomes a neutral character.
            var text = string.Create(cells.Count, cells, static (span, cs) =>
            {
                for (var i = 0; i < span.Length; i++) span[i] = cs[i].Grapheme is { Length: 1 } g ? g[0] : '\u0001';
            });
            rows[row] = JsonLexer.ClassifyLine(text, ref inBlockComment);
        }
        return rows;
    }
}
