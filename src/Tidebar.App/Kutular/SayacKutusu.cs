using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.App.Sekmeler;
using Tidebar.Core;
using Tidebar.Core.Modul;
using Tidebar.Native;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Kutular;

/// <summary>İçeriği başka bir modülden gelen kutuları her ekranda açar.</summary>
internal sealed class KutuModulu(Baglam baglam, Func<Ekran, KutuPenceresi> olustur) : IModul
{
    private EkranPencereleri<KutuPenceresi>? _pencereler;

    public void Baslat()
    {
        _pencereler = new(baglam, olustur);
        _pencereler.Baslat();
    }

    public void Durdur() => _pencereler?.Dispose();
}

/// <summary>Kenara yapışan kutudaki dolan dik çubuk. Oran bilinmiyorsa bütün boyu soluk durur.</summary>
internal sealed class DikCubuk : Grid
{
    private readonly ScaleTransform _oran = new(1, 0);
    private readonly Border _dolu = new() { CornerRadius = new CornerRadius(3), RenderTransformOrigin = new Point(0, 1) };

    public DikCubuk()
    {
        (Width, Margin, HorizontalAlignment) = (6, new Thickness(0, 14, 0, 14), HorizontalAlignment.Center);
        _dolu.RenderTransform = _oran;
        _dolu.SetResourceReference(Border.BackgroundProperty, "Vurgu");
        Children.Add(new Border { CornerRadius = new CornerRadius(3), Background = Palet.OrtuFircasi(40) });
        Children.Add(_dolu);
    }

    public double? Oran { set => (_oran.ScaleY, _dolu.Opacity) = (value is { } o ? Math.Clamp(o, 0, 1) : 1, value is null ? 0.5 : 1); }
}

/// <summary>Çalışan sayaç: köşede halka, kenarda ince çubuk. Süre dolunca büyüyerek haber verir.</summary>
internal sealed class SayacKutusu : KutuPenceresi
{
    private const double BitisSuresi = 10;
    private readonly Halka _halka = new(36, 4), _koseHalkasi = new(88, 6);
    private readonly DikCubuk _cubuk = new();
    private readonly TextBlock _sure = Yazi("", 18, kalin: true), _ad = Yazi("", 12, soluk: true), _koseSuresi = Yazi("", 17, kalin: true), _koseAdi = Yazi("", 11, soluk: true);
    private readonly Button _dugme;
    private readonly Grid _kenar;
    private readonly DispatcherTimer _bitisSonu = new() { Interval = TimeSpan.FromSeconds(BitisSuresi) };
    private SayacHizmeti? _hizmet;
    private string? _biten;

    public SayacKutusu(Ekran ekran, Baglam baglam) : base(ekran, baglam, "sayac", Dil.C("Tidebar sabitlenen sayaç"), Dil.C("Sabitlenen sayaç"))
    {
        foreach (var h in (Halka[])[_halka, _koseHalkasi]) h.SetResourceReference(Halka.RenkProperty, "Vurgu");
        _dugme = Dugme("\uE769", Dil.C("Duraklat"), () => _hizmet?.Yap(s => s.BaslatDuraklat()), 13, 30);
        (_halka.HorizontalAlignment, _koseSuresi.HorizontalAlignment, _koseAdi.HorizontalAlignment, _koseAdi.MaxWidth) = (HorizontalAlignment.Center, HorizontalAlignment.Center, HorizontalAlignment.Center, 62);
        var sol = new Grid { Width = 36, Height = 36, Margin = new Thickness(10, 0, 10, 0), Children = { _halka, _dugme } };
        DockPanel.SetDock(sol, Dock.Left);
        var serbest = new Grid { Children = { new DockPanel { Children = { sol, new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0), Children = { _sure, _ad } } } } } };
        var kose = new Grid { Children = { _koseHalkasi, new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { _koseSuresi, _koseAdi } } } };
        _kenar = new Grid { Children = { _cubuk } };
        _bitisSonu.Tick += (_, _) => BitisiKapat();
        Kur(serbest, kose, _kenar);
        baglam.SayacHizmetiDegisti += HizmeteBak;
        HizmeteBak();
    }

    // Odak süresini gösteren kutunun kendisi odakta solmaz.
    protected override bool OdaktaSoluk => false;
    protected override KutuYeri IlkYer => new() { Bicim = KutuBicimi.SagUst };
    protected override bool Istenen => _biten is not null || Ilk is not null || _hizmet?.Sayac is { } s && (s.Calisiyor || s.Duraklatildi);
    protected override (double En, double Boy) Olcu(KutuIci ic) => ic switch { KutuIci.Kose => (106, 106), KutuIci.Kenar => (26, 150), _ => (190, 56) };
    protected override void Kapat() => Baglam.KutuCevir("kutu-sayac");
    private AdliSayac? Ilk => _hizmet?.Adlilar.MinBy(a => a.Bitis);

    protected override void Tiklandi(DependencyObject? neresi)
    {
        // Süre dolduğunda tıklamak zili susturur.
        if (_biten is not null) { _hizmet?.Yap(_ => { }); BitisiKapat(); }
        else Baglam.SekmeIste("sayac");
    }

    protected override void OnClosed(EventArgs e)
    {
        _bitisSonu.Stop();
        Baglam.SayacHizmetiDegisti -= HizmeteBak;
        Birak();
        base.OnClosed(e);
    }

    private void Birak() { if (_hizmet is { } h) { h.Degisti -= Yaz; h.Bitti -= Bitti; } }

    private void HizmeteBak()
    {
        Birak();
        _hizmet = Baglam.SayacHizmeti;
        if (_hizmet is { } h) { h.Degisti += Yaz; h.Bitti += Bitti; }
        Yaz();
    }

    private void Bitti(string ad)
    {
        _biten = ad;
        _bitisSonu.Stop();
        _bitisSonu.Start();
        Yaz();
        KisaSureAc(Core.Kutu.Koseli(Bicim) ? KutuIci.Kose : KutuIci.Serbest, Core.Kutu.Koseli(Bicim) ? 1.5 : 1.25, BitisSuresi);
    }

    private void BitisiKapat()
    {
        _bitisSonu.Stop();
        _biten = null;
        KisaSureyiBitir();
        Yaz();
    }

    private void Yaz()
    {
        var (sure, ad, oran) = ("", "", (double?)0);
        if (_biten is not null) (sure, ad, oran) = (Dil.C("Bitti"), _biten, 1);
        else if (_hizmet?.Sayac is { } s && (s.Calisiyor || s.Duraklatildi))
        {
            ad = s.Tur switch { SayacTuru.Pomodoro => SayacHizmeti.AsamaAdi(s.Asama), SayacTuru.GeriSayim => Dil.C("Geri sayım"), _ => Dil.C("Kronometre") };
            if (!s.Calisiyor) ad = Dil.C("Duraklatıldı");
            // Kronometrenin sonu yoktur; halka her dakika bir tur atar.
            (sure, oran) = (s.Yazi, s.Tur == SayacTuru.Kronometre ? s.Deger.TotalSeconds % 60 / 60 : s.Sure > TimeSpan.Zero ? s.Deger / s.Sure : 0);
            if (_hizmet.Adlilar.Count > 0) ad += $" +{_hizmet.Adlilar.Count}";
        }
        else if (Ilk is { } a)
        {
            var kalan = a.Bitis - DateTime.UtcNow;
            if (kalan < TimeSpan.Zero) kalan = TimeSpan.Zero;
            (sure, ad, oran) = (Sayac.Bicim(kalan, yukari: true), a.Ad + (_hizmet!.Adlilar.Count > 1 ? $" +{_hizmet.Adlilar.Count - 1}" : ""), a.Sure > TimeSpan.Zero ? kalan / a.Sure : 0);
        }
        (_sure.Text, _koseSuresi.Text, _ad.Text, _koseAdi.Text) = (sure, sure, ad, ad);
        // Saatli sürede yazı halkanın içine sığsın.
        _koseSuresi.FontSize = sure.Length > 5 ? 14 : 18;
        (_halka.Oran, _koseHalkasi.Oran, _cubuk.Oran) = (oran, oran, oran);
        var ipucu = $"{ad}: {sure}";
        _kenar.ToolTip = ipucu;
        UcYaz(oran, ipucu);
        var ana = _biten is null && _hizmet?.Sayac is { } d && (d.Calisiyor || d.Duraklatildi);
        _dugme.Visibility = ana ? Visibility.Visible : Visibility.Hidden;
        if (ana)
        {
            var calisiyor = _hizmet!.Sayac.Calisiyor;
            ((TextBlock)_dugme.Content).Text = calisiyor ? "\uE769" : "\uE768";
            Adla(_dugme, calisiyor ? Dil.C("Duraklat") : Dil.C("Sürdür"));
        }
        Gorun();
    }
}
