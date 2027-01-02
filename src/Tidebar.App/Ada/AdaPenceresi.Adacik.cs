using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.Core;

namespace Tidebar.App.Ada;

/// <summary>
/// Adacık görünümü: şarkı, saat ve süren iş ayrı kapsüllerde durur. Açılınca içerik kartı ve sekmeler de
/// saatin altında ayrı parçalar olur. Saat kapsülü asıl gövdedir, gerisi onun ek şekilleridir.
/// </summary>
internal sealed partial class AdaPenceresi
{
    private const double Ara = 8, ParcaArasi = 10, SekmeBoyu = 48, EnUzunSarki = 150, KapsulPayi = 14, SekmeSatiri = 34;
    private readonly Grid _alan;
    private readonly bool _adacik;
    private readonly Yay _kartEn = new(IlkHap.Width), _kartYuk = new(0), _sekmeEn = new(IlkHap.Width),
        _solAcik = new(0, sertlik: 240, sonum: 24, esik: 0.002), _sagAcik = new(0, sertlik: 240, sonum: 24, esik: 0.002);
    private Yay[] AdacikYaylari => _adacikYaylari ??= [_kartEn, _kartYuk, _sekmeEn, _solAcik, _sagAcik];
    private Yay[]? _adacikYaylari;
    private readonly TextBlock _sarki = new() { Boy = 13, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
    private readonly StackPanel _isler = new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    private Border _solKap = null!, _sagKap = null!, _kartKap = null!, _sekmeKap = null!;
    private SekmeCubugu? _sekmeCubugu;
    private double _solEn, _sagEn;
    private string _isYazisi = "";

    /// <summary>Müzik saatle aynı hapın içinde mi.</summary>
    private bool Sarkili => _caliyor && !_adacik;
    private Size AcikKart => _panel
        ? new(Panel.Width, Panel.Height - Hap.Height - 2 * ParcaArasi - SekmeBoyu)
        : new(Kart.Width, Kart.Height - SekmeSatiri * Yakin);

    private void AdaciklariKur(SekmeCubugu cubuk, ScrollViewer serit)
    {
        _sekmeCubugu = cubuk;
        (_dalga.Margin, _dalga.VerticalAlignment) = (new Thickness(8, 0, 0, 0), VerticalAlignment.Center);
        _pikapKutusu.Margin = new Thickness(0, 0, 8, 0);
        DockPanel.SetDock(_pikapKutusu, Dock.Left);
        DockPanel.SetDock(_dalga, Dock.Right);
        serit.Margin = default;
        _sarki.MaxWidth = EnUzunSarki;
        _solKap = Kap(new DockPanel { Children = { _pikapKutusu, _dalga, _sarki } });
        _sagKap = Kap(_isler);
        _kartKap = Kap(_kartIcerik);
        _sekmeKap = Kap(serit);
        // Kapsüle tıklamak doğrudan kendi sekmesini açar.
        Tiklaninca(_solKap, "muzik");
        Tiklaninca(_sagKap, "sayac");
        _alan.Children.Add(new Grid { Children = { _solKap, _sagKap, _kartKap, _sekmeKap } });
        // Yazı tipi pencere açılınca yerine oturur, enler o zaman kesinleşir.
        Loaded += (_, _) => { (_solEn, _isYazisi) = (0, ""); SarkiyiYaz(); IsiYaz(); };
        // Başka sekme grubu açılınca kapsül yeni ene uyar.
        cubuk.SizeChanged += (_, _) => { if (_buyuk) Hedefle(); };

        static Border Kap(UIElement ic) => new() { Child = ic, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, ClipToBounds = true, Visibility = Visibility.Collapsed };
        void Tiklaninca(Border k, string sekme)
        {
            (k.Background, k.Cursor) = (Brushes.Transparent, Cursors.Hand);
            k.MouseLeftButtonDown += (_, e) => { e.Handled = true; _sekmeIste(sekme); };
        }
    }

    private static double KendiEni(FrameworkElement ic)
    {
        ic.Width = double.NaN;
        ic.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return ic.DesiredSize.Width;
    }

    private void SarkiyiYaz()
    {
        if (_caliyor && _sarki.Text != _baglam.CalanAd) { _sarki.Text = _baglam.CalanAd; _solEn = 0; }
        if (_caliyor && _solEn == 0)
        {
            // Yuvarlamada yarım piksel eksik kalırsa yazı boşuna üç noktayla biter.
            _solEn = Math.Ceiling(KendiEni((FrameworkElement)_solKap.Child)) + 3 + 2 * KapsulPayi;
        }
        else if (_solAcik.Hedef == (SolGorunur ? 1 : 0)) return;
        Hedefle();
    }

    private void IsiYaz()
    {
        HapIsi?[] isler = [_baglam.BirinciHap, _baglam.YandakiHap];
        var yazi = string.Join('|', isler.Select(i => i is null ? "" : i.Kimlik + i.Yazi));
        if (yazi == _isYazisi) return;
        _isYazisi = yazi;
        // Kapanırken son yazı solarak gider.
        if (yazi.Length > 1)
        {
            _isler.Children.Clear();
            _isler.Orientation = Kenarda ? Orientation.Vertical : Orientation.Horizontal;
            foreach (var i in isler.OfType<HapIsi>())
            {
                if (Kenarda)
                {
                    _isler.Children.Add(new TextBlock { Text = HapSimgesi(i.Kimlik), Style = (Style)FindResource("Simge"), FontSize = 13, HorizontalAlignment = HorizontalAlignment.Center });
                    _isler.Children.Add(new TextBlock { Text = i.Yazi.TrimStart('\u2193', ' '), Boy = 11, LineHeight = 13, LineStackingStrategy = LineStackingStrategy.BlockLineHeight, FontWeight = FontWeights.SemiBold, MaxWidth = DikEn - 4, MaxHeight = 26, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, TextTrimming = TextTrimming.CharacterEllipsis });
                    break;
                }
                _isler.Children.Add(new TextBlock { Text = HapSimgesi(i.Kimlik), Style = (Style)FindResource("Simge"), FontSize = 14, Margin = new Thickness(_isler.Children.Count > 0 ? 12 : 0, 0, 7, 0) });
                _isler.Children.Add(new TextBlock { Text = i.Yazi.TrimStart('\u2193', ' '), Boy = 13, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
            }
            // Saniyeler akarken kapsülün eni oynamasın.
            _sagEn = Math.Ceiling(KendiEni(_isler) / 8) * 8 + 2 * KapsulPayi;
        }
        BalonYeriniYaz();
        Hedefle();
    }

    private bool IletiVar => _iletiSatiri.Visibility == Visibility.Visible;
    private bool SolGorunur => _caliyor && !IletiVar && !_baglam.MuzikSabit;
    private bool SagGorunur => _baglam.BirinciHap is not null && !IletiVar;

    /// <summary>İkinci hap, sağdaki kapsülün de sağında durur.</summary>
    private void BalonYeriniYaz() => _baglam.HapEniYaz(_hapEni + (_adacik && _baglam.BirinciHap is not null ? 2 * (Ara + _sagEn) : 0));

    private void AdaciklariHedefle()
    {
        (_solAcik.Hedef, _sagAcik.Hedef) = (SolGorunur ? 1 : 0, SagGorunur ? 1 : 0);
        var k = AcikKart;
        if (_buyuk) KartBoyunuYaz(k);
        (_kartEn.Hedef, _kartYuk.Hedef) = _buyuk ? (k.Width, k.Height) : (_hapEni, 0);
        _sekmeCubugu!.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        _sekmeEn.Hedef = _buyuk ? Math.Min(Panel.Width, _sekmeCubugu.DesiredSize.Width + 8) : _hapEni;
    }

    private void AdaciklariYerlestir(Rect hap, double acik)
    {
        var (hapEni, orta, ust) = (hap.Width, hap.X + hap.Width / 2, hap.Y);
        var sekiller = new List<Rect>(4);
        // Yan kapsüller saatin arkasından çıkar gibi açılır.
        var yapisik = Bicim != KutuBicimi.Serbest;
        var enCok = yapisik ? (Panel.Width - hapEni) / 2 - Ara : Panel.Width / 2 + Pay - 4 - hapEni / 2 - Ara;
        var (sol, sag) = (Math.Min(enCok, _solEn) * Math.Max(0, _solAcik.Deger), Math.Min(enCok, _sagEn) * Math.Max(0, _sagAcik.Deger));
        var (solYer, sagYer) = yapisik ? KapsulYerleri(hap, sol, sag)
            : (new Rect(orta - hapEni / 2 - Ara - sol, ust, sol, Hap.Height), new Rect(orta + hapEni / 2 + Ara, ust, sag, Hap.Height));
        Yan(_solKap, solYer, _solAcik.Deger, Math.Min(enCok, _solEn));
        Yan(_sagKap, sagYer, _sagAcik.Deger, Math.Min(enCok, _sagEn));

        var kartUst = ust + Hap.Height + ParcaArasi;
        var (en, boy) = (Math.Max(0, _kartEn.Deger), Math.Max(0, _kartYuk.Deger));
        var kart = acik > 0.02 && boy > 4;
        var (kartYer, sekmeUst) = (new Rect(orta - en / 2, kartUst, en, boy), kartUst + boy + ParcaArasi * acik);
        if (yapisik)
        {
            (kartYer, sekmeUst) = KartYeri(Yapisik(Ekran, _baglam.Ayarlar.Simdiki), Bicim, en, boy, (Kenarda ? ParcaArasi + SekmeBoyu : SekmeBoyu) * acik);
            if (!Kutu.Altta(Bicim)) sekmeUst += ParcaArasi * acik;
        }
        Yerlestir(_kartKap, kartYer, kart, 1);
        var sekmeEn = Math.Max(SekmeBoyu, _sekmeEn.Deger);
        Yerlestir(_sekmeKap, new Rect(!yapisik || Kenarda ? kartYer.X + (en - sekmeEn) / 2 : Kutu.Solda(Bicim) ? kartYer.X : kartYer.Right - sekmeEn, sekmeUst, sekmeEn, SekmeBoyu * acik), kart && acik > 0.15, Math.Max(0, acik * 1.6 - 0.6));
        EkSekiller(sekiller, (_panel ? PanelKosesi : KartKosesi) * _olcu.Kose / 100);

        void Yan(Border k, Rect r, double oran, double tam)
        {
            if (Kenarda)
            {
                var dikIc = (FrameworkElement)k.Child;
                (dikIc.Width, dikIc.HorizontalAlignment, k.Padding) = (double.NaN, HorizontalAlignment.Center, default);
                Yerlestir(k, r, r.Height > 20, Math.Clamp(oran * 2 - 1, 0, 1));
                return;
            }
            // Yazı daralan kapsülde sıkışmasın, kendi eninde kalıp kesilsin.
            var ic = (FrameworkElement)k.Child;
            (ic.Width, ic.HorizontalAlignment) = (Math.Max(0, tam - 2 * KapsulPayi), HorizontalAlignment.Left);
            k.Padding = new Thickness(KapsulPayi, 0, 0, 0);
            Yerlestir(k, r, r.Width > Hap.Height / 2, Math.Clamp(oran * 2 - 1, 0, 1));
        }
        void Yerlestir(Border k, Rect r, bool gorunur, double opaklik)
        {
            k.Visibility = gorunur ? Visibility.Visible : Visibility.Collapsed;
            if (!gorunur) return;
            (k.Margin, k.Width, k.Height, k.Opacity) = (new Thickness(r.X, r.Y, 0, 0), r.Width, r.Height, opaklik);
            sekiller.Add(r);
        }
    }
}
