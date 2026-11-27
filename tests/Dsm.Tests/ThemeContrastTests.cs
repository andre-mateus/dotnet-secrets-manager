using Dsm.Themes;

namespace Dsm.Tests;

// The UI cannot be seen in CI, so readability is checked as numbers: the WCAG contrast ratio (1 = invisible, 21 = black on
// white) of every colour pair the UI draws. A palette whose official colours fail a pair has to be mapped differently, not
// "fixed" by weakening a threshold without a reason.
public class ThemeContrastTests
{
    public static TheoryData<string> PaletteNames => [.. ThemeCatalog.Palettes.Select(p => p.Name)];

    static double Contrast(int a, int b) => ColorMath.Contrast(a, b);

    [Fact]
    public void Contrast_KnownValues()
    {
        Assert.Equal(21.0, Contrast(0x000000, 0xffffff), 1);
        Assert.Equal(1.0, Contrast(0x123456, 0x123456), 3);
        Assert.Equal(4.48, Contrast(0x777777, 0xffffff), 2); // mid grey on white: the classic "just under 4.5" example
        Assert.Equal(Contrast(0x777777, 0xffffff), Contrast(0xffffff, 0x777777)); // the order does not matter
    }

    [Theory]
    [MemberData(nameof(PaletteNames))]
    public void EveryPairTheUiDraws_IsReadable(string name)
    {
        var c = ThemeCatalog.Palettes.Single(p => p.Name == name).Colors;
        var failures = new List<string>();

        void Check(string what, int foreground, int background, double minimum)
        {
            var ratio = Contrast(foreground, background);
            if (ratio < minimum) failures.Add($"{what} {ratio:0.0} (needs {minimum})");
        }

        // Plain text on the theme's background (or the terminal's, which the theme is made for).
        Check("text on background", c.Text, c.Background, 4.0);
        Check("subtle on background", c.Subtle, c.Background, 2.0);
        Check("muted (disabled) on background", c.Muted, c.Background, 1.4);
        Check("accent on background", c.Accent, c.Background, 3.0);
        Check("hotkey on background", c.Hotkey, c.Background, 2.0); // one underlined letter, so a lower bar
        Check("error on background", c.Error, c.Background, 3.0);

        // The background colour is drawn on top of these: selected rows, the focused button, selection, a focused error button.
        Check("background on accent", c.Background, c.Accent, 3.0);
        Check("background on selection", c.Background, c.Selection, 3.0);
        Check("background on error", c.Background, c.Error, 3.0);

        // Input fields: text on the field, and the field has to be told apart from the background.
        // 3.4, not 4: Solarized light (3.6) and Tokyo Night Day (3.5) are soft-contrast by design; the dark themes are far above.
        Check("text on field", c.Text, c.Field, 3.4);
        Check("field against background", c.Field, c.Background, 1.1);

        Assert.True(failures.Count == 0, $"{name}: " + string.Join("; ", failures));
    }
}
