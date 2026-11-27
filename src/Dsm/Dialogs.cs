using System.Collections.ObjectModel;
using System.Text;
using Dsm.Themes;
using Terminal.Gui.App;
using Terminal.Gui.Input;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;

#pragma warning disable CS0618 // TextView obsolete; replacement (tui-cs/Editor) is a separate package, not worth it for one raw-JSON box

namespace Dsm;

/// <summary>Modal helpers shared by the main window and the typed builder.</summary>
public sealed class Dialogs(IApplication app)
{
    const string EditorHints = " ^S save │ ^A select all  ^X cut  ^C copy  ^V paste  ^Z undo │ F2 find  F3 next  F4 replace";

    string _lastFind = "";

    // '_' marks a hotkey in labels; keys, paths and values contain it, so switch that off for text we show.
    static readonly Rune NoHotKey = new('￿');

    /// <summary>Centre the buttons of every dialog created from now on (v2 defaults to the right edge). Call after Application.Init.</summary>
    public static void UseCenteredButtons()
    {
        Dialog.DefaultButtonAlignment = Alignment.Center;
        MessageBox.DefaultButtonAlignment = Alignment.Center;
    }

    public void Error(string title, string message) => MessageBox.ErrorQuery(app, title, message, "OK");

    /// <summary>Show a message and let the user choose; true = the first (accept) button.</summary>
    public bool Decide(string title, string message, string accept, string cancel) =>
        MessageBox.Query(app, title, message, accept, cancel) == 0;

    public bool Confirm(string title, string message) => MessageBox.Query(app, title, message, "Yes", "No") == 0;

    /// <summary>The colours JSON text gets in the editors that show JSON; set from the active theme.</summary>
    public SyntaxStyle Syntax { get; init; } = SyntaxStyle.Plain;

    /// <summary>
    /// Single-line input, or (multiline) a text editor with select/cut/copy/paste/undo plus find and replace. Null = cancelled.
    /// </summary>
    /// <param name="json">The multi-line text is JSON (with comments) and gets coloured; plain lists of items do not.</param>
    public string? Prompt(string title, string label, string initial, bool multiline = false, bool json = false)
    {
        string? result = null;
        var dialog = new Dialog { Title = title, Width = Dim.Percent(multiline ? 80 : 60), Height = multiline ? Dim.Percent(80) : 9 };
        var lbl = new Label { X = 1, Y = 0, Text = label, HotKeySpecifier = NoHotKey };
        View input = !multiline
            ? new TextField { X = 1, Y = 1, Width = Dim.Fill(1), Text = initial }
            : json
                ? new JsonTextView(Syntax) { X = 1, Y = 1, Width = Dim.Fill(1), Height = Dim.Fill(3), Text = initial }
                : new TextView { X = 1, Y = 1, Width = Dim.Fill(1), Height = Dim.Fill(3), Text = initial };
        var ok = new Button { Text = "OK", IsDefault = true };
        var cancel = new Button { Text = "Cancel" };
        ok.Accepting += (_, e) =>
        {
            result = input is TextView tv ? tv.Text : ((TextField)input).Text;
            app.RequestStop();
            e.Handled = true;
        };
        cancel.Accepting += (_, e) => { app.RequestStop(); e.Handled = true; };
        // Enter in a single-line field means OK. Without this the dialog's own default handling closes it and the edit is lost.
        if (input is TextField field)
            field.Accepting += (_, e) => { result = field.Text; app.RequestStop(); e.Handled = true; };
        dialog.Add(lbl, input);
        if (input is TextView editor)
        {
            var hints = new Label { X = 1, Y = Pos.AnchorEnd(3), Width = Dim.Fill(1), Text = EditorHints };
            var status = new Label { X = 1, Y = Pos.AnchorEnd(2), Width = Dim.Fill(1), Text = "" };
            dialog.Add(hints, status);
            // Ctrl+S saves from the keyboard. Tab types a tab here and Ctrl+Enter is the same key as Enter in most terminals,
            // so without this the OK button could only be reached with the mouse.
            editor.KeyDown += (_, k) =>
            {
                if (k == Key.S.WithCtrl) { result = editor.Text; app.RequestStop(); k.Handled = true; }
                else EditorKey(editor, status, k);
            };
        }
        dialog.AddButton(ok);
        dialog.AddButton(cancel);
        app.Run(dialog);
        dialog.Dispose();
        return result;
    }

    /// <summary>Pick one option from a list (it scrolls when it is long). Null = cancelled.</summary>
    /// <param name="selected">The option that starts highlighted.</param>
    /// <param name="note">Optional explanation shown under the list; may have several lines.</param>
    public int? Choose(string title, string[] options, int selected = 0, string? note = null)
    {
        int? result = null;
        var visibleRows = Math.Min(options.Length, 12);
        var noteLines = note?.Split('\n').Length ?? 0;
        Dim width = note is null ? 52 : Dim.Percent(80);
        // Explicit sizes: with Dim.Fill the list collapsed to zero rows inside the dialog (the button area takes several rows).
        var dialog = new Dialog { Title = title, Width = width, Height = visibleRows + 9 + (noteLines > 0 ? noteLines + 1 : 0) };
        var list = new ListView { X = 1, Y = 1, Width = Dim.Fill(1), Height = visibleRows };
        list.SetSource(new ObservableCollection<string>(options.Select(o => " " + o)));
        list.SelectedItem = Math.Clamp(selected, 0, options.Length - 1);
        var ok = new Button { Text = "OK", IsDefault = true };
        var cancel = new Button { Text = "Cancel" };
        ok.Accepting += (_, e) => { result = list.SelectedItem; app.RequestStop(); e.Handled = true; };
        cancel.Accepting += (_, e) => { app.RequestStop(); e.Handled = true; };
        // Enter on a list row picks it (same reason as in Prompt).
        list.Accepting += (_, e) => { result = list.SelectedItem; app.RequestStop(); e.Handled = true; };
        dialog.Add(list);
        if (note is not null) dialog.Add(new Label { X = 1, Y = visibleRows + 2, Height = noteLines, Text = note, HotKeySpecifier = NoHotKey });
        dialog.AddButton(ok);
        dialog.AddButton(cancel);
        app.Run(dialog);
        dialog.Dispose();
        return result;
    }

    void EditorKey(TextView editor, Label status, Key k)
    {
        if (k == Key.F2 || k == Key.W.WithCtrl) { Find(editor, status); k.Handled = true; }
        else if (k == Key.F3) { FindNext(editor, status); k.Handled = true; }
        else if (k == Key.F4 || k == Key.R.WithCtrl) { Replace(editor, status); k.Handled = true; }
    }

    void Find(TextView editor, Label status)
    {
        var text = Prompt("Find", "Search for (case-insensitive):", _lastFind);
        if (string.IsNullOrEmpty(text)) return;
        _lastFind = text;
        FindNext(editor, status);
    }

    void FindNext(TextView editor, Label status)
    {
        if (_lastFind.Length == 0) { Find(editor, status); return; }
        var found = editor.FindNextText(_lastFind, out var wrapped, false, false, "", false);
        status.Text = !found ? $" Not found: {_lastFind}" : wrapped ? " Search wrapped to the top" : "";
    }

    void Replace(TextView editor, Label status)
    {
        var find = Prompt("Replace", "Find (case-insensitive):", _lastFind);
        if (string.IsNullOrEmpty(find)) return;
        _lastFind = find;
        var with = Prompt("Replace", $"Replace every '{find}' with:", "");
        if (with is null) return;
        status.Text = editor.ReplaceAllText(find, false, false, with) ? $" Replaced all '{find}'" : $" Not found: {find}";
    }
}
