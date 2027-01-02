namespace Tidebar.Core.Modul;

/// <summary>Modülün ayar penceresinde hangi bölümde durduğu ve kartındaki simgesi.</summary>
public static class ModulGruplari
{
    private static readonly Dictionary<string, string[]> s_gruplar = new()
    {
        ["genel"] = ["gorev-cubugu", "kurulum", "telefon", "telefon-", "dusuk-kaynak", "bellek-diyeti", "hizli-ayarlar", "yerlesim-kural"],
        ["gorunum"] = ["cam-okunur", "isik-donus", "renk-koru", "bekleme", "masaustu-", "ritim", "odak-gorunum", "imlec-", "gorsel-", "tema-"],
        ["ada"] = ["ada", "ada-", "ajanda", "acilis", "esitleme", "ozel-gun", "kopya", "kulaklik", "hizli-not", "baglanti", "bellek", "kasma", "canli", "ceviri", "dalga", "hava", "hesap", "ozet", "ders-zili", "indirme", "kamera", "klavye", "kullanim", "mikrofon", "muzik", "muzik-sabit", "kutu-", "oneri", "pano", "pil-", "qr", "raf", "sistem", "sayac", "takvim", "usb", "mola"],
        ["dock"] = ["dock", "dock-"],
        ["panel"] = ["sag-", "sol-", "yapay-zeka", "pano-ai"],
        ["baslat"] = ["arama", "arama-", "baslat", "harfler"],
        ["pencere"] = ["pencere-", "kose", "masaustu-dugmesi", "arac-menusu", "sag-ust-menu", "cember", "odak", "odak-"],
        ["ekran"] = ["ekran-", "gorunmez", "panik", "baglantilar", "sunucular", "pano-parola", "oyun-modu", "istatistik"],
        ["eglence"] = ["sesler", "ses-", "yercekimi", "konami", "kusme", "ruh", "rozetler", "oyunlar", "fare-yolu"],
    };

    /// <summary>Tam ad ön ekten, uzun ön ek kısadan önce gelir. Bilinmeyen modül "gelismis" bölümündedir.</summary>
    public static string Bul(string kimlik) =>
        s_gruplar.SelectMany(g => g.Value, (g, k) => (g.Key, Kural: k))
            .Where(x => x.Kural[^1] == '-' ? kimlik.StartsWith(x.Kural, StringComparison.Ordinal) : x.Kural == kimlik)
            .OrderByDescending(x => x.Kural[^1] != '-').ThenByDescending(x => x.Kural.Length)
            .Select(x => x.Key).FirstOrDefault() ?? "gelismis";
}
