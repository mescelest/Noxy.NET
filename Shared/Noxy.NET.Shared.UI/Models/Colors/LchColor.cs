using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Noxy.NET.Shared.UI.Models.Abstractions;

namespace Noxy.NET.Shared.UI.Models.Colors;

public record LchColor : BaseColor
{
    public double Lightness { get; }
    public double Chroma { get; }
    public double Hue { get; }
    public override double Alpha { get; }

    public LchColor(double l, double c, double h, double alpha = 1.0)
    {
        Lightness = Math.Clamp(l, 0.0, 100.0);
        Chroma = Math.Max(c, 0.0);
        Hue = (h % 360 + 360) % 360;
        Alpha = Math.Clamp(alpha, 0.0, 1.0);
    }

    public override string ToCssString() => Alpha >= 1.0 ? $"lch({Css(Lightness)}% {Css(Chroma)} {Css(Hue)})" : $"lch({Css(Lightness)}% {Css(Chroma)} {Css(Hue)} / {AlphaCssString})";

    public override LabColor ToLab()
    {
        double hRad = Hue * (Math.PI / 180.0);
        double a = Chroma * Math.Cos(hRad);
        double b = Chroma * Math.Sin(hRad);

        return new(Lightness, a, b, Alpha);
    }

    public override RgbColor ToRgb() => ToLab().ToRgb();
    public override HexColor ToHex() => ToLab().ToHex();
    public override HslColor ToHsl() => ToLab().ToHsl();
    public override HsvColor ToHsv() => ToLab().ToHsv();
    public override XyzColor ToXyz() => ToLab().ToXyz();
    public override LchColor ToLch() => this;
    public override OkLabColor ToOkLab() => ToRgb().ToOkLab();
    public override OkLchColor ToOkLch() => ToOkLab().ToOkLch();

    public static bool TryParse(string input, [NotNullWhen(true)] out LchColor? color)
    {
        color = null;
        ReadOnlySpan<char> span = input.AsSpan().Trim();
        if (!span.StartsWith("lch", StringComparison.OrdinalIgnoreCase) || !TryPrepareFormat(span, 4, out ReadOnlySpan<char> content)) return false;

        if (!TryReadCssColorComponent(content, out ReadOnlySpan<char> tokenLightness, out ReadOnlySpan<char> rem1)) return false;
        if (!TryParsePercentageOrRaw(tokenLightness, out double l, percentageScale: 1.0)) return false;

        if (!TryReadCssColorComponent(rem1, out ReadOnlySpan<char> tokenChroma, out ReadOnlySpan<char> rem2)) return false;
        if (!double.TryParse(tokenChroma, CultureInfo.InvariantCulture, out double c)) return false;

        if (!TryReadCssColorComponent(rem2, out ReadOnlySpan<char> tokenHue, out ReadOnlySpan<char> rem3)) return false;
        if (!TryParseAngle(tokenHue, out double h)) return false;

        if (!TryReadAndParseAlpha(rem3, out double alpha)) return false;

        color = new(l, c, h, alpha);
        return true;
    }
}
