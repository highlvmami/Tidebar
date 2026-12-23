using System.Windows;
using System.Windows.Controls;
using Tidebar.App.Ortam;
using Tidebar.App.Yan;
using Tidebar.Core;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Otomasyon;

/// <summary>Profilleri ve kuralları düzenler.</summary>
internal sealed class KuralPenceresi : AracPenceresi
{
    private static readonly (Tetik Tur, string Ad, string Ipucu)[] Tetikler =
    [
        (Tetik.Saat, Dil.C("Saat gelince"), Dil.C("09:00 veya pzt,sal 09:00")), (Tetik.Wifi, Dil.C("Wi-Fi'ye bağlanınca"), Dil.C("Ağın adı")), (Tetik.Kulaklik, Dil.C("Kulaklık takılınca"), Dil.C("Boş bırak veya aygıtın adı")),
        (Tetik.Uygulama, Dil.C("Uygulama açılınca"), "spotify.exe"), (Tetik.Sarj, Dil.C("Şarj değişince"), Dil.C("takılınca veya çıkınca")), (Tetik.Pil, Dil.C("Pil azalınca"), "20"),
    ];
    private readonly Baglam _b;
    private readonly List<(string Kimlik, string Ad)> _secenekler;

    public KuralPenceresi(Baglam b) : base(Dil.C("Tidebar kuralları ve profilleri"), 620, 680)
    {
        _b = b;
        _secenekler = [.. TemelSecenekler(b)];
        Yaz();
    }

    private static IEnumerable<(string, string)> TemelSecenekler(Baglam b)
    {
        foreach (var k in b.Komutlar.Where(k => !k.Kimlik.StartsWith("modul:") && !k.Kimlik.StartsWith("duzen-") && k.Kimlik is not ("kurallar" or "arama"))) yield return (k.Kimlik, k.Ad);
        foreach (var n in (int[])[0, 25, 50, 75, 100]) yield return ($"ses:{n}", Dil.B($"Sesi %{n} yap"));
        foreach (var n in (int[])[20, 40, 60, 80, 100]) yield return ($"parlaklik:{n}", Dil.B($"Parlaklığı %{n} yap"));
        foreach (var t in b.Moduller?.Tanimlar ?? []) { yield return ("ac:" + t.Kimlik, Dil.B($"Aç: {t.Ad}")); yield return ("kapat:" + t.Kimlik, Dil.B($"Kapat: {t.Ad}")); }
    }

    private string Ad(string kimlik) => _secenekler.FirstOrDefault(s => s.Kimlik == kimlik).Ad ?? kimlik;

    private void Yaz()
    {
        Liste.Children.Clear();
        Liste.Children.Add(Yazi(Dil.C("Kurallar"), 20, kalin: true));
        Liste.Children.Add(Uzun(Dil.C("Seçtiğin olay olunca komutlar bir kez çalışır. Kurallar modülü açık olmalı."), soluk: true));
        foreach (var k in _b.Yan.Veri.Kurallar.ToList())
        {
            var t = Tetikler.First(x => x.Tur == k.Tetik);
            Liste.Children.Add(Kart(Satir(k.Ad, $"{t.Ad} {k.Deger}: {string.Join(", ", k.Komutlar.Select(Ad))}", null, null,
                Dugme(k.Acik ? Dil.C("Açık") : Dil.C("Kapalı"), () => { _b.Yan.Degistir(v => v.Kurallar[v.Kurallar.IndexOf(k)] = k with { Acik = !k.Acik }); Yaz(); }),
                Simge("\uE74D", Dil.B($"Kuralı sil: {k.Ad}"), () => { _b.Yan.Degistir(v => v.Kurallar.Remove(k)); Yaz(); }))));
        }
        KuralFormu();
        Liste.Children.Add(Yazi(Dil.C("Profiller"), 20, kalin: true));
        Liste.Children.Add(Uzun(Dil.C("Bir profil birkaç komutu birden çalıştırır. Arama kutusuna \"ders modunu aç\" yazabilir veya kurala bağlayabilirsin."), soluk: true));
        foreach (var p in _b.Yan.Veri.Profiller.ToList())
            Liste.Children.Add(Kart(Satir(p.Ad, string.Join(", ", p.Komutlar.Select(Ad)), null, null,
                Dugme(Dil.C("Çalıştır"), () => _b.KomutCalistir("profil:" + p.Ad)), Simge("\uE74D", Dil.B($"Profili sil: {p.Ad}"), () => { _b.Yan.Degistir(v => v.Profiller.Remove(p)); Yaz(); }))));
        ProfilFormu();
    }

    private void KuralFormu()
    {
        var ad = Kutu(Dil.C("Kuralın adı"));
        var deger = Kutu(Dil.C("Olayın değeri"));
        var ipucu = Uzun(Tetikler[0].Ipucu, 12, soluk: true);
        var tetik = Secim(Tetikler.Select(t => t.Ad), Dil.C("Olay"));
        tetik.SelectionChanged += (_, _) => ipucu.Text = Tetikler[tetik.SelectedIndex].Ipucu;
        var (komutlar, secilen) = KomutSecici();
        var hata = Hata();
        Liste.Children.Add(Kart(Dikey(Yazi(Dil.C("Yeni kural"), 13, kalin: true), Ipuclu(ad, Dil.C("Adı, örnek: Sabah")), tetik, deger, ipucu, komutlar, hata, Dugme(Dil.C("Kuralı ekle"), () =>
        {
            var t = Tetikler[tetik.SelectedIndex].Tur;
            hata.Text = ad.Text.Trim().Length == 0 ? Dil.C("Kurala bir ad ver.") : KuralMotoru.Hata(t, deger.Text) ?? (secilen.Count == 0 ? Dil.C("En az bir komut ekle.") : "");
            if (hata.Text.Length > 0) return;
            _b.Yan.Degistir(v => v.Kurallar.Add(new Kural(ad.Text.Trim(), t, deger.Text.Trim(), [.. secilen])));
            Yaz();
        }))));
    }

    private void ProfilFormu()
    {
        var ad = Kutu(Dil.C("Profilin adı"));
        var (komutlar, secilen) = KomutSecici();
        var hata = Hata();
        Liste.Children.Add(Kart(Dikey(Yazi(Dil.C("Yeni profil"), 13, kalin: true), Ipuclu(ad, Dil.C("Adı, örnek: Ders")), komutlar, hata, Dugme(Dil.C("Profili ekle"), () =>
        {
            hata.Text = ad.Text.Trim().Length == 0 ? Dil.C("Profile bir ad ver.") : secilen.Count == 0 ? Dil.C("En az bir komut ekle.") : "";
            if (hata.Text.Length > 0) return;
            // Profil başka bir profili çağırırsa sonsuz döngü olabilir.
            _b.Yan.Degistir(v => { v.Profiller.RemoveAll(p => p.Ad == ad.Text.Trim()); v.Profiller.Add(new Profil(ad.Text.Trim(), [.. secilen.Where(k => !k.StartsWith("profil:"))])); });
            _secenekler.Insert(0, ("profil:" + ad.Text.Trim(), Dil.B($"Profil: {ad.Text.Trim()}")));
            Yaz();
        }))));
    }

    private static TextBlock Hata() { var h = Uzun(""); h.SetResourceReference(TextBlock.ForegroundProperty, "Uyari"); return h; }

    private (UIElement, List<string>) KomutSecici()
    {
        var secilen = new List<string>();
        var yazi = Uzun(Dil.C("Komut seçilmedi"), 12, soluk: true);
        var sec = Secim(_secenekler.Select(s => s.Ad), Dil.C("Komut"), 380);
        var ekle = Dugme(Dil.C("Komutu ekle"), () => { if (sec.SelectedIndex < 0) return; secilen.Add(_secenekler[sec.SelectedIndex].Kimlik); yazi.Text = string.Join(", ", secilen.Select(Ad)); });
        return (Dikey(Sarmal(sec, ekle), yazi), secilen);
    }
}
