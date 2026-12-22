using System.Globalization;
using System.Text.Json;

namespace Tidebar.Core;

/// <summary>Renkler "#RRGGBB" biçimindedir. Kose 1 normal yuvarlaklık, 0 düz köşedir. Cam 0 saydam, 1 dolu.</summary>
public sealed record Tema(string Ad, string Zemin, string Kart, string Kenar, string Metin, string Soluk, string Vurgu, string Uyari,
    double Cam = 0.69, double Kose = 1, string Yazi = "Segoe UI Variable Text, Segoe UI")
{
    public static readonly IReadOnlyList<Tema> Hazir =
    [
        new("Deniz", "#0A1F2E", "#112B3D", "#3A6078", "#EAF6F5", "#A3BFCA", "#5EEAD4", "#FBBF77"),
        new("Açık", "#F3F7F8", "#FFFFFF", "#B4C6CD", "#10242F", "#4C6470", "#0B7A75", "#9A4B00", Cam: 0.82),
        new("Minimal", "#161616", "#202020", "#4A4A4A", "#F2F2F2", "#B0B0B0", "#E6E6E6", "#F0B76A", Cam: 0.86, Kose: 0.6),
        new("Neon", "#0B0518", "#170A2E", "#7B2FF7", "#F6EFFF", "#C2A8E8", "#FF3DCB", "#FFD23F", Cam: 0.74),
        new("Pixel", "#1B2A1B", "#263B26", "#5E8C4A", "#E9F5D8", "#B3CC9B", "#A6E22E", "#FFB84D", Cam: 0.92, Kose: 0, Yazi: "Lucida Console, Consolas"),
        new("Retro", "#2B1D12", "#3A2819", "#8A6238", "#FBE9C6", "#D3B58A", "#FF9F45", "#FFD166", Cam: 0.9, Kose: 0.35, Yazi: "Georgia, Segoe UI"),
    ];

    public static (byte R, byte G, byte B)? Renk(string? s) =>
        s is { Length: 7 } && s[0] == '#' && int.TryParse(s.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var n)
            ? ((byte)(n >> 16), (byte)(n >> 8), (byte)n) : null;

    public static string Hex(int r, int g, int b) => $"#{Math.Clamp(r, 0, 255):X2}{Math.Clamp(g, 0, 255):X2}{Math.Clamp(b, 0, 255):X2}";

    public bool Gecerli => Ad is { Length: > 0 and <= 40 } && Yazi is { Length: > 0 and <= 120 } && Cam is >= 0.2 and <= 1 && Kose is >= 0 and <= 1.5
        && ((string?[])[Zemin, Kart, Kenar, Metin, Soluk, Vurgu, Uyari]).All(r => Renk(r) is not null);

    public bool AcikMi => Parlaklik(Zemin) > 0.4;

    /// <returns>Dosya geçerli bir tema değilse null.</returns>
    public static Tema? Oku(string json)
    {
        try { return JsonSerializer.Deserialize<Tema>(json) is { Gecerli: true } t ? t : null; }
        catch (JsonException) { return null; }
    }

    public string Yaz() => JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });

    /// <summary>WCAG karşıtlık oranı, 1-21.</summary>
    public static double Karsitlik(string a, string b)
    {
        var (x, y) = (Parlaklik(a), Parlaklik(b));
        return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
    }

    public static double Parlaklik(string renk)
    {
        var (r, g, b) = Renk(renk) ?? default;
        return 0.2126 * L(r) + 0.7152 * L(g) + 0.0722 * L(b);
        static double L(byte k) { var d = k / 255.0; return d <= 0.04045 ? d / 12.92 : Math.Pow((d + 0.055) / 1.055, 2.4); }
    }

    /// <summary>Vurgu rengini değiştirir. Zeminde okunmayacak kadar yakınsa açar veya koyultur.</summary>
    public Tema VurguIle(string renk)
    {
        if (Renk(renk) is not { } k) return this;
        double r = k.R, g = k.G, b = k.B;
        var hedef = AcikMi ? 0 : 255;
        for (var i = 0; i < 20 && Karsitlik(Hex((int)r, (int)g, (int)b), Zemin) < 4.5; i++) (r, g, b) = (r + (hedef - r) * 0.12, g + (hedef - g) * 0.12, b + (hedef - b) * 0.12);
        return this with { Vurgu = Hex((int)r, (int)g, (int)b) };
    }

    /// <summary>Resmin en belirgin canlı rengi. Resim BGRA piksellerdir. Renksizse null.</summary>
    public static string? BelirginRenk(ReadOnlySpan<byte> bgra)
    {
        Span<double> agirlik = stackalloc double[24];
        Span<double> toplam = stackalloc double[72];
        for (var i = 0; i + 3 < bgra.Length; i += 4)
        {
            if (bgra[i + 3] < 128) continue;
            double b = bgra[i], g = bgra[i + 1], r = bgra[i + 2];
            var (enb, enk) = (Math.Max(r, Math.Max(g, b)), Math.Min(r, Math.Min(g, b)));
            var fark = enb - enk;
            if (enb < 50 || fark < 38) continue;
            var ton = enb == r ? (g - b) / fark % 6 : enb == g ? (b - r) / fark + 2 : (r - g) / fark + 4;
            var k = (int)((ton < 0 ? ton + 6 : ton) * 4) % 24;
            var a = fark / 255 * (enb / 255);
            agirlik[k] += a;
            (toplam[k * 3], toplam[k * 3 + 1], toplam[k * 3 + 2]) = (toplam[k * 3] + r * a, toplam[k * 3 + 1] + g * a, toplam[k * 3 + 2] + b * a);
        }
        var en = 0;
        for (var k = 1; k < 24; k++) if (agirlik[k] > agirlik[en]) en = k;
        return agirlik[en] < bgra.Length / 4 * 0.002 || agirlik[en] == 0 ? null : Hex((int)Math.Round(toplam[en * 3] / agirlik[en]), (int)Math.Round(toplam[en * 3 + 1] / agirlik[en]), (int)Math.Round(toplam[en * 3 + 2] / agirlik[en]));
    }
}

public static class Zamanli
{
    /// <summary>Gece yarısını aşan aralıklar da çalışır, örneğin 22-7.</summary>
    public static bool Arada(int saat, int bas, int bit) => bas == bit ? false : bas < bit ? saat >= bas && saat < bit : saat >= bas || saat < bit;

    /// <summary>Mevsimin veya özel günün vurgu rengi.</summary>
    public static (string Ad, string Renk) Mevsim(DateOnly g) => (g.Month, g.Day) switch
    {
        (4, 23) => ("23 Nisan", "#FF5A5F"),
        (5, 19) => ("19 Mayıs", "#FF5A5F"),
        (8, 30) => ("30 Ağustos", "#FF5A5F"),
        (10, 29) => ("29 Ekim", "#FF5A5F"),
        (12, >= 30) or (1, 1) => ("Yılbaşı", "#FFD166"),
        (12 or 1 or 2, _) => ("Kış", "#9BD8FF"),
        (3 or 4 or 5, _) => ("İlkbahar", "#FF9EC4"),
        (6 or 7 or 8, _) => ("Yaz", "#FFD447"),
        _ => ("Sonbahar", "#FF9A4D"),
    };

    /// <summary>Güneşin gölgesi: sabah sola, akşam sağa uzar. Kaydırma -1 ile 1, uzama 1 ile 1.8 arası. Gece gölge kısadır.</summary>
    public static (double Kaydir, double Uza) Golge(double saat)
    {
        if (saat is < 6 or > 20) return (0, 1);
        var k = (saat - 13) / 7;
        return (k, 1 + 0.8 * k * k);
    }
}
