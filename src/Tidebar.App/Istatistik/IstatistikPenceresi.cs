using System.Windows;
using System.Windows.Controls;
using System.Windows.Shapes;
using Tidebar.App.Ortam;
using Tidebar.App.Yan;
using Tidebar.Core;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Istatistik;

/// <summary>Ekran süresi, odak puanı, haftalık özet ve aylık karne.</summary>
internal sealed class IstatistikPenceresi : AracPenceresi
{
    private readonly Baglam _b;
    private int _sekme;

    public const int OdakSekmesi = 3;

    public IstatistikPenceresi(Baglam b, int sekme = 0) : base(Dil.C("Tidebar istatistik"), 560, 680) { (_b, _sekme) = (b, sekme); Yaz(); }

    private void Yaz()
    {
        Liste.Children.Clear();
        var bugun = DateOnly.FromDateTime(DateTime.Now);
        var v = _b.Sure.Veri;
        Liste.Children.Add(Sarmal([.. ((string[])[Dil.C("Bugün"), Dil.C("Bu hafta"), Dil.C("Aylık karne"), Dil.C("Odak")]).Select((a, i) => { var d = Dugme(a, () => { _sekme = i; Yaz(); }); if (i == _sekme) d.SetResourceReference(BorderBrushProperty, "Vurgu"); return d; })]));
        if (_sekme == OdakSekmesi) { Odak(bugun); return; }
        if (!_b.Bayrak("ekran-suresi")) Liste.Children.Add(Kart(Dikey(Uzun(Dil.C("Ekran süresi kapalı. Açarsan hangi uygulamada ne kadar kaldığın bu bilgisayarda sayılır, hiçbir yere gönderilmez."), 13), Dugme(Dil.C("Ekran süresini aç"), () => { _b.KomutCalistir("ac:ekran-suresi"); Yaz(); }))));
        var bas = _sekme switch { 0 => bugun, 1 => bugun.AddDays(-6), _ => new DateOnly(bugun.Year, bugun.Month, 1) };
        var gunler = v.Aralik(bas, bugun).ToList();
        var toplam = gunler.Sum(g => g.Toplam);
        var puan = toplam == 0 ? 0 : Math.Min(100, 100 * gunler.Sum(g => g.Odak) / toplam);
        if (_sekme == 2) Karne(bugun, gunler, toplam, puan);
        else
        {
            Liste.Children.Add(Yazi(Mesafe.Sure(toplam), 34, kalin: true));
            Liste.Children.Add(Uzun(Dil.B($"Odak puanı {puan}. Aynı uygulamada en az on dakika kaldığın sürenin payıdır. {gunler.Sum(g => g.Gecis)} kez uygulama değiştirdin."), soluk: true));
            if (_sekme == 1) Hafta(bugun, [.. Enumerable.Range(0, 7).Select(i => v.Gunler.GetValueOrDefault(bugun.AddDays(i - 6))?.Toplam ?? 0)]);
        }
        var yol = gunler.Sum(g => g.FareMetre);
        if (yol > 0 && _sekme != 2) Liste.Children.Add(Kart(Satir(Dil.B($"Fare {Mesafe.Yaz(yol)} yol gitti"), Mesafe.Anlat(yol), null)));
        var enCok = v.EnCok(bas, bugun, 8);
        if (enCok.Count > 0) Liste.Children.Add(Baslik(Dil.C("En çok kullanılanlar")));
        foreach (var (ad, sn) in enCok) Liste.Children.Add(Cubuk(ad, sn, enCok[0].Saniye));
        if (v.Gunler.Count > 0) Liste.Children.Add(Dugme(Dil.C("Bütün istatistikleri sil"), () =>
        {
            if (MessageBox.Show(this, Dil.C("Ekran süresi ve fare yolu kayıtlarının hepsi silinsin mi? Bu geri alınamaz."), "Tidebar", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
            _b.Sure.Degistir(x => x.Gunler.Clear());
            Yaz();
        }));
    }

    private static FrameworkElement Cubuk(string ad, int sn, int enCok)
    {
        var r = new Rectangle { Height = 6, RadiusX = 3, RadiusY = 3, HorizontalAlignment = HorizontalAlignment.Left, Width = Math.Max(4, 470.0 * sn / enCok) };
        r.SetResourceReference(Shape.FillProperty, "Vurgu");
        var sure = Yazi(Mesafe.Sure(sn), 12, soluk: true);
        DockPanel.SetDock(sure, Dock.Right);
        return new StackPanel { Margin = new Thickness(0, 4, 0, 6), Children = { new DockPanel { Margin = new Thickness(0, 0, 0, 4), Children = { sure, Yazi(ad) } }, r } };
    }

    /// <summary>Son yedi günün sütunları, saniye. Bugün sağdadır.</summary>
    private void Hafta(DateOnly bugun, IReadOnlyList<int> saniyeler)
    {
        var g = new Grid { Height = 150, Margin = new Thickness(0, 14, 0, 8) };
        var enCok = Math.Max(1, saniyeler.Max());
        foreach (var (sn, i) in saniyeler.Select((sn, i) => (sn, i)))
        {
            g.ColumnDefinitions.Add(new());
            var r = new Rectangle { Width = 34, Height = Math.Max(2, 100.0 * sn / enCok), RadiusX = 5, RadiusY = 5, ToolTip = Mesafe.Sure(sn) };
            r.SetResourceReference(Shape.FillProperty, "Vurgu");
            var (ust, alt) = (Yazi(sn < 60 ? "" : sn < 3600 ? Dil.B($"{sn / 60} dk") : Dil.B($"{sn / 3600.0:0.#} sa"), 11, soluk: true), Yazi(bugun.AddDays(i - 6).ToString("ddd"), 12));
            ust.HorizontalAlignment = alt.HorizontalAlignment = HorizontalAlignment.Center;
            var s = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Children = { ust, r, alt } };
            Grid.SetColumn(s, i);
            g.Children.Add(s);
        }
        Liste.Children.Add(g);
    }

    private void Odak(DateOnly bugun)
    {
        var l = _b.Odak.Veri.Kayitlar;
        if (!_b.Bayrak("odak-rapor")) Liste.Children.Add(Kart(Dikey(Uzun(Dil.C("Odak raporu kapalı. Açarsan pomodoro sürerken kullandığın uygulamalar bu bilgisayarda sayılır."), 13), Dugme(Dil.C("Odak raporunu aç"), () => { _b.KomutCalistir("ac:odak-rapor"); Yaz(); }))));
        if (l.Count == 0) { Liste.Children.Add(new Gorsel.Bos("\uE823", Dil.C("Adadaki sayaç sekmesinden bir pomodoro başlat. Bitince raporu burada görünür."))); return; }
        var hafta = _b.Odak.Veri.Hafta(bugun);
        Liste.Children.Add(Yazi(Mesafe.Sure(hafta.Sum() * 60), 34, kalin: true));
        Liste.Children.Add(Uzun(Dil.C("Son yedi günde odaklandığın süre."), soluk: true));
        Hafta(bugun, [.. hafta.Select(d => d * 60)]);
        Liste.Children.Add(Baslik(Dil.C("Son odaklar")));
        foreach (var k in Enumerable.Reverse(l).Take(12))
        {
            var enCok = string.Join(", ", k.Uygulamalar.OrderByDescending(u => u.Value).Take(3).Select(u => $"{u.Key} {Mesafe.Sure(u.Value)}"));
            var ek = k.Dagilan > 0 ? Dil.B($" Dikkat dağıtanlarda {Mesafe.Sure(k.Dagilan)}.") : "";
            var s = Satir($"{k.Bas:d MMMM HH:mm}, {Mesafe.Sure(k.Sure)}{(k.Tamam ? "" : Dil.C(", yarıda kaldı"))}", null, null, null, Yazi(k.Puan.ToString(), 20, kalin: true));
            s.ToolTip = Dil.C("Puan, dikkat dağıtan uygulamalarda geçmeyen sürenin yüzdesidir");
            Liste.Children.Add(Kart(Dikey(s, Uzun(Dil.B($"{enCok}. {k.Gecis} kez uygulama değiştirdin.{ek}"), 12, soluk: true))));
        }
        var d = _b.Ayarlar.Simdiki.DikkatDagitan;
        Liste.Children.Add(Uzun(d.Count == 0 ? Dil.C("Dikkatini dağıtan uygulamayı dock'ta sağ tıklayıp \"Odakta uyar\" ile seçebilirsin.") : Dil.B($"Odakta uyarılan: {string.Join(", ", d.Select(x => System.IO.Path.GetFileNameWithoutExtension(x)))}"), soluk: true));
        Liste.Children.Add(Dugme(Dil.C("Odak kayıtlarını sil"), () =>
        {
            if (MessageBox.Show(this, Dil.C("Bütün odak kayıtları silinsin mi? Bu geri alınamaz."), "Tidebar", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
            _b.Odak.Degistir(x => x.Kayitlar.Clear());
            Yaz();
        }));
    }

    private void Karne(DateOnly bugun, List<GunKaydi> gunler, int toplam, int puan)
    {
        Liste.Children.Add(Yazi(Dil.B($"{bugun:MMMM yyyy} karnesi"), 24, kalin: true));
        if (gunler.Count == 0) { Liste.Children.Add(new Gorsel.Bos("\uE9D9", Dil.C("Bu ay henüz kayıt yok. Bilgisayarı kullandıkça karne kendiliğinden dolar."))); return; }
        var ort = toplam / gunler.Count;
        var yol = gunler.Sum(g => g.FareMetre);
        // Notlar kesin ölçü değildir, biraz şaka içindir.
        (string Ders, int Not, string Yorum)[] satirlar =
        [
            (Dil.C("Odaklanma"), Math.Clamp(1 + puan / 18, 1, 5), Dil.B($"Puan {puan}")),
            (Dil.C("Ölçülü kullanım"), ort < 3 * 3600 ? 5 : ort < 5 * 3600 ? 4 : ort < 7 * 3600 ? 3 : ort < 10 * 3600 ? 2 : 1, Dil.B($"Günde ortalama {Mesafe.Sure(ort)}")),
            (Dil.C("Sabır"), gunler.Sum(g => g.Gecis) / Math.Max(1.0, toplam / 3600.0) is var h && h < 15 ? 5 : h < 30 ? 4 : h < 60 ? 3 : h < 100 ? 2 : 1, Dil.B($"Saatte {h:0} uygulama değişimi")),
            (Dil.C("Beden eğitimi"), yol > 30000 ? 5 : yol > 10000 ? 4 : yol > 3000 ? 3 : yol > 500 ? 2 : 1, Dil.B($"Fare {Mesafe.Yaz(yol)}. {Mesafe.Anlat(yol)}")),
        ];
        foreach (var s in satirlar) Liste.Children.Add(Kart(Satir(s.Ders, s.Yorum, null, null, Yazi(s.Not.ToString(), 24, kalin: true))));
        var not = satirlar.Average(s => s.Not);
        Liste.Children.Add(Uzun(Dil.B($"Ortalama {not:0.0}. ") + (not >= 4.5 ? Dil.C("Takdir belgesi aldın.") : not >= 3.5 ? Dil.C("Teşekkür belgesi aldın.") : not >= 2.5 ? Dil.C("Geçtin.") : Dil.C("Gelecek ay veli toplantısı var.")), 14));
    }
}
