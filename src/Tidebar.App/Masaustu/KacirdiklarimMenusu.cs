using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Tidebar.App.Ortam;
using Tidebar.App.Sekmeler;
using Tidebar.Native;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Masaustu;

/// <summary>Sağ üst köşe: adadan geçen iletiler ve Windows'un bildirim merkezine giden düğme. Windows, bildirimlerini imzasız uygulamaya okutmaz.</summary>
internal sealed class KacirdiklarimMenusu : KosePenceresi
{
    private const double En = 340, EnAz = 190, EnCok = 460, BaslikBoyu = 40;

    public KacirdiklarimMenusu(Ekran ekran, Baglam baglam) : base(ekran, baglam, sag: true, En, EnAz, EnCok)
    {
        Title = Dil.C("Tidebar kaçırdıkların");
        AutomationProperties.SetName(this, Title);
        var windows = Dugme(Dil.C("Windows bildirimleri"), () => { Close(); Kabuk.WindowsTusu('N'); });
        windows.ToolTip = Dil.C("Diğer uygulamaların bildirimlerini Windows'un kendi listesinde açar");
        windows.VerticalAlignment = VerticalAlignment.Center;
        DockPanel.SetDock(windows, Dock.Right);
        var ad = Yazi(Dil.C("Kaçırdıkların"), 15, kalin: true);
        (ad.VerticalAlignment, ad.Margin) = (VerticalAlignment.Center, new Thickness(6, 0, 0, 0));
        var ust = new DockPanel { Height = BaslikBoyu, Children = { windows, ad } };
        DockPanel.SetDock(ust, Dock.Top);
        var liste = new KacirdimIcerik(baglam) { Margin = new Thickness(0, 4, 0, 0) };
        // Menü içeriği kadar uzar.
        liste.BoyDegisti += b => BoyAyarla(Math.Max(EnAz, b + BaslikBoyu + 4 + 2 * Kenar));
        Govde.Child = new DockPanel { Margin = IcPay, Children = { ust, liste } };
    }
}
