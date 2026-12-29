using System.Globalization;
using System.Text.Json;

namespace Tidebar.Core;

/// <summary>Renkler "#RRGGBB" biçimindedir. Kose 1 normal yuvarlaklık, 0 düz köşedir. Cam 0 saydam, 1 dolu.</summary>
public sealed record Tema(string Ad, string Zemin, string Kart, string Kenar, string Metin, string Soluk, string Vurgu, string Uyari,
    double Cam = 0.69, double Kose = 1, string Yazi = "Segoe UI Variable Text, Segoe UI")
{
    /// <summary>Ekranda yazan ad. Hazır temaların <see cref="Ad"/>'ı ayarlarda saklandığı için her dilde Türkçedir.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public string Gorunen => Hazir.Contains(this) ? Dil.C(Ad, "tema") : Ad;
    public static string GorunenAd(string ad) => Hazir.FirstOrDefault(t => t.Ad == ad)?.Gorunen ?? ad;

    public static readonly IReadOnlyList<Tema> Hazir =
    [
        new("Deniz", "#0A1F2E", "#112B3D", "#3A6078", "#EAF6F5", "#A3BFCA", "#5EEAD4", "#FBBF77"),
        new("Açık", "#F3F7F8", "#FFFFFF", "#B4C6CD", "#10242F", "#4C6470", "#0B7A75", "#9A4B00", Cam: 0.82),
        new("Minimal", "#161616", "#202020", "#4A4A4A", "#F2F2F2", "#B0B0B0", "#E6E6E6", "#F0B76A", Cam: 0.86, Kose: 0.6),
        new("Neon", "#0B0518", "#170A2E", "#7B2FF7", "#F6EFFF", "#C2A8E8", "#FF3DCB", "#FFD23F", Cam: 0.74),
        new("Pixel", "#1B2A1B", "#263B26", "#5E8C4A", "#E9F5D8", "#B3CC9B", "#A6E22E", "#FFB84D", Cam: 0.92, Kose: 0, Yazi: "Lucida Console, Consolas"),
        new("Retro", "#2B1D12", "#3A2819", "#8A6238", "#FBE9C6", "#D3B58A", "#FF9F45", "#FFD166", Cam: 0.9, Kose: 0.35, Yazi: "Georgia, Segoe UI"),
        new("Gün Batımı", "#2A1020", "#3A1830", "#8A4560", "#FFEFE6", "#E0B3B0", "#FF8A5B", "#FFD166", Cam: 0.76),
        new("Orman", "#10201A", "#182D24", "#4A7A5E", "#EAF5EC", "#A9C7B2", "#7BD88F", "#F2C14E", Cam: 0.76),
        new("Mürekkep", "#0E1030", "#171A42", "#4B52A0", "#ECEEFF", "#AEB4E0", "#8FA2FF", "#FFC078", Cam: 0.76),
        new("Lavanta", "#F5F1FB", "#FFFFFF", "#C4B5DD", "#2A1E40", "#5F5178", "#6B3FC0", "#9A4B00", Cam: 0.82, Kose: 1.2),
        new("Kâğıt", "#F8F3E8", "#FFFDF7", "#CDBFA3", "#2E2618", "#655A45", "#8A4B12", "#A33A1E", Cam: 0.9, Kose: 0.5, Yazi: "Sitka Text, Georgia, Segoe UI"),
    ];

    /// <summary>Tek renkten bütün tema: zemin, kart ve kenar o rengin koyu veya açık tonlarıdır. Yazılar her tonda okunur kalır.</summary>
    public static Tema Renkten(string ad, string renk, bool acik)
    {
        var (ton, doygun) = Ton(renk);
        var d = Math.Min(doygun, 0.6);
        var t = acik
            ? new Tema(ad, Hsl(ton, d * 0.7, 0.955), "#FFFFFF", Hsl(ton, d * 0.6, 0.76), Hsl(ton, d * 0.7, 0.12), Hsl(ton, d * 0.35, 0.34), renk, "#9A4B00", Cam: 0.84)
            : new Tema(ad, Hsl(ton, d, 0.095), Hsl(ton, d, 0.145), Hsl(ton, d * 0.75, 0.36), Hsl(ton, d * 0.8, 0.95), Hsl(ton, d * 0.45, 0.75), renk, "#FFC078", Cam: 0.76);
        return t.VurguIle(renk);
    }

    private static (double Ton, double Doygunluk) Ton(string renk)
    {
        var (r, g, b) = Renk(renk) ?? default;
        double en = Math.Max(r, Math.Max(g, b)), az = Math.Min(r, Math.Min(g, b)), f = en - az;
        if (f == 0) return (0, 0);
        var h = en == r ? 60 * ((g - b) / f % 6) : en == g ? 60 * ((b - r) / f + 2) : 60 * ((r - g) / f + 4);
        return (h < 0 ? h + 360 : h, f / en);
    }

    private static string Hsl(double h, double s, double l)
    {
        double K(double n) { var k = (n + h / 30) % 12; return l - s * Math.Min(l, 1 - l) * Math.Max(-1, Math.Min(Math.Min(k - 3, 9 - k), 1)); }
        return Hex((int)Math.Round(K(0) * 255), (int)Math.Round(K(8) * 255), (int)Math.Round(K(4) * 255));
    }

    /// <summary>Camın kendi rengi, zeminden biraz koyudur; açık temada zeminin kendisidir.</summary>
    public (byte R, byte G, byte B) CamRengi
    {
        get
        {
            var (r, g, b) = Renk(Zemin) ?? default;
            var k = AcikMi ? 1 : 0.78;
            return ((byte)(r * k), (byte)(g * k), (byte)(b * k));
        }
    }

    /// <summary>Camın arkasındaki parlaklığa göre gereken en az doluluk: ikinci yazı rengi bile 4,5 karşıtlıkta kalır.</summary>
    /// <param name="arka">Arkadaki yüzeyin gri değeri, 0 siyah, 1 beyaz.</param>
    /// <param name="zemin">Camın rengi, verilmezse temanınki.</param>
    /// <param name="enAz">İstenen doluluk, verilmezse temanınki.</param>
    public double GerekenCam(double arka, (byte R, byte G, byte B)? zemin = null, double? enAz = null)
    {
        var (r, g, b) = zemin ?? CamRengi;
        var cam = enAz ?? Cam;
        var a = Math.Clamp(arka, 0, 1) * 255;
        for (var d = cam; d < 0.97; d += 0.01)
            if (Karsitlik(Hex(K(r, d), K(g, d), K(b, d)), Soluk) >= 4.5) return d;
        return Math.Max(cam, 0.97);
        int K(byte renk, double d) => (int)Math.Round(renk * d + a * (1 - d));
    }

    public static (byte R, byte G, byte B)? Renk(string? s) =>
        s is { Length: 7 } && s[0] == '#' && int.TryParse(s.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var n)
            ? ((byte)(n >> 16), (byte)(n >> 8), (byte)n) : null;

    public static string Hex(int r, int g, int b) => $"#{Math.Clamp(r, 0, 255):X2}{Math.Clamp(g, 0, 255):X2}{Math.Clamp(b, 0, 255):X2}";

    public bool Gecerli => Ad is { Length: > 0 and <= 40 } && Yazi is { Length: > 0 and <= 120 } && Cam is >= 0.2 and <= 1 && Kose is >= 0 and <= 1.5
        && ((string?[])[Zemin, Kart, Kenar, Metin, Soluk, Vurgu, Uyari]).All(r => Renk(r) is not null);

    public bool AcikMi => Parlaklik(Zemin) > 0.4;

    /// <summary>Kart ve düğme tabakalarının koyuluk çarpanı. Açık zeminde siyah tabaka aynı oranda çok daha ağır görünür.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public double OrtuOrani => AcikMi ? 0.5 : 1;

    /// <summary>Vurgu renginin seçili düğmenin üstünde de okunan hâli.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string VurguYazi
    {
        get
        {
            var (o, (zr, zg, zb), ort) = (0.22 * OrtuOrani, Renk(Zemin) ?? default, AcikMi ? 0 : 255);
            var dugme = Hex(K(zr), K(zg), K(zb));
            var (r, g, b) = Renk(Vurgu) ?? default;
            var (hr, hg, hb) = Renk(Metin) ?? default;
            for (var i = 0.0; i < 1; i += 0.05)
                if (Hex(Ara(r, hr, i), Ara(g, hg, i), Ara(b, hb, i)) is var renk && Karsitlik(renk, dugme) >= 4.5) return renk;
            return Metin;
            int K(byte k) => (int)(k * (1 - o) + ort * o);
            static int Ara(byte x, byte y, double i) => (int)(x + (y - x) * i);
        }
    }

    /// <summary>Vurgu rengiyle dolu yüzeyin üstündeki yazının rengi.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string VurguUstu => Karsitlik("#FFFFFF", Vurgu) >= Karsitlik("#0A1F2E", Vurgu) ? "#FFFFFF" : "#0A1F2E";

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
        (4, 23) => (Dil.C("23 Nisan"), "#FF5A5F"),
        (5, 19) => (Dil.C("19 Mayıs"), "#FF5A5F"),
        (8, 30) => (Dil.C("30 Ağustos"), "#FF5A5F"),
        (10, 29) => (Dil.C("29 Ekim"), "#FF5A5F"),
        (12, >= 30) or (1, 1) => (Dil.C("Yılbaşı"), "#FFD166"),
        (2, 14) => (Dil.C("Sevgililer Günü"), "#FF6B9A"),
        (3, 8) => (Dil.C("Dünya Kadınlar Günü"), "#B58CFF"),
        (3, 21) => (Dil.C("Nevruz"), "#7BD88F"),
        (5, 1) => (Dil.C("1 Mayıs"), "#FF5A5F"),
        (6, 5) => (Dil.C("Dünya Çevre Günü"), "#7BD88F"),
        (11, 10) => (Dil.C("10 Kasım"), "#B9C2C9"),
        (11, 24) => (Dil.C("Öğretmenler Günü"), "#FFB84D"),
        _ when DiniBayram(g) is { } b => (b, "#5EEAD4"),
        (12 or 1 or 2, _) => (Dil.C("Kış"), "#9BD8FF"),
        (3 or 4 or 5, _) => (Dil.C("İlkbahar"), "#FF9EC4"),
        (6 or 7 or 8, _) => (Dil.C("Yaz"), "#FFD447"),
        _ => (Dil.C("Sonbahar"), "#FF9A4D"),
    };

    /// <summary>Ramazan ve Kurban Bayramı günleri. Hesapla bulunur, resmî takvimden bir gün oynayabilir; yalnızca renk için kullanılır.</summary>
    private static string? DiniBayram(DateOnly g)
    {
        var t = new UmAlQuraCalendar();
        var z = g.ToDateTime(new TimeOnly(12, 0));
        if (z < t.MinSupportedDateTime || z > t.MaxSupportedDateTime) return null;
        return (t.GetMonth(z), t.GetDayOfMonth(z)) switch { (10, <= 3) => Dil.C("Ramazan Bayramı"), (12, >= 10 and <= 13) => Dil.C("Kurban Bayramı"), _ => null };
    }

    /// <summary>Gün mevsimden ayrı bir ad taşıyorsa o ad. Yılbaşı rengi 30 Aralık'ta başlar ama günün kendisi 1 Ocak'tır.</summary>
    public static string? OzelGun(DateOnly g) => g.Month == 12 ? null : Mevsim(g).Ad is var ad && ad != Mevsim(new DateOnly(g.Year, g.Month is 12 or 1 or 2 ? 1 : g.Month is <= 5 ? 4 : g.Month is <= 8 ? 7 : 10, 15)).Ad ? ad : null;

    /// <summary>Güneşin gölgesi: sabah sola, akşam sağa uzar. Kaydırma -1 ile 1, uzama 1 ile 1.8 arası. Gece gölge kısadır.</summary>
    public static (double Kaydir, double Uza) Golge(double saat)
    {
        if (saat is < 6 or > 20) return (0, 1);
        var k = (saat - 13) / 7;
        return (k, 1 + 0.8 * k * k);
    }
}
