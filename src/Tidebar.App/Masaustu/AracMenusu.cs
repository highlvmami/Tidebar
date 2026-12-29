using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Threading;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.Core.Modul;
using Tidebar.Native;

namespace Tidebar.App.Masaustu;

/// <summary>Köşeden kayarak gelen, bölümlere ayrılmış araç düğmeleri.</summary>
internal sealed class AracMenusu : KosePenceresi
{
    /// <param name="Modul">Aracın çalışması için açık olması gereken modül.</param>
    private sealed record Arac(string Komut, string Ad, string Simge, string? Modul = null);

    private const double DugmeEni = 70, DugmeBoyu = 62, BaslikBoyu = 22, Bosluk = 8;
    private const int Sutun = 6, Satir = 3;
    private const double En = Kenar * 2 + DugmeEni * Sutun, Boy = Kenar * 2 + (BaslikBoyu + DugmeBoyu) * Satir + Bosluk * (Satir - 1);
    private readonly Baglam _baglam;

    public AracMenusu(Ekran ekran, Baglam baglam) : base(ekran, baglam, sag: false, En, Boy, Boy)
    {
        _baglam = baglam;
        Title = Dil.C("Tidebar araç menüsü");
        AutomationProperties.SetName(this, Title);
        var izgara = new Grid { Width = DugmeEni * Sutun, Margin = IcPay, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        for (var i = 0; i < Sutun; i++) izgara.ColumnDefinitions.Add(new ColumnDefinition());
        for (var i = 0; i < Satir; i++) izgara.RowDefinitions.Add(new RowDefinition { Height = new GridLength(BaslikBoyu + DugmeBoyu + (i < Satir - 1 ? Bosluk : 0)) });
        Bolum(0, 0, Dil.C("Ekran"),
            new("goruntu", Dil.C("Görüntü al"), "\uE722", "ekran-goruntu"), new("kayit", Dil.C("Kaydet"), "\uE714", "ekran-kayit"),
            new("ocr", Dil.C("Yazıyı al"), "\uE8D2", "ekran-ocr"), new("renk", Dil.C("Renk seç"), "\uEF3C", "ekran-renk"), new("cetvel", Dil.C("Cetvel"), "\uED5E"));
        Bolum(1, 0, Dil.C("Bakım"),
            new("kasma", Dil.C("Ne yoruyor?"), "\uE9D9"), new("disk", Dil.C("Temizlik"), "\uE74D"), new("programlar", Dil.C("Güncelleme"), "\uE777"));
        Bolum(1, 3, Dil.C("Gizlilik"),
            new("panik", Dil.C("Panik"), "\uE7BA", "panik"), new("sekme:kamera", Dil.C("Ayna"), "\uE960", "kamera"), new("baglantilar", Dil.C("Bağlantılar"), "\uE774"));
        Bolum(2, 0, Dil.C("Geliştirici"),
            new("sunucular", Dil.C("Sunucular"), "\uE968"), new("kod-parcaciklari", Dil.C("Kodlar"), "\uE8C8", "sol-kod"), new("github-panel", "GitHub", "\uE943", "sol-proje"));
        Govde.Child = izgara;

        void Bolum(int satir, int sutun, string ad, params Arac[] araclar)
        {
            var baslik = Yan.Arayuz.Yazi(ad, 11.5, soluk: true, kalin: true);
            baslik.Margin = new Thickness(8, 0, 0, 0);
            var sira = new StackPanel { Orientation = Orientation.Horizontal };
            foreach (var a in araclar) sira.Children.Add(Dugme(a));
            var b = new StackPanel { Children = { new Border { Height = BaslikBoyu, Child = baslik }, sira } };
            Grid.SetRow(b, satir);
            Grid.SetColumn(b, sutun);
            Grid.SetColumnSpan(b, Sutun - sutun);
            izgara.Children.Add(b);
        }
    }

    private Button Dugme(Arac a)
    {
        var kapali = Kapali(a) is not null;
        var simge = new TextBlock { Text = a.Simge, FontSize = 19, HorizontalAlignment = HorizontalAlignment.Center };
        simge.SetResourceReference(StyleProperty, "Simge");
        var ad = Yan.Arayuz.Yazi(a.Ad, 11);
        (ad.HorizontalAlignment, ad.TextTrimming, ad.Margin) = (HorizontalAlignment.Center, TextTrimming.CharacterEllipsis, new Thickness(0, 6, 0, 0));
        // Araç açık değilse soluk durur, basınca açmayı sorar.
        var d = new Button { Content = new StackPanel { Children = { simge, ad }, Opacity = kapali ? 0.5 : 1 }, Style = (Style)FindResource("SimgeDugmesi"), Width = DugmeEni, Height = DugmeBoyu };
        var uzun = _baglam.Komutlar.FirstOrDefault(k => k.Kimlik == a.Komut)?.Ad ?? a.Ad;
        d.ToolTip = kapali ? Dil.B($"{uzun} (kapalı)") : uzun;
        AutomationProperties.SetName(d, uzun);
        d.Click += (_, _) => Calistir(a);
        return d;
    }

    private ModulTanimi? Kapali(Arac a) =>
        a.Modul is { } k && _baglam.Moduller is { } m && m.Tanimlar.FirstOrDefault(t => t.Kimlik == k) is { } t && !m.AcikMi(t) ? t : null;

    private void Calistir(Arac a)
    {
        if (Kapali(a) is { } t)
        {
            Tut = true;
            var ac = MessageBox.Show(this, Dil.B($"{t.Ad} kapalı. Açılsın mı?") + "\n\n" + t.Aciklama, "Tidebar", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;
            Tut = false;
            if (!ac) return;
            _baglam.Moduller!.AcKapat(t, true);
        }
        var b = _baglam;
        // Menü ekrandan silinmeden alınan görüntüde menü de çıkardı.
        var son = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
        son.Tick += (_, _) => { son.Stop(); if (!b.KomutCalistir(a.Komut)) b.AdadaGoster(Dil.C("Bu araç yan panelde durur, önce yan paneli aç")); };
        Closed += (_, _) => son.Start();
        Close();
    }
}
