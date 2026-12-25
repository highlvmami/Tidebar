using System.Windows;
using System.Windows.Media;
using Tidebar.App.BaslatMenusu;
using Tidebar.App.DockAlani;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Core.Arama;
using Tidebar.Native;

namespace Tidebar.App.Komut;

/// <param name="Anahtar">Sık seçileni öne almak için; null ise sayılmaz.</param>
/// <param name="Yol">Önizlenecek dosya.</param>
/// <param name="Im">İkon yerine yazılacak emoji.</param>
internal sealed record AramaSonucu(string Ad, string? Alt, string? Simge, ImageSource? Ikon, Action Yap, string? Anahtar = null, string? Yol = null, string? Im = null, Uygulama? Program = null);

/// <summary>Uygulama, dosya, komut, hesap, döviz ve web aramasının tek yeri. Başlat menüsü ve arama kutusu aynı sonuçları gösterir.</summary>
internal sealed class AramaMotoru(Baglam baglam)
{
    private readonly Baglam _baglam = baglam;
    private readonly DosyaArama _dosyalar = new(() => [.. baglam.Yan.Veri.FavoriKlasorler, .. baglam.Yan.Veri.ProjeKokleri]);
    private readonly AramaGecmisi _gecmis = new(Yollar.Varsayilan.AramaGecmisi);

    /// <summary>Yeni bir arama başlıyor: dosya listesi ve açık pencereler tazelenir.</summary>
    public void Hazirla(Action dosyalarGeldi)
    {
        _pencereler = null;
        _dosyalar.Yenile(dosyalarGeldi);
    }

    public void Bosalt() => _dosyalar.Bosalt();
    public void Unut() => _gecmis.Unut();

    /// <param name="yenile">Kurlar gibi sonradan gelen bilgi hazır olunca çağrılır.</param>
    public IReadOnlyList<AramaSonucu> Ara(string m, Action yenile)
    {
        var s = new List<AramaSonucu>();
        if (m.Length == 0) s.AddRange(Sirala(_baglam.Komutlar.Where(k => !k.Aramada).Select(Cevir)));
        else if (EmojiListesi.Ara(m, 60) is { } imler) s.AddRange(imler.Select(e => new AramaSonucu(e.Ad, Dil.C("Kopyala"), null, null, () => Kopyala(e.Yazi, Dil.B($"{e.Yazi} kopyalandı")), "im:" + e.Yazi, Im: e.Yazi)));
        else
        {
            if (Hesap.Coz(m) is { } h && h != m) s.Add(new(h, Dil.C("Kopyalamak için Enter"), "\uE8EF", null, () => Kopyala(h)));
            if (DovizHesabi.Coz(m) is { } dv) s.Add(DovizSatiri(dv, yenile));
            if (Surpriz.Bul(m) is { } sz) s.Add(new(sz, null, "\uEC32", null, () => { _baglam.AdadaGoster(sz); _baglam.OlayBildir("surpriz"); }));
            if (WebKisayolu.Coz(m) is { } w) s.Add(new(w.Ad, Dil.C("Tarayıcıda ara"), "\uE774", null, () => DockEkleri.Ac(w.Adres)));
            foreach (var k in _baglam.Ayarlar.Simdiki.KendiKomutlari) if (k.Coz(m) is { } kk) s.Add(new(kk.Ad, Dil.C("Kendi komutun"), "\uE756", null, () => DockEkleri.Ac(kk.Hedef)));
            if (Zincir.Coz(m, Tekil) is { } z) s.Add(new(string.Join(Dil.C(", sonra "), z.Select(x => x.Ad)), Dil.B($"{z.Count} komut"), "\uE945", null, () => { foreach (var x in z) x.Yap(); }));
            if (DogalKomut.Coz(m, _baglam.Yan.Veri.Profiller.Select(p => p.Ad)) is { } d) s.Add(new(d.Ad, Dil.C("Komut"), "\uE945", null, () => _baglam.KomutCalistir(d.Kimlik)));
            // Hesap ve komut gibi kesin sonuçlar üstte kalır, gerisi alışkanlığa göre sıralanır.
            s.AddRange(Sirala(
            [
                .. UygulamaArama.Ara(_baglam.Ayarlar.Simdiki.KendiKomutlari, m, k => k.Ad).Take(4).Select(Cevir2),
                .. UygulamaArama.Ara(_baglam.Uygulamalar.Uygulamalar, m, u => u.Ad).Take(5).Select(Uygulama),
                .. UygulamaArama.Ara(Pencereler, m, p => p.Baslik).Take(4).Select(p => new AramaSonucu(p.Baslik, Dil.C("Açık pencere"), null, IkonDeposu.Al(p.Yol), () => AcikPencereler.OneGetir(p.Tutamac))),
                .. UygulamaArama.Ara(_baglam.Komutlar.ToList(), m, k => k.Ad).Take(6).Select(Cevir),
                .. WindowsAyarlari.Ara(m).Take(4).Select(w => new AramaSonucu(w.Ad, Dil.C("Windows ayarı"), "\uE713", null, () => DockEkleri.Ac("ms-settings:" + w.Adres), "ayar:" + w.Adres)),
                .. _dosyalar.Ara(m, 8).Select(d => new AramaSonucu(d.Ad, System.IO.Path.GetDirectoryName(d.Yol), null, IkonDeposu.Kucuk(d.Yol), () => DockEkleri.Ac(d.Yol), "dosya:" + d.Yol, d.Yol)),
            ]));
            s.Add(new(Dil.B($"\"{m}\" için bilgisayarda ara"), Dil.C("Dosya Gezgini"), "\uE721", null, () => UygulamaDeposu.Ac("search-ms:query=" + Uri.EscapeDataString(m))));
        }
        return s;
    }

    public void UygulamaSecildi(Uygulama u) { if (_baglam.Bayrak("arama-ogren")) _gecmis.Secildi("uyg:" + u.Yol, DateTime.Now); }

    /// <summary>Aramadan ve Başlat'tan en çok açılan uygulamalar, çoktan aza.</summary>
    public IEnumerable<Uygulama> SikUygulamalar(IEnumerable<Uygulama> l) =>
        _baglam.Bayrak("arama-ogren") ? _gecmis.Sirala(l.Where(u => _gecmis.Var("uyg:" + u.Yol)), u => "uyg:" + u.Yol, DateTime.Now) : [];

    public void Calistir(AramaSonucu s)
    {
        if (s.Anahtar is { } a && _baglam.Bayrak("arama-ogren")) _gecmis.Secildi(a, DateTime.Now);
        // Önce arama penceresi kapansın; komut başka bir pencereyi öne alabilir.
        Application.Current.Dispatcher.InvokeAsync(s.Yap, System.Windows.Threading.DispatcherPriority.Background);
    }

    private IReadOnlyList<AcikPencere>? _pencereler;
    private IReadOnlyList<AcikPencere> Pencereler => _pencereler ??= new AcikPencereler(() => Oyunlar.Liste(_baglam.Ayarlar.Simdiki.EkOyunlar), dinle: false).Listele();

    private IEnumerable<AramaSonucu> Sirala(IEnumerable<AramaSonucu> l) => _baglam.Bayrak("arama-ogren") ? _gecmis.Sirala(l, x => x.Anahtar, DateTime.Now) : l;

    private static AramaSonucu Cevir(Komut k) => new(k.Ad, null, k.Simge, null, k.Yap, "komut:" + k.Kimlik);
    private static AramaSonucu Cevir2(KendiKomutu k) => new(k.Ad, k.Hedef, "\uE756", null, () => DockEkleri.Ac(k.Hedef.Replace("{}", ""), k.Arguman), "kendi:" + k.Ad, KendiKomutu.Web(k.Hedef) ? null : k.Hedef);
    private static AramaSonucu Uygulama(Uygulama u) => new(u.Ad, Dil.C("Uygulama"), null, IkonDeposu.Al(u.Yol), () => UygulamaDeposu.Ac("explorer.exe", $"\"{u.Yol}\""), "uyg:" + u.Yol, Program: u);

    /// <summary>Zincirdeki tek parça: doğal komut, kendi komutun, Tidebar komutu veya uygulama.</summary>
    private AramaSonucu? Tekil(string m)
    {
        if (DogalKomut.Coz(m, _baglam.Yan.Veri.Profiller.Select(p => p.Ad)) is { } d) return new(d.Ad, null, null, null, () => _baglam.KomutCalistir(d.Kimlik));
        if (UygulamaArama.EnIyi(_baglam.Ayarlar.Simdiki.KendiKomutlari, m, k => k.Ad) is { } kk) return Cevir2(kk);
        if (UygulamaArama.EnIyi(_baglam.Komutlar.ToList(), m, k => k.Ad) is { } k) return Cevir(k);
        if (WebKisayolu.Coz(m) is { } w) return new(w.Ad, null, null, null, () => DockEkleri.Ac(w.Adres));
        return UygulamaArama.EnIyi(_baglam.Uygulamalar.Uygulamalar, m, u => u.Ad) is { } u ? Uygulama(u) : null;
    }

    private AramaSonucu DovizSatiri((double Miktar, string Kaynak, string Hedef) d, Action yenile)
    {
        if (DovizHizmeti.Kurlar is { } k && DovizHesabi.Cevir(d, k) is { } y) return new(y, Dil.C("Kopyalamak için Enter"), "\uE8EE", null, () => Kopyala(y));
        _ = Al();
        return new(Dil.C("Kurlar alınıyor..."), null, "\uE8EE", null, () => { });

        async Task Al() { if (await DovizHizmeti.Al() is not null) yenile(); }
    }

    private void Kopyala(string metin, string? haber = null)
    {
        try { Clipboard.SetText(metin); if (haber is not null) _baglam.AdadaGoster(haber); }
        catch (System.Runtime.InteropServices.COMException) { }
    }
}
