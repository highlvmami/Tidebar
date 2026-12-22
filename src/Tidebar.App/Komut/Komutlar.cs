using Tidebar.App.DockAlani;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Native;

namespace Tidebar.App.Komut;

/// <param name="Aramada">Yalnızca aranınca görünür, boş listede yer kaplamaz.</param>
internal sealed record Komut(string Kimlik, string Ad, string Simge, Action Yap, bool Aramada = false);

/// <summary>Her zaman var olan komutlar. Modülü kapalı olanlar listeye girmez.</summary>
internal static class TemelKomutlar
{
    public static IEnumerable<Komut> Liste(Baglam b)
    {
        static Ekran Ana() => Ekran.Hepsi().First(e => e.Ana);
        yield return new("ayarlar", "Tidebar ayarları", "\uE713", b.AyarlariAc);
        if (b.SolPanel is { } sol) yield return new("sol-panel", "Sol paneli aç", "\uE8A0", () => sol(null));
        if (b.SagPanel is { } sag) yield return new("sag-panel", "Sağ paneli aç", "\uE8A0", () => sag(null));
        if (b.BaslatMenusu is { } baslat) yield return new("baslat", "Başlat menüsü", "\uE8FC", () => baslat(Ana()));
        if (b.HizliAyarlar is { } hizli) yield return new("hizli-ayarlar", "Hızlı ayarlar", "\uE9E9", () => hizli(Ana()));
        if (b.YapiskanEkle is { } not) yield return new("not", "Yapışkan not ekle", "\uE70B", not);
        yield return new("masaustu", "Masaüstünü göster", "\uE7C4", () => Kabuk.WindowsTusu('D'));
        yield return new("gorevler", "Açık pencereleri göster", "\uE7C4", () => Kabuk.WindowsTusu('\t'));
        yield return new("kilitle", "Bilgisayarı kilitle", "\uE72E", () => Guc.Kilitle());
        if (b.Bayrak("ekran-goruntu")) yield return new("goruntu", "Ekran görüntüsü al", "\uE722", () => _ = b.EkranAraclari.Goruntu());
        if (b.Bayrak("ekran-kayit")) yield return new("kayit", b.EkranAraclari.Kaydediyor ? "Ekran kaydını durdur" : "Ekranı kaydet", "\uE714", () => { if (b.EkranAraclari.Kaydediyor) b.EkranAraclari.Dur(); else _ = b.EkranAraclari.Kayit(); });
        if (b.Bayrak("ekran-renk")) yield return new("renk", "Ekrandan renk seç", "\uEF3C", () => _ = b.EkranAraclari.Renk());
        if (b.Bayrak("ekran-ocr")) yield return new("ocr", "Ekrandaki yazıyı kopyala", "\uE8D2", () => _ = b.EkranAraclari.Oku());
        yield return new("tema-studyosu", "Tema stüdyosu", "\uE790", () => TemaStudyosu.Goster(b));
        foreach (var t in Tema.Hazir.Concat(b.Ayarlar.Simdiki.OzelTemalar))
            yield return new("tema:" + t.Ad, $"Tema: {t.Ad}", "\uE790", () => b.Ayarlar.Degistir(a => a.Tema = t.Ad), Aramada: true);
        foreach (var a in b.Yan.Veri.Alanlar.Where(a => a.Uygulamalar.Count > 0))
            yield return new("alan:" + a.Ad, $"Çalışma alanı: {a.Ad}", "\uE7C4", () => { foreach (var u in a.Uygulamalar) DockEkleri.Ac(u.Yol, u.Arguman); }, Aramada: true);
        if (b.Moduller is not { } m) yield break;
        foreach (var t in m.Tanimlar)
            yield return new("modul:" + t.Kimlik, $"{(m.AcikMi(t) ? "Kapat" : "Aç")}: {t.Ad}", "\uE7E8", () => { m.AcKapat(t, !m.AcikMi(t)); b.AdadaGoster($"{t.Ad} {(m.AcikMi(t) ? "açıldı" : "kapandı")}"); }, Aramada: true);
    }
}
