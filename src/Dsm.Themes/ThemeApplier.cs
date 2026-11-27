using Terminal.Gui.App;
using Terminal.Gui.Configuration;

namespace Dsm.Themes;

/// <summary>Applies a theme to a Terminal.Gui application. Call it after Init and before the first window is created.</summary>
public static class ThemeApplier
{
    /// <param name="name">A name from <paramref name="registry"/>.</param>
    /// <param name="background">Whether plain areas follow the terminal's background or use the theme's. Ignored by the terminal and classic themes.</param>
    /// <returns>The colours for JSON text in the editors that go with the theme.</returns>
    public static SyntaxStyle Apply(IApplication app, ThemeRegistry registry, string name, BackgroundMode background)
    {
        var theme = registry.Resolve(name);
        switch (theme.Kind)
        {
            case ThemeKind.Classic:
                return SyntaxStyle.Plain;
            case ThemeKind.Terminal:
                // 16-colour mode sends "ANSI blue" etc. instead of fixed RGB, so the terminal's palette decides the real colours.
                app.Driver!.Force16Colors = true;
                Install(SchemeBuilder.Terminal());
                return SyntaxStyle.Ansi();
            default:
                Install(SchemeBuilder.Build(theme.Definition!.Colors, background));
                return SyntaxStyle.From(theme.Definition.Colors);
        }
    }

    static void Install(ThemeSchemes schemes)
    {
        foreach (var schemeName in SchemeManager.GetSchemeNames().ToList())
            SchemeManager.AddScheme(schemeName, schemeName == "Error" ? schemes.Error : schemes.Normal);
    }
}
