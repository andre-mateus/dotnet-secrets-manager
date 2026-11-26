using Terminal.Gui.App;
using Terminal.Gui.Configuration;

namespace Dsm.Themes;

/// <summary>Applies a theme to a Terminal.Gui application. Call it after Init and before the first window is created.</summary>
public static class ThemeApplier
{
    /// <param name="name">A name from <paramref name="registry"/>.</param>
    /// <param name="background">Whether plain areas follow the terminal's background or use the theme's. Ignored by the terminal and classic themes.</param>
    public static void Apply(IApplication app, ThemeRegistry registry, string name, BackgroundMode background)
    {
        var theme = registry.Resolve(name, () => TerminalIsDark(app));
        switch (theme.Kind)
        {
            case ThemeKind.Classic:
                return;
            case ThemeKind.Terminal:
                // 16-colour mode sends "ANSI blue" etc. instead of fixed RGB, so the terminal's palette decides the real colours.
                app.Driver!.Force16Colors = true;
                Install(SchemeBuilder.Terminal());
                return;
            default:
                Install(SchemeBuilder.Build(theme.Definition!.Colors, background));
                return;
        }
    }

    static void Install(ThemeSchemes schemes)
    {
        foreach (var schemeName in SchemeManager.GetSchemeNames().ToList())
            SchemeManager.AddScheme(schemeName, schemeName == "Error" ? schemes.Error : schemes.Normal);
    }

    // The terminal answers a background-colour query shortly after start; wait a moment for it. No answer -> assume dark.
    static bool TerminalIsDark(IApplication app)
    {
        for (var i = 0; i < 10 && app.Driver!.DefaultAttribute is null; i++) Thread.Sleep(30);
        return app.Driver!.DefaultAttribute is not { } d || d.Background.A == 0 || d.Background.IsDarkColor();
    }
}
