using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Tidebar.App.DockAlani;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.App.Yan;
using Tidebar.Core;
using Tidebar.Core.Modul;
using Tidebar.Native;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Masaustu;

/// <summary>Masaüstünde serbest duran kutular. Pencerelerin altında kalır, kutu yoksa pencere de yoktur.</summary>
internal sealed class WidgetModulu(Baglam baglam) : IModul
{
    private readonly Dictionary<Guid, WidgetPenceresi> _acik = [];

    public void Baslat()
    {
        baglam.WidgetEkle = Ekle;
        foreach (var w in baglam.Yan.Veri.MasaustuWidgetlari) Goster(w);
        baglam.BayrakDegisti += Gizle;
        Gizle();
    }

    public void Durdur()
    {
        baglam.WidgetEkle = null;
        baglam.BayrakDegisti -= Gizle;
        foreach (var p in _acik.Values.ToList()) p.Close();
        _acik.Clear();
    }

    /// <summary>Ekran paylaşılırken kutular görünmesin; içlerinde kişisel işler olabilir.</summary>
    private void Gizle() { foreach (var p in _acik.Values) p.Visibility = baglam.Bayrak("gizle") ? Visibility.Hidden : Visibility.Visible; }

    private void Ekle(string tur, WidgetBoyu boy)
    {
        // Yeni kutu, eskilerin üstüne binmeyen ilk boş yere konur.
        var a = WidgetPenceresi.Alan;
        var (en, yuk) = MasaustuWidget.Olcu(boy);
        var dolu = baglam.Yan.Veri.MasaustuWidgetlari.Select(w => { var (e, b) = MasaustuWidget.Olcu(w.Boy); return new Rect(w.X, w.Y, e, b); }).ToList();
        var yer = (from x in Enumerable.Range(0, 40) from y in Enumerable.Range(0, 30) select new Rect(a.Left + 20 + x * 40, a.Top + 60 + y * 40, en, yuk))
            .FirstOrDefault(r => r.Right < a.Right && r.Bottom < a.Bottom - 90 && !dolu.Exists(d => d.IntersectsWith(r)), new Rect(a.Left + 60, a.Top + 80, en, yuk));
        var w = new MasaustuWidget { Tur = tur, Boy = boy, X = yer.X, Y = yer.Y };
        baglam.Yan.Degistir(v => v.MasaustuWidgetlari.Add(w));
        Goster(w);
    }

    private void Goster(MasaustuWidget w)
    {
        var p = new WidgetPenceresi(baglam, w,
            boy => { baglam.Yan.Degistir(_ => w.Boy = boy); _acik[w.Kimlik].Close(); Goster(w); },
            () => { baglam.Yan.Degistir(v => v.MasaustuWidgetlari.Remove(w)); _acik[w.Kimlik].Close(); _acik.Remove(w.Kimlik); });
        _acik[w.Kimlik] = p;
        p.Show();
    }
}

internal sealed class WidgetPenceresi : Window
{
    public static Rect Alan => SystemParameters.WorkArea;

    public WidgetPenceresi(Baglam b, MasaustuWidget w, Action<WidgetBoyu> boyutlandir, Action kaldir)
    {
        var ad = WidgetIcerigi.Turler.FirstOrDefault(t => t.Tur == w.Tur).Ad ?? Dil.C("Kutu");
        (WindowStyle, ResizeMode, AllowsTransparency, Background, ShowInTaskbar, ShowActivated, WindowStartupLocation, Title) =
            (WindowStyle.None, ResizeMode.NoResize, true, Brushes.Transparent, false, false, WindowStartupLocation.Manual, Dil.B($"Tidebar widget: {ad}"));
        SetResourceReference(ForegroundProperty, "Metin");
        SetBinding(FontFamilyProperty, new Binding(nameof(Palet.Yazi)) { Source = Palet.Tek });
        (Width, Height) = MasaustuWidget.Olcu(w.Boy);
        // Ekran küçüldüyse kutu dışarıda kalmasın; kayıtlı yer, ekran geri gelir diye değişmez.
        (Left, Top) = MasaustuWidget.Sigdir(w.X, w.Y, w.Boy, Alan.Left, Alan.Top, Alan.Right, Alan.Bottom);
        Content = Govde(WidgetIcerigi.Olustur(b, w.Tur, w.Boy != WidgetBoyu.Kucuk));
        SourceInitialized += (_, _) => { var h = new WindowInteropHelper(this).Handle; Pencere.KatmanYap(h); Native.Masaustu.EnAltaKoy(h); };
        MouseLeftButtonDown += (_, e) =>
        {
            if (e.ButtonState != MouseButtonState.Pressed) return;
            DragMove();
            (Left, Top) = MasaustuWidget.Sigdir(Left, Top, w.Boy, Alan.Left, Alan.Top, Alan.Right, Alan.Bottom);
            Native.Masaustu.EnAltaKoy(new WindowInteropHelper(this).Handle);
            if ((w.X, w.Y) != (Left, Top)) b.Yan.Degistir(_ => (w.X, w.Y) = (Left, Top));
        };
        var m = new ContextMenu();
        foreach (var (boy, isim) in BoyAdlari) if (boy != w.Boy) DockEkleri.Ekle(m, Dil.B($"Boyut: {isim}"), () => boyutlandir(boy));
        DockEkleri.Ekle(m, Dil.C("Widget galerisi"), () => b.KomutCalistir("widget-galerisi"));
        m.Items.Add(new Separator());
        DockEkleri.Ekle(m, Dil.C("Kaldır"), kaldir);
        ContextMenu = m;
    }

    public static readonly IReadOnlyList<(WidgetBoyu Boy, string Ad)> BoyAdlari = [(WidgetBoyu.Kucuk, Dil.C("Küçük")), (WidgetBoyu.Orta, Dil.C("Orta")), (WidgetBoyu.Buyuk, Dil.C("Büyük"))];

    public static Border Govde(UIElement ic)
    {
        var z = new SolidColorBrush { Opacity = 0.86 };
        BindingOperations.SetBinding(z, SolidColorBrush.ColorProperty, new Binding(nameof(Palet.Zemin)) { Source = Palet.Tek });
        var k = new Border { Child = ic, Background = z, Kose = 18, Padding = new Thickness(16, 13, 14, 12), BorderThickness = new Thickness(1) };
        k.SetResourceReference(Border.BorderBrushProperty, "Ortu22");
        return k;
    }
}

/// <summary>Bütün kutuların canlı önizlemesi; istenen boyda masaüstüne eklenir.</summary>
internal sealed class WidgetGalerisi : AracPenceresi
{
    public WidgetGalerisi(Baglam b) : base(Dil.C("Tidebar widget galerisi"), 740, 700)
    {
        Liste.Children.Add(Yazi(Dil.C("Widget galerisi"), 20, kalin: true));
        Liste.Children.Add(Uzun(Dil.C("Boyutunu seç, masaüstüne eklensin. Eklediğin kutuyu sürükleyip taşıyabilir, sağ tıklayıp boyutunu değiştirebilir veya kaldırabilirsin."), soluk: true));
        var alan = new WrapPanel();
        foreach (var (tur, ad) in WidgetIcerigi.Turler)
        {
            var on = WidgetPenceresi.Govde(WidgetIcerigi.Olustur(b, tur, genis: true));
            (on.Width, on.Height, on.IsHitTestVisible, on.Margin) = (300, 170, false, new Thickness(0, 0, 0, 8));
            var dugmeler = new StackPanel { Orientation = Orientation.Horizontal };
            foreach (var (boy, isim) in WidgetPenceresi.BoyAdlari)
            {
                var d = Dugme(isim, () =>
                {
                    if (b.WidgetEkle is not { } ekle) { b.AdadaGoster(Dil.C("Önce ayarlardan Masaüstü widget'larını aç")); return; }
                    ekle(tur, boy);
                    b.AdadaGoster(Dil.B($"{ad} masaüstüne eklendi"));
                });
                System.Windows.Automation.AutomationProperties.SetName(d, Dil.B($"{ad}, {isim} ekle"));
                dugmeler.Children.Add(d);
            }
            alan.Children.Add(new Border { Margin = new Thickness(0, 0, 20, 20), Child = Dikey(Baslik(ad), on, dugmeler) });
        }
        Liste.Children.Add(alan);
    }
}
