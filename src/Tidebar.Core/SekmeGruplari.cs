namespace Tidebar.Core;

/// <summary>Adadaki sekmelerin grupları. Bilinmeyen sekme (eklenti gibi) araçlardadır.</summary>
public static class SekmeGruplari
{
    public sealed record Grup(string Kimlik, string Ad, string Simge, string[] Sekmeler);

    public static readonly IReadOnlyList<Grup> Hepsi =
    [
        new("gunluk", Dil.C("Günlük"), "\uE80F", ["ozet", "muzik", "saat", "takvim", "notlar", "hava", "sayac"]),
        new("arac", Dil.C("Araçlar"), "\uE945", ["pano", "raf", "ceviri", "hesap", "qr", "telefon", "kamera", "oyunlar"]),
        new("sistem", Dil.C("Bilgisayar"), "\uE9D9", ["sistem", "usb", "kacirdim"]),
    ];

    public static Grup Bul(string sekme) => Hepsi.FirstOrDefault(g => g.Sekmeler.Contains(sekme)) ?? Hepsi[1];
}
