using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Tidebar.App.Gorsel;
using Tidebar.Core;
using Tidebar.Native;
using Tidebar.Render;

namespace Tidebar.App.Ortam;

/// <summary>İçeriği ayrı kapsüllerden oluşan menü. Kapsüllerin yeri içeriğin kendisinden ölçülür; menü aşağıdan kayarak açılır, odağı kaybedince kapanır.</summary>
internal abstract class KapsulPenceresi : KatmanPenceresi
{
    /// <summary>Gölgenin kesilmemesi için dört yanda bırakılan yer.</summary>
    protected const double Pay = 20;
    private const double Kayma = 26;
    private readonly Yay _acilma = new(1, sertlik: 380, sonum: 34, esik: 0.002) { Hedef = 0 };
    private readonly TranslateTransform _yer = new();
    private FrameworkElement? _icerik;
    private Func<IEnumerable<FrameworkElement>> _parcalar = () => [];
    private Rect[] _sekiller = [];
    private double _kose;
    private bool _kapandi;

    protected KapsulPenceresi(Ekran ekran, Baglam baglam) : base(ekran, baglam.Gorunum)
    {
        Deactivated += (_, _) => Kapan();
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { e.Handled = true; Kapan(); } };
        if (AnimasyonMotoru.HareketAzalt) _acilma.Atla(0);
    }

    protected override string Parca => "menu";
    protected override bool Odaklanir => true;

    /// <param name="parcalar">Her biri ayrı kapsül olacak öğeler. Görünmeyenler atlanır.</param>
    protected void Kur(FrameworkElement icerik, double kose, Func<IEnumerable<FrameworkElement>> parcalar)
    {
        (_icerik, _kose, _parcalar) = (icerik, kose, parcalar);
        icerik.Margin = new Thickness(Pay);
        icerik.VerticalAlignment = VerticalAlignment.Bottom;
        icerik.HorizontalAlignment = HorizontalAlignment.Center;
        icerik.RenderTransform = _yer;
        // İçerik gövdenin değil bütün kapsüllerin üstünde durur.
        ((Grid)Content).Children.Add(icerik);
        icerik.LayoutUpdated += (_, _) => Olc();
    }

    public virtual void Goster()
    {
        Show();
        Activate();
        if (!_acilma.Durdu) AnimasyonMotoru.Baslat(Kare, "menu");
    }

    /// <summary>Kapanırken Deactivated yeniden gelir; ikinci Close hata verir.</summary>
    public void Kapan()
    {
        if (_kapandi) return;
        _kapandi = true;
        Close();
    }

    private bool Kare(double saniye)
    {
        if (_kapandi) return false;
        _acilma.Ilerle(saniye);
        Yerles();
        return !_acilma.Durdu;
    }

    private void Olc()
    {
        if (_kapandi || _icerik is not { ActualHeight: > 0 } ic) return;
        var ust = new Point((ActualWidth - ic.ActualWidth) / 2, ActualHeight - Pay - ic.ActualHeight);
        var yeni = new List<Rect>();
        foreach (var p in _parcalar())
        {
            if (!p.IsVisible || p.ActualWidth < 1 || p.ActualHeight < 1) continue;
            var r = p.TransformToAncestor(ic).TransformBounds(new Rect(p.RenderSize));
            yeni.Add(new Rect(r.X + ust.X, r.Y + ust.Y, r.Width, r.Height));
            // Renkle dolan kapsül ve kaydırıcı, camın köşesinden taşmaz.
            var kose = Math.Min(_kose, Math.Min(r.Width, r.Height) / 2) * Palet.Tek.Tema.Kose;
            if (p.Clip is not RectangleGeometry g || g.Rect.Size != p.RenderSize || g.RadiusX != kose) p.Clip = new RectangleGeometry(new Rect(p.RenderSize), kose, kose);
        }
        if (yeni.SequenceEqual(_sekiller)) return;
        _sekiller = [.. yeni];
        Yerles();
    }

    private void Yerles()
    {
        if (_sekiller.Length == 0) return;
        var y = _acilma.Deger * Kayma;
        _yer.Y = y;
        _icerik!.Opacity = Math.Clamp(1.2 - _acilma.Deger, 0, 1);
        var a = _sekiller[0];
        SekilAyarla(a.X, a.Y + y, a.Width, a.Height, Math.Min(_kose, Math.Min(a.Width, a.Height) / 2));
        EkSekiller([.. _sekiller.Skip(1).Select(r => new Rect(r.X, r.Y + y, r.Width, r.Height))], _kose);
    }
}
