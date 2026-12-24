using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Threading;
using Tidebar.App.DockAlani;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.App.Yan;
using Tidebar.Core;
using Tidebar.Core.Modul;
using Tidebar.Native;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Moduller;

/// <summary>Bilgisayar açıldıktan iki dakika sonra, bir kez, Windows'la başlayan programların harcadığı işlemci ve diski ölçer.</summary>
internal sealed class AcilisModulu(Baglam baglam) : IModul
{
    private const int OlcumSn = 120, EnGecSn = 300;
    private readonly DispatcherTimer _tik = new();
    private Func<IEnumerable<Komut.Komut>>? _komutlar;

    public void Baslat()
    {
        _tik.Tick += Olc;
        baglam.KomutKaynaklari.Add(_komutlar = () => [new("acilis", Dil.C("Açılışı yavaşlatan programlar"), "\uE7E8", () => AracPenceresi.Goster(() => new AcilisPenceresi()))]);
        // Tidebar sonradan açıldıysa süreçlerin harcadığı, açılışın yükü değildir.
        if (BaslangicListesi.OturumBasi() is not { } bas || (DateTime.Now - bas).TotalSeconds is not (>= 0 and < EnGecSn) || AcilisPenceresi.Oku().Zaman > bas) return;
        _tik.Interval = TimeSpan.FromSeconds(Math.Max(5, OlcumSn - (DateTime.Now - bas).TotalSeconds));
        _tik.Start();
    }

    public void Durdur()
    {
        _tik.Stop();
        _tik.Tick -= Olc;
        baglam.KomutKaynaklari.Remove(_komutlar!);
    }

    private async void Olc(object? s, EventArgs e)
    {
        _tik.Stop();
        if (BaslangicListesi.OturumBasi() is not { } bas) return;
        // Kısayollar bu iş parçacığında çözülür, süreçler arka planda ölçülür.
        var programlar = BaslangicListesi.Al().Where(p => p.Acik).ToList();
        var olculer = await Task.Run(() => Hesapla(programlar));
        new Depo<AcilisVerisi>(Yollar.Varsayilan.AcilisOlcumu).Degistir(v => (v.Zaman, v.Saniye, v.Olculer) = (DateTime.Now, (int)(DateTime.Now - bas).TotalSeconds, olculer));
    }

    internal static List<AcilisOlcusu> Hesapla(IReadOnlyList<BaslangicProgrami> programlar)
    {
        var surecler = BaslangicListesi.Surecler();
        var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        var l = new List<AcilisOlcusu>();
        foreach (var p in programlar)
        {
            var (yol, acilan) = AcilisYuku.Coz(p.Komut);
            var benim = surecler.Where(x => AcilisYuku.Ait(yol, acilan, x.Yol, windows)).ToList();
            if (benim.Count > 0) l.Add(new(p.Kimlik, Math.Round(benim.Sum(x => x.IslemciSn), 2), Math.Round(benim.Sum(x => x.DiskMb), 1)));
        }
        return l;
    }
}

internal sealed class AcilisPenceresi : AracPenceresi
{
    public AcilisPenceresi() : base(Dil.C("Açılışı yavaşlatan programlar"), 640, 640) => Yaz();

    public static AcilisVerisi Oku() => new Depo<AcilisVerisi>(Yollar.Varsayilan.AcilisOlcumu).Veri;

    private void Yaz()
    {
        var v = Oku();
        Liste.Children.Clear();
        Liste.Children.Add(Yazi(Dil.C("Açılışı yavaşlatan programlar"), 18, kalin: true));
        Liste.Children.Add(Uzun(v.Zaman is { } z ? Dil.B($"Son ölçüm {z:d MMMM HH:mm}, oturum açıldıktan {v.Saniye} saniye sonra. Yük, programın o ana kadar harcadığı işlemci süresi ve disk trafiğidir.")
            : Dil.C("Henüz ölçüm yok. Tidebar Windows'la birlikte başlıyorsa bilgisayarı bir sonraki açışından iki dakika sonra bir kez ölçer."), soluk: true));
        var l = BaslangicListesi.Al().Select(p => (P: p, O: v.Olculer.Find(o => o.Kimlik == p.Kimlik))).OrderByDescending(x => x.P.Acik).ThenByDescending(x => AcilisYuku.Duzey(x.O))
            .ThenByDescending(x => x.O?.IslemciSn ?? 0).ThenBy(x => x.P.Ad, StringComparer.CurrentCultureIgnoreCase).ToList();
        foreach (var acik in (bool[])[true, false])
        {
            var b = l.Where(x => x.P.Acik == acik).ToList();
            if (b.Count == 0) continue;
            Liste.Children.Add(Baslik(acik ? Dil.C("Windows'la başlayanlar") : Dil.C("Kapalı olanlar")));
            Liste.Children.Add(Kart(Dikey([.. b.Select(x => SatirYap(x.P, x.O))])));
        }
        Liste.Children.Add(Uzun(Dil.C("Kapatmak programı silmez, yalnızca kendiliğinden başlamasını durdurur; buradan geri açabilirsin. Bütün kullanıcılar için kurulanlar yönetici izni ister, onları Görev Yöneticisi'nden kapatabilirsin."), soluk: true));
        Liste.Children.Add(Uzun(Dil.C("Microsoft Store uygulamaları bu listede yoktur."), soluk: true));
        Liste.Children.Add(Sarmal(Dugme(Dil.C("Windows başlangıç ayarlarını aç"), () => NotionPenceresi.Ac("ms-settings:startupapps"))));
    }

    private FrameworkElement SatirYap(BaslangicProgrami p, AcilisOlcusu? o)
    {
        var duzey = AcilisYuku.Duzey(p.Acik ? o : null);
        var etiket = new Border { Kose = 8, Padding = new Thickness(8, 3, 8, 3), Margin = new Thickness(8, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center, Background = Palet.OrtuFircasi(26) };
        var yazi = Yazi(duzey switch { AcilisDuzeyi.Yuksek => Dil.C("Yüksek"), AcilisDuzeyi.Orta => Dil.C("Orta"), AcilisDuzeyi.Dusuk => Dil.C("Düşük"), _ => Dil.C("Ölçülmedi") }, 12, soluk: duzey == AcilisDuzeyi.Olculmedi, kalin: duzey == AcilisDuzeyi.Yuksek);
        if (duzey == AcilisDuzeyi.Yuksek) yazi.SetResourceReference(TextBlock.ForegroundProperty, "Uyari");
        etiket.Child = yazi;
        etiket.Visibility = p.Acik ? Visibility.Visible : Visibility.Collapsed;
        var yol = AcilisYuku.Coz(p.Komut).Yol;
        var alt = p.Acik && o is not null ? Dil.B($"{o.IslemciSn:0.#} sn işlemci, {o.DiskMb:0.#} MB disk") : p.Degisir ? "" : Dil.C("Bütün kullanıcılar için kurulu");
        if (!p.Degisir) return Satir(p.Ad, alt, null, IkonDeposu.Al(yol), etiket);
        var k = new CheckBox { Style = Kaynak<Style>("Anahtar"), IsChecked = p.Acik, VerticalAlignment = VerticalAlignment.Center };
        AutomationProperties.SetName(k, Dil.B($"{p.Ad} Windows'la başlasın"));
        void Degis(bool acik) { if (!BaslangicListesi.Yaz(p, acik)) MessageBox.Show(this, Dil.C("Windows bu kaydı değiştirmeye izin vermedi."), "Tidebar"); Dispatcher.InvokeAsync(Yaz); }
        k.Checked += (_, _) => Degis(true);
        k.Unchecked += (_, _) => Degis(false);
        return Satir(p.Ad, alt, null, IkonDeposu.Al(yol), etiket, k);
    }
}
