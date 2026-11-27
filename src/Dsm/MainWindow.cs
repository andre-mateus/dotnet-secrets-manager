using System.Collections.ObjectModel;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Dsm.Core;
using Dsm.Themes;
using Terminal.Gui.App;
using Terminal.Gui.Drawing;
using Terminal.Gui.Input;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;

namespace Dsm;

public sealed class MainWindow : Window
{
    const string Hints = " n New │ + Item │ a Text │ e Edit │ d Del │ r Mask │ J Raw │ / Filter │ c Copy │ I/X .env │ A Azure │ S Settings │ q Quit";

    readonly IApplication _app;
    readonly Dialogs _ui;
    readonly ThemeSettingsStore _themes;
    readonly TypedBuilder _builder;
    readonly List<ProjectInfo> _projects;
    // '_' marks a hotkey in titles and labels; project names and file paths contain it ("My_App", "ql312_gj72g"), so switch that off.
    static readonly Rune NoHotKey = new('￿');

    readonly FrameView _projectFrame = new() { Title = "Projects", X = 0, Y = 0, Width = 32, Height = Dim.Fill(2), BorderStyle = LineStyle.Rounded, HotKeySpecifier = NoHotKey };
    readonly FrameView _secretFrame = new() { Title = "Secrets", X = 32, Y = 0, Width = Dim.Fill(), Height = Dim.Fill(2), BorderStyle = LineStyle.Rounded, HotKeySpecifier = NoHotKey };
    readonly ListView _projectList = new() { X = 0, Y = 0, Width = Dim.Fill(), Height = Dim.Fill() };
    readonly ListView _secretList = new() { X = 0, Y = 0, Width = Dim.Fill(), Height = Dim.Fill() };
    readonly Label _status = new() { X = 1, Y = Pos.AnchorEnd(2), Width = Dim.Fill(), HotKeySpecifier = NoHotKey };
    readonly Label _hints = new() { X = 0, Y = Pos.AnchorEnd(1), Width = Dim.Fill(), Text = Hints };
    readonly ObservableCollection<string> _projectRows = [];
    readonly ObservableCollection<string> _secretRows = [];

    SecretsDocument _doc = SecretsDocument.Parse("{}");
    SortedDictionary<string, string> _secrets = new(); // flat view of _doc for display
    List<string> _visibleKeys = [];
    string _filter = "";
    bool _mask;

    public MainWindow(IApplication app, List<ProjectInfo> projects, List<string> warnings, bool mask, ThemeSettingsStore themes, SyntaxStyle syntax)
    {
        _app = app;
        _ui = new Dialogs(app) { Syntax = syntax };
        _themes = themes;
        _builder = new TypedBuilder(_ui);
        _projects = projects;
        _mask = mask;
        Title = "dsm · .NET user-secrets";
        BorderStyle = LineStyle.Rounded;

        _secretFrame.X = Pos.Right(_projectFrame); // the project pane grows to fit its longest row
        _projectFrame.Add(_projectList);
        _secretFrame.Add(_secretList);
        Add(_projectFrame, _secretFrame, _status, _hints);
        _projectList.SetSource(_projectRows);
        _secretList.SetSource(_secretRows);
        _projectList.ValueChanged += (_, _) => LoadSelected();
        // Lists never hand arrow keys to the window: at the ends they stay put, and Left/Right switch panes explicitly.
        _projectList.KeyDown += (_, k) => Edge(_projectList, _projectRows.Count, k, right: _secretList);
        _secretList.KeyDown += (_, k) => Edge(_secretList, _secretRows.Count, k, left: _projectList);
        // App-level hook runs before any view (ListView's type-to-jump would swallow letters); skip while a dialog is on top so prompts can take typing.
        app.Keyboard.KeyDown += (_, k) => { if (ReferenceEquals(app.TopRunnable, this)) OnKey(null, k); };

        RefreshProjectRows();
        _projectList.SelectedItem = 0;
        LoadSelected();
        if (warnings.Count > 0) _status.Text = string.Join(" | ", warnings);
    }

    static void Edge(ListView list, int count, Key k, ListView? left = null, ListView? right = null)
    {
        var sel = list.SelectedItem ?? 0;
        if (k == Key.CursorDown && sel >= count - 1) k.Handled = true;
        else if (k == Key.CursorUp && sel <= 0) k.Handled = true;
        else if (k == Key.CursorRight && right is not null) { right.SetFocus(); k.Handled = true; }
        else if (k == Key.CursorLeft && left is not null) { left.SetFocus(); k.Handled = true; }
    }

    ProjectInfo? Current => _projectList.SelectedItem is int i && i >= 0 && i < _projects.Count ? _projects[i] : null;

    string? SecretsPath => Current?.UserSecretsId is { Length: > 0 } id ? SecretsDocument.PathFor(id) : null;

    string? SelectedKey => _secretList.SelectedItem is int i && i >= 0 && i < _visibleKeys.Count ? _visibleKeys[i] : null;

    void RefreshProjectRows()
    {
        var keep = _projectList.SelectedItem ?? 0;
        _projectRows.Clear();
        foreach (var p in _projects)
            _projectRows.Add(p.UserSecretsId is null ? $" ○ {p.Name}  (no secrets id)" : $" ● {p.Name}  ({CountFor(p)})");
        if (_projects.Count > 0) _projectList.SelectedItem = Math.Min(keep, _projects.Count - 1);
        // Room for the longest row plus the frame (2) and a margin (2), but never less than before, and never more than 56 columns.
        _projectFrame.Width = Math.Clamp(_projectRows.Select(r => r.Length).DefaultIfEmpty(0).Max() + 4, 32, 56);
    }

    /// <summary>Show the home folder as "~", so the status line stays short and the user name stays out of screenshots.</summary>
    static string Tilde(string path)
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return home.Length > 1 && path.StartsWith(home, StringComparison.Ordinal) ? "~" + path[home.Length..] : path;
    }

    static int CountFor(ProjectInfo p)
    {
        try { return SecretsDocument.Load(SecretsDocument.PathFor(p.UserSecretsId!)).Flat().Count; }
        catch { return 0; }
    }

    void LoadSelected()
    {
        _doc = SecretsDocument.Parse("{}");
        _secrets = new();
        var p = Current;
        if (p is null) return;
        _secretFrame.Title = $"Secrets · {p.Name}";
        if (SecretsPath is null)
        {
            _status.Text = $"{p.Name}: no UserSecretsId yet. Press 'a' to create one.";
            Redraw(resetSelection: true);
            return;
        }
        try { _doc = SecretsDocument.Load(SecretsPath); _secrets = _doc.Flat(); _status.Text = Tilde(SecretsPath); }
        catch (InvalidDataException e) { Error("Cannot read secrets.json", e.Message + "\nThe file was not modified."); }
        Redraw(resetSelection: true);
    }

    void Redraw(bool resetSelection = false)
    {
        var keep = resetSelection ? 0 : _secretList.SelectedItem ?? 0;
        _visibleKeys = _secrets.Keys.Where(k => _filter.Length == 0 || k.Contains(_filter, StringComparison.OrdinalIgnoreCase)).ToList();
        var width = _visibleKeys.Count == 0 ? 0 : _visibleKeys.Max(k => k.Length);
        _secretRows.Clear();
        if (_visibleKeys.Count == 0)
        {
            _secretRows.Add(_filter.Length > 0 ? $" (no keys match '{_filter}')" : " (no secrets yet - press 'a' to add one)");
            return;
        }
        foreach (var k in _visibleKeys)
        {
            var v = _secrets[k];
            var shown = _mask ? new string('•', Math.Clamp(v.Length, 1, 16)) : v.Replace("\n", "⏎");
            _secretRows.Add($" {k.PadRight(width)}  │  {shown}");
        }
        _secretList.SelectedItem = Math.Min(keep, _visibleKeys.Count - 1);
    }

    void OnKey(object? sender, Key key)
    {
        var handled = true;
        switch (key.AsRune.Value == 0 ? '\0' : (char)key.AsRune.Value)
        {
            case 'q': _app.RequestStop(); break;
            case 'a': AddSecret(); break;
            case 'n': NewTyped(); break;
            case '+': AppendItem(); break;
            case 'e': EditSelected(); break;
            case 'd': DeleteSelected(); break;
            case 'r': _mask = !_mask; Redraw(); break;
            case 'J': EditRaw(); break;
            case '/': { var f = Prompt("Filter", "Key contains:", _filter); if (f is not null) { _filter = f; Redraw(); } break; }
            case 'c': CopyKey(); break;
            case 'I': Import(); break;
            case 'X': Export(); break;
            case 'A': ExportAzure(); break;
            case 'S': OpenSettings(); break;
            default: handled = false; break;
        }
        key.Handled = handled;
    }

    // Returns false if the user declined to create an id.
    bool EnsureId()
    {
        var p = Current!;
        if (p.UserSecretsId is not null) return true;
        if (MessageBox.Query(_app, "Create UserSecretsId?", $"{p.Name} has no UserSecretsId.\nAdd a new GUID to {Path.GetFileName(p.CsprojPath)}?", "Yes", "No") != 0)
            return false;
        var id = Guid.NewGuid().ToString();
        try { ProjectDiscovery.SetUserSecretsId(p.CsprojPath, id); }
        catch (Exception e) { Error("Cannot update csproj", e.Message); return false; }
        _projects[_projectList.SelectedItem!.Value] = p with { UserSecretsId = id };
        RefreshProjectRows();
        return true;
    }

    void Save()
    {
        try { _doc.Save(SecretsPath!); }
        catch (Exception e) { Error("Save failed", e.Message); }
        _secrets = _doc.Flat();
        Redraw();
        RefreshProjectRows();
    }

    void AddSecret()
    {
        if (Current is null || !EnsureId()) return;
        var key = Prompt("Add secret", "Key (use : for sections):", "");
        if (string.IsNullOrWhiteSpace(key)) return;
        var value = Prompt("Add secret", $"Value for {key}:", "", multiline: false);
        if (value is null) return;
        try { _doc.Set(key.Trim(), value); }
        catch (InvalidOperationException e) { Error("Not saved", e.Message); return; }
        Save();
    }

    void EditSelected()
    {
        if (SecretsPath is null || SelectedKey is not { } key) return;
        if (_doc.IsContainer(key))
        {
            _status.Text = _doc.CanAppend(key) ? "Empty array: press '+' to add items." : "Empty object: use the raw editor (J) or delete and re-add with 'n'.";
            return;
        }
        var text = _secrets[key];
        while (true)
        {
            var value = Prompt("Edit secret", $"{key} - {TypedValue.Describe(_doc.KindOf(key))}:", text);
            if (value is null) return;
            if (_doc.TryEdit(key, value, out var error)) { Save(); return; }
            Error("Invalid value - nothing saved", error);
            text = value;
        }
    }

    void NewTyped()
    {
        if (Current is null || !EnsureId()) return;
        var key = Prompt("New typed value", "Key (use : for sections):", "")?.Trim();
        if (string.IsNullOrEmpty(key)) return;
        if (_doc.Exists(key)) { Error("Already exists", $"'{key}' is already in this file. Edit it, or delete it first."); return; }
        var node = _builder.Build(key);
        if (node is null) return;
        var text = SecretsDocument.Pretty(node);
        while (true)
        {
            // The preview is editable: the user can still tweak the JSON, and it must parse before anything is saved.
            text = Prompt($"Preview of '{key}' - Ctrl+S saves", "Check the result (you can still edit it):", text, multiline: true, json: true);
            if (text is null) return;
            try { node = JsonNode.Parse(text)!; break; }
            catch (Exception e) when (e is JsonException or ArgumentNullException) { Error("Invalid JSON - nothing saved", e.Message); }
        }
        try { _doc.SetNode(key, node); }
        catch (InvalidOperationException e) { Error("Not saved", e.Message); return; }
        Save();
    }

    void AppendItem()
    {
        if (SecretsPath is null || SelectedKey is not { } key || !_doc.CanAppend(key))
        {
            _status.Text = "'+' works on an item of a simple array, or on an empty array.";
            return;
        }
        var kind = _doc.ElementKind(key);
        if (kind is null)
        {
            var t = _ui.Choose("Type of the new item", TypedBuilder.ScalarNames);
            if (t is null) return;
            kind = (ScalarKind)t.Value;
        }
        var node = _builder.ReadScalar("New array item", kind.Value);
        if (node is null) return;
        try { _doc.AddItem(key, node); }
        catch (InvalidOperationException e) { Error("Not saved", e.Message); return; }
        Save();
    }

    void DeleteSelected()
    {
        if (SecretsPath is null || SelectedKey is not { } key) return;
        if (MessageBox.Query(_app, "Delete", $"Delete '{key}'?", "Yes", "No") != 0) return;
        try { _doc.Remove(key); }
        catch (InvalidOperationException e) { Error("Not deleted", e.Message); return; }
        Save();
    }

    void EditRaw()
    {
        if (Current is null || !EnsureId()) return;
        var text = Prompt("Raw secrets.json", "Edit JSON (Ctrl+S saves, Esc cancels):", _doc.ToJson(), multiline: true, json: true);
        if (text is null) return;
        try { _doc = SecretsDocument.Parse(text); }
        catch (InvalidDataException e) { Error("Invalid JSON - nothing saved", e.Message); return; }
        Save();
    }

    // DSM_NO_CLIPBOARD=1 keeps dsm away from the system clipboard entirely (the demo recordings use it so they can never
    // replace what the person running them had copied).
    static bool ClipboardAllowed => string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DSM_NO_CLIPBOARD"));

    void CopyKey()
    {
        if (SelectedKey is not { } key) return;
        if (!ClipboardAllowed) { _status.Text = "Clipboard disabled (DSM_NO_CLIPBOARD is set)"; return; }
        try { _app.Clipboard?.SetClipboardData(key); _status.Text = $"Copied key '{key}'"; }
        catch (Exception e) { _status.Text = "Clipboard unavailable: " + e.Message; }
    }

    void Import()
    {
        if (Current is null || !EnsureId()) return;
        var path = Prompt("Import .env", "Path to .env file:", "");
        if (string.IsNullOrWhiteSpace(path)) return;
        try
        {
            foreach (var (k, v) in EnvFormat.Import(File.ReadAllText(path.Trim()))) _doc.Set(k, v);
        }
        catch (Exception e) { Error("Import failed", e.Message); return; }
        Save();
    }

    void Export()
    {
        if (SecretsPath is null) return;
        var path = Prompt("Export .env", "Write to file (plaintext!):", ".env");
        if (string.IsNullOrWhiteSpace(path)) return;
        var full = Path.GetFullPath(path.Trim());
        if (File.Exists(full) && !_ui.Confirm("Overwrite file?", $"{full} already exists. Replace it?")) return;
        try { PrivateFile.WriteAllText(full, EnvFormat.Export(_secrets)); _status.Text = "Exported to " + full + (OperatingSystem.IsWindows() ? "" : " (readable by you only)"); }
        catch (Exception e) { Error("Export failed", e.Message); }
    }

    // Settings: for now only the theme. The choice is saved to settings.json for the next start (the colours of a running
    // UI are not swapped). The background setting is edited in the file, not here.
    void OpenSettings()
    {
        var names = _themes.Names.ToArray();
        var background = _themes.Background == BackgroundMode.Theme
            ? "the theme's own colour (\"background\": \"theme\")"
            : "your terminal's own (\"background\": \"terminal\")";
        var note = $"Your choice is saved in {Tilde(_themes.Path)}\nand takes effect the next time dsm starts.\nBackground: {background}. Change it in that file.";

        var choice = _ui.Choose("Settings - theme", names, Math.Max(Array.IndexOf(names, _themes.ActiveTheme), 0), note);
        if (choice is null) return;

        var picked = names[choice.Value];
        try
        {
            _themes.Save(picked);
            _status.Text = $"Theme '{picked}' saved to {Tilde(_themes.Path)}. Restart dsm to use it.";
        }
        catch (InvalidDataException e)
        {
            Error("Settings not saved", $"{_themes.Path} is not valid JSON, so it was left alone:\n{e.Message}\nFix the file, then try again.");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            Error("Settings not saved", e.Message);
        }
    }

    void ExportAzure()
    {
        if (SecretsPath is null || _secrets.Count == 0) { _status.Text = "Nothing to export for this project."; return; }
        var choice = _ui.Choose("Export to Azure App Service", ["Linux / containers  (nested keys use __)", "Windows  (nested keys keep :)"]);
        if (choice is null) return;
        var sticky = _ui.Confirm("Slot settings", "Mark every setting as a deployment-slot (sticky) setting?");
        var result = AzureExport.Build(_doc, choice == 0 ? AzureTarget.Linux : AzureTarget.Windows, sticky);

        var notes = result.Skipped.Select(s => "SKIPPED  " + s).Concat(result.Warnings.Select(w => "WARNING  " + w)).ToList();
        // Anything skipped or flagged needs a human decision before the JSON is shown or put on the clipboard.
        if (notes.Count > 0 && !_ui.Decide(
                $"Azure export: {result.Count} ready, {result.Skipped.Count} skipped, {result.Warnings.Count} warning(s)",
                string.Join("\n", notes.Take(12)) + (notes.Count > 12 ? $"\n...and {notes.Count - 12} more" : "") +
                $"\n\nContinue with the {result.Count} valid setting(s)? SKIPPED ones are left out.",
                "Continue", "Cancel"))
        {
            _status.Text = "Azure export cancelled.";
            return;
        }

        var copied = false;
        try { if (ClipboardAllowed && _app.Clipboard is { } clipboard) { clipboard.SetClipboardData(result.Json); copied = true; } }
        catch (Exception) { /* clipboard unavailable: the editor below still lets the user select and copy */ }
        _status.Text = copied ? $"Azure JSON for {result.Count} settings copied to the clipboard" : _status.Text;
        _ui.Prompt($"Azure Advanced edit JSON - {result.Count} settings{(copied ? " (copied)" : "")}",
            "PLAIN-TEXT SECRETS. ^A then ^C to copy, then paste in Environment variables > Advanced edit:", result.Json, multiline: true, json: true);
    }

    void Error(string title, string message) => _ui.Error(title, message);

    string? Prompt(string title, string label, string initial, bool multiline = false, bool json = false) => _ui.Prompt(title, label, initial, multiline, json);
}
