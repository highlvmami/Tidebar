using System.Globalization;

namespace Tidebar.Core;

/// <summary>Genel kısayol. Değerler Windows'un kendi kodlarıdır; ayarda "Win+Alt+A" biçiminde saklanır.</summary>
public readonly record struct Kisayol(uint Degistirici, uint Tus)
{
    public const uint Alt = 1, Ctrl = 2, Shift = 4, Win = 8, Bosluk = 0x20;
    private const uint F1 = 0x70, F24 = 0x87;

    public static readonly IReadOnlyDictionary<string, Kisayol> Varsayilanlar = new Dictionary<string, Kisayol>
    {
        ["baslat"] = new(Win | Alt, Bosluk), ["arama"] = new(Win | Alt, 'A'), ["harfler"] = new(Win | Alt, 'F'), ["panik"] = new(Win | Alt, 'X'),
        ["pencereler"] = new(Win | Alt, 'W'), ["hizli-not"] = new(Win | Alt, 'N'), ["cember"] = new(Win | Alt, 'Q'),
    };

    /// <summary>Ayardaki kısayol; yazılmamışsa veya bozuksa varsayılanı.</summary>
    public static Kisayol Al(IReadOnlyDictionary<string, string> ayar, string kimlik) =>
        ayar.TryGetValue(kimlik, out var s) && Oku(s) is { Hatasi: null } k ? k : Varsayilanlar[kimlik];

    public static Kisayol? Oku(string s)
    {
        uint d = 0;
        var p = s.Split('+', StringSplitOptions.TrimEntries);
        foreach (var x in p[..^1])
        {
            uint? b = x switch { "Win" => Win, "Ctrl" => Ctrl, "Alt" => Alt, "Shift" => Shift, _ => null };
            if (b is null) return null;
            d |= b.Value;
        }
        var t = p[^1];
        uint? tus = t is "Space" ? Bosluk : t is [>= 'A' and <= 'Z' or >= '0' and <= '9'] ? t[0]
            : t.StartsWith('F') && uint.TryParse(t.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out var n) && n is >= 1 and <= 24 ? F1 + n - 1 : null;
        return tus is { } v ? new(d, v) : null;
    }

    public override string ToString() => Yaz("Win", "Space");
    /// <summary>Ekranda görünen adı.</summary>
    public string Gorunen => Yaz("Windows", Dil.C("Boşluk"));

    private string Yaz(string win, string bosluk)
    {
        var l = new List<string>();
        foreach (var (b, ad) in ((uint, string)[])[(Win, win), (Ctrl, "Ctrl"), (Alt, "Alt"), (Shift, "Shift")]) if ((Degistirici & b) != 0) l.Add(ad);
        l.Add(Tus == Bosluk ? bosluk : Tus is >= F1 and <= F24 ? $"F{Tus - F1 + 1}" : ((char)Tus).ToString());
        return string.Join('+', l);
    }

    /// <summary>Kısayol alınamayacaksa nedeni, alınabilirse null.</summary>
    public string? Hatasi
    {
        get
        {
            var harf = Tus is >= 'A' and <= 'Z' or >= '0' and <= '9';
            if (!harf && Tus != Bosluk && Tus is < F1 or > F24) return Dil.C("Harf, rakam, boşluk veya F tuşu seç.");
            if (System.Numerics.BitOperations.PopCount(Degistirici) < 2 || (Degistirici & (Win | Alt)) == 0) return Dil.C("Windows veya Alt ile birlikte en az iki yardımcı tuş kullan.");
            if (Degistirici == (Ctrl | Alt | Shift) && (Tus == 'Q' || Tus is >= '1' and <= '9')) return Dil.C("Bu kısayolu Tidebar başka bir iş için kullanıyor.");
            // Türkçe klavyede AltGr, Ctrl+Alt demektir: @ ve € yazılamaz olurdu.
            if (Degistirici == (Ctrl | Alt)) return Dil.C("Ctrl+Alt, Türkçe klavyede AltGr yerine geçer. Yanına Shift veya Windows ekle.");
            return null;
        }
    }
}
