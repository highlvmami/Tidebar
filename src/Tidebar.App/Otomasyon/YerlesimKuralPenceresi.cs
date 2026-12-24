using System.Windows;
using System.Windows.Controls;
using Tidebar.App.Ortam;
using Tidebar.App.Yan;
using Tidebar.Core;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Otomasyon;

/// <summary>Hangi saatte veya hangi uygulama açıkken hangi yerleşimin kurulacağını düzenler.</summary>
internal sealed class YerlesimKuralPenceresi : AracPenceresi
{
    private static readonly string[] Gunler = [Dil.C("Her gün"), Dil.C("Hafta içi"), Dil.C("Hafta sonu")];
    private readonly Baglam _b;

    public YerlesimKuralPenceresi(Baglam b) : base(Dil.C("Tidebar yerleşim kuralları"), 600, 640)
    {
        _b = b;
        Yaz();
    }

    private void Degistir(Action<List<YerlesimKurali>> i) { _b.Ayarlar.Degistir(a => i(a.YerlesimKurallari)); Yaz(); }

    private void Yaz()
    {
        Liste.Children.Clear();
        Liste.Children.Add(Yazi(Dil.C("Kendiliğinden değişen yerleşim"), 20, kalin: true));
        Liste.Children.Add(Uzun(Dil.C("Koşul başlayınca seçtiğin yerleşim kurulur, bitince eskisine dönülür. Arada yerleşimi elle değiştirirsen senin hâlin kalır. Uygulama kuralı saat kuralından önce gelir."), soluk: true));
        if (_b.Moduller?.Tanimlar.FirstOrDefault(t => t.Kimlik == "yerlesim-kural") is { } modul && !_b.Moduller.AcikMi(modul))
            Liste.Children.Add(Kart(Dikey(Uzun(Dil.C("Yerleşim kuralları kapalı, aşağıdakiler çalışmaz.")), Dugme(Dil.C("Kuralları aç"), () => { _b.Moduller.AcKapat(modul, true); Yaz(); }))));
        var yerlesimler = YerlesimIsleri.Secenekler(_b);
        var kurallar = _b.Ayarlar.Simdiki.YerlesimKurallari;
        for (var i = 0; i < kurallar.Count; i++)
        {
            var (n, k) = (i, kurallar[i]);
            var ad = yerlesimler.FirstOrDefault(y => y.Kimlik == k.Yerlesim).Ad ?? Dil.C("Silinmiş yerleşim");
            var kosul = k.Uygulama.Length > 0 ? Dil.B($"{k.Uygulama} açıkken") : $"{Gunler[(int)k.Gun]}, {k.Bas} - {k.Bit}";
            Liste.Children.Add(Kart(Satir(ad, kosul, null, null,
                Dugme(k.Acik ? Dil.C("Açık") : Dil.C("Kapalı"), () => Degistir(l => l[n] = k with { Acik = !k.Acik })),
                Simge("\uE74D", Dil.B($"Kuralı sil: {ad}"), () => Degistir(l => l.RemoveAt(n))))));
        }
        Form(yerlesimler);
    }

    private void Form(IReadOnlyList<(string Kimlik, string Ad)> yerlesimler)
    {
        var yerlesim = Secim(yerlesimler.Select(y => y.Ad), Dil.C("Yerleşim"));
        var tur = Secim([Dil.C("Saat aralığında"), Dil.C("Uygulama açıkken")], Dil.C("Ne zaman"));
        var bas = Kutu(Dil.C("Başlangıç saati"));
        var bit = Kutu(Dil.C("Bitiş saati"));
        (bas.Width, bit.Width) = (90, 90);
        var gun = Secim(Gunler, Dil.C("Günler"), 130);
        var saat = Sarmal(Ipuclu(bas, "09:00"), Ipuclu(bit, "17:00"), gun);
        foreach (FrameworkElement x in saat.Children) (x.Margin, x.VerticalAlignment) = (new Thickness(0, 0, 8, 6), VerticalAlignment.Center);

        // Açık pencerelerden seçmek program adını bilmeyi gerektirmez.
        var acik = Masaustu.IzgaraModulu.Pencereler(_b).Select(p => YerlesimKurali.ProgramAdi(p.Yol)).Where(p => p.Length > 0 && !p.Contains('!')).Distinct().Order().ToList();
        var program = Kutu(Dil.C("Program adı"));
        var secici = Secim([Dil.C("Açık olanlardan seç"), .. acik], Dil.C("Açık uygulamalar"));
        secici.SelectionChanged += (_, _) => { if (secici.SelectedIndex > 0) program.Text = acik[secici.SelectedIndex - 1]; };
        var uygulama = Dikey(secici, Ipuclu(program, "code.exe"));
        uygulama.Visibility = Visibility.Collapsed;
        tur.SelectionChanged += (_, _) => (saat.Visibility, uygulama.Visibility) = tur.SelectedIndex == 0 ? (Visibility.Visible, Visibility.Collapsed) : (Visibility.Collapsed, Visibility.Visible);

        var hata = Uzun("");
        hata.SetResourceReference(TextBlock.ForegroundProperty, "Uyari");
        Liste.Children.Add(Kart(Dikey(Yazi(Dil.C("Yeni kural"), 13, kalin: true), yerlesim, tur, saat, uygulama, hata, Dugme(Dil.C("Kuralı ekle"), () =>
        {
            var y = yerlesimler[Math.Max(0, yerlesim.SelectedIndex)].Kimlik;
            if (tur.SelectedIndex == 1)
            {
                var p = YerlesimKurali.ProgramAdi(program.Text);
                if (p.Length == 0) { hata.Text = Dil.C("Bir uygulama seç veya program adını yaz."); return; }
                Degistir(l => l.Add(new(y, p)));
                return;
            }
            if (YerlesimKurali.Saat(bas.Text) is not { } b || YerlesimKurali.Saat(bit.Text) is not { } s) { hata.Text = Dil.C("Saatleri 09:00 biçiminde yaz."); return; }
            if (b == s) { hata.Text = Dil.C("Başlangıç ve bitiş aynı olamaz."); return; }
            Degistir(l => l.Add(new(y, "", $"{b:HH\\:mm}", $"{s:HH\\:mm}", (YerlesimGunu)Math.Max(0, gun.SelectedIndex))));
        }))));
    }
}
