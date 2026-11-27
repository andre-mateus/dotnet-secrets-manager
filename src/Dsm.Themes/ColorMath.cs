namespace Dsm.Themes;

/// <summary>Colour arithmetic on 0xRRGGBB values.</summary>
public static class ColorMath
{
    /// <summary>
    /// The WCAG contrast ratio of two colours: 1 means identical (invisible), 21 is black on white. About 3 is comfortable for
    /// text in a terminal, and soft themes sit not far above that.
    /// </summary>
    public static double Contrast(int rgbA, int rgbB)
    {
        var (hi, lo) = (Luminance(rgbA), Luminance(rgbB));
        if (hi < lo) (hi, lo) = (lo, hi);
        return (hi + 0.05) / (lo + 0.05);
    }

    static double Luminance(int rgb) =>
        0.2126 * Channel((rgb >> 16) & 0xff) + 0.7152 * Channel((rgb >> 8) & 0xff) + 0.0722 * Channel(rgb & 0xff);

    static double Channel(int value)
    {
        var c = value / 255.0;
        return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
    }
}
