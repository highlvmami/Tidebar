using Tidebar.App.Ortam;
using Tidebar.App.Sekmeler;
using Tidebar.App.Yan;
using Tidebar.Core;

namespace Tidebar.App.Ada;

/// <summary>Adanın her zaman duran sekmeleri ve modüllerin eklediği sekmeler.</summary>
internal static class TemelSekmeler
{
    public static IReadOnlyList<AdaSekmesi> Olustur(Baglam baglam)
    {
        var hepsi = Hepsi(baglam);
        var gorunen = hepsi.Where(s => !baglam.Ayarlar.Simdiki.AdaGizli.Contains(s.Kimlik)).ToList();
        // Ada sekmesiz kurulamaz; hepsi kapatılınca saat kalır.
        return gorunen.Count > 0 ? gorunen : [hepsi.First(s => s.Kimlik == "saat")];
    }

    private static IReadOnlyList<AdaSekmesi> Hepsi(Baglam baglam) =>
    [
        // Özet açıksa ada onunla açılır.
        .. baglam.Sekmeler.Where(s => s.Kimlik == "ozet"),
        new("saat", Dil.C("Saat"), "\uE823", () => new AltSekmeler(baglam, "saat",
            new("saat", Dil.C("Saat"), () => new SaatIcerigi(baglam)), new("dunya", Dil.C("Dünya saatleri"), () => new DunyaIcerik(baglam)))),
        .. baglam.Sekmeler.Where(s => s.Kimlik != "ozet"),
        // Notların yeri yan paneldir. Panel kapalıysa yapılacaklar ulaşılmaz kalmasın.
        .. baglam.NotlarPanelde ? Array.Empty<AdaSekmesi>() : [new("notlar", Dil.C("Notlar"), "\uE70B", () => new AltSekmeler(baglam, "notlar", YanSekmeler.NotBolumleri(baglam)))],
    ];
}
