namespace Tidebar.Core;

/// <summary>Adadaki sekmelerin grupları. Bilinmeyen sekme (eklenti gibi) araçlardadır.</summary>
public static class SekmeGruplari
{
    public sealed record Grup(string Kimlik, string Ad, string Simge, string[] Sekmeler);

    public static readonly IReadOnlyList<Grup> Hepsi =
    [
        new("gunluk", Dil.C("Günlük"), "\uE80F", ["ozet", "saat", "notlar", "takvim", "hava", "kacirdim"]),
        new("medya", Dil.C("Müzik ve ses"), "\uE8D6", ["muzik", "ses", "kamera"]),
        new("zaman", Dil.C("Zaman"), "\uE916", ["sayac", "dunya"]),
        new("arac", Dil.C("Araçlar"), "\uE945", ["pano", "raf", "ceviri", "hesap", "qr", "telefon", "oyunlar"]),
        new("sistem", Dil.C("Sistem"), "\uE9D9", ["sistem", "pil", "usb", "hizli", "hakkinda"]),
    ];

    public static Grup Bul(string sekme) => Hepsi.FirstOrDefault(g => g.Sekmeler.Contains(sekme)) ?? Hepsi[3];
}
