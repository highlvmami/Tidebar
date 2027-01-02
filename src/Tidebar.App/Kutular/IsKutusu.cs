using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Native;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Kutular;

/// <summary>Sıradaki üç iş. Tıklanan işin üstü çizilir, kısa süre sonra yerine sıradaki gelir.</summary>
internal sealed class IsKutusu : KutuPenceresi
{
    private const int Adet = 3;
    private readonly StackPanel _serbest = Liste(new Thickness(14, 0, 14, 0)), _kose = Liste(new Thickness(12, 0, 12, 0)), _kenar = Liste(default);
    private readonly DispatcherTimer _sil = new() { Interval = TimeSpan.FromSeconds(1.6) };
    /// <summary>Az önce çizilen işler; yanlış tıklandıysa bir daha tıklayınca geri gelir.</summary>
    private readonly HashSet<YapilacakIs> _cizilen = [];

    public IsKutusu(Ekran ekran, Baglam baglam) : base(ekran, baglam, "is", Dil.C("Tidebar sabitlenen işler"), Dil.C("Sabitlenen yapılacaklar"))
    {
        _sil.Tick += (_, _) => { _sil.Stop(); _cizilen.Clear(); Yaz(); };
        Kur(new Grid { Children = { _serbest } }, new Grid { Children = { _kose } }, new Grid { Children = { _kenar } });
        baglam.Notlar.Degisti += Yaz;
        baglam.VerilerYenilendi += Yaz;
        Yaz();
    }

    private static StackPanel Liste(Thickness pay) => new() { VerticalAlignment = VerticalAlignment.Center, Margin = pay };

    protected override KutuYeri IlkYer => new() { Bicim = KutuBicimi.SagKenar, Dikey = 0.24 };
    // Ekran paylaşılırken işler görünmesin.
    protected override bool Istenen => !Baglam.Bayrak("gizle");
    protected override (double En, double Boy) Olcu(KutuIci ic) => ic switch { KutuIci.Kose => (206, 118), KutuIci.Kenar => (48, 128), _ => (270, 112) };
    protected override void Kapat() => Baglam.KutuCevir("kutu-is");

    protected override void Tiklandi(DependencyObject? neresi)
    {
        if (Etiket<YapilacakIs>(neresi) is not { } i) { Baglam.SekmeIste("notlar", "is"); return; }
        if (!_cizilen.Remove(i)) _cizilen.Add(i);
        _sil.Stop();
        _sil.Start();
        Baglam.Gorunum.SesCal(SesTuru.Tik);
        Baglam.Notlar.IsCevir(i);
    }

    protected override void OnClosed(EventArgs e)
    {
        _sil.Stop();
        Baglam.Notlar.Degisti -= Yaz;
        Baglam.VerilerYenilendi -= Yaz;
        base.OnClosed(e);
    }

    private void Yaz()
    {
        var isler = Baglam.Notlar.Isler.Where(i => !i.Bitti || _cizilen.Contains(i)).ToList();
        foreach (var l in (StackPanel[])[_serbest, _kose, _kenar])
        {
            l.Children.Clear();
            foreach (var i in isler.Take(Adet)) l.Children.Add(Satir(i, l == _kenar));
        }
        if (isler.Count == 0)
        {
            foreach (var l in (StackPanel[])[_serbest, _kose]) l.Children.Add(Uzun(Dil.C("Yapılacak iş yok, keyfine bak."), 13, soluk: true));
            _kenar.Children.Add(Daire(true));
        }
        UcYaz(0, isler.Count == 0 ? Dil.C("Yapılacaklar") : Dil.B($"Sıradaki iş: {isler[0].Metin}"));
        Gorun();
    }

    private static FrameworkElement Satir(YapilacakIs i, bool yalniz)
    {
        var (daire, yazi) = (Daire(i.Bitti), Yazi(i.Metin, 13.5));
        // Satırın bütünü tıklanır, aradaki boşluk da.
        var s = new DockPanel { Tag = i, Background = Brushes.Transparent, Height = yalniz ? 36 : 30, ToolTip = i.Metin };
        System.Windows.Automation.AutomationProperties.SetName(s, i.Metin);
        if (yalniz) { s.Children.Add(daire); return s; }
        (daire.Margin, yazi.VerticalAlignment, yazi.TextTrimming) = (new Thickness(0, 0, 10, 0), VerticalAlignment.Center, TextTrimming.CharacterEllipsis);
        if (i.Bitti) (yazi.TextDecorations, yazi.Opacity) = (TextDecorations.Strikethrough, 0.55);
        DockPanel.SetDock(daire, Dock.Left);
        s.Children.Add(daire);
        s.Children.Add(yazi);
        return s;
    }

    private static Grid Daire(bool dolu)
    {
        var e = new Ellipse { Width = 18, Height = 18, StrokeThickness = 1.6 };
        e.SetResourceReference(Shape.StrokeProperty, dolu ? "Vurgu" : "Metin");
        var g = new Grid { Width = 18, Height = 18, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Children = { e } };
        if (!dolu) { e.Opacity = 0.6; return g; }
        e.SetResourceReference(Shape.FillProperty, "Vurgu");
        var tik = new TextBlock { Text = "\uE73E", Style = Kaynak<Style>("Simge"), FontSize = 10, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        tik.SetResourceReference(TextBlock.ForegroundProperty, "VurguYazi");
        g.Children.Add(tik);
        return g;
    }
}
