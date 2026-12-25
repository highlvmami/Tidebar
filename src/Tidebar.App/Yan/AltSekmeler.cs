using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;

namespace Tidebar.App.Yan;

/// <param name="Kimlik">Başka yerden doğrudan bu bölümü açmak için.</param>
internal sealed record AltSekme(string Kimlik, string Ad, Func<FrameworkElement> Olustur);

/// <summary>Bir sekmenin içindeki bölümler: üstte adları, altında seçili olan. Bölümün içeriği ilk seçilince kurulur.</summary>
internal sealed class AltSekmeler : DockPanel
{
    private readonly Dictionary<string, RadioButton> _dugmeler = [];

    /// <param name="sekme">Bu bölümleri taşıyan sekmenin kimliği.</param>
    public AltSekmeler(Baglam b, string sekme, params AltSekme[] bolumler)
    {
        var icerik = new ContentControl { Focusable = false };
        // Çekmecede her şey sola yaslıdır.
        var solda = (sekme.StartsWith("sag-") || sekme.StartsWith("sol-")) && !b.Ayarlar.Simdiki.EskiGorunum.Contains("panel");
        var serit = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = solda ? HorizontalAlignment.Left : HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, sekme.StartsWith("sag-") || sekme.StartsWith("sol-") ? 10 : 0) };
        var acik = new Dictionary<string, FrameworkElement>();
        foreach (var a in bolumler)
        {
            var d = new RadioButton { Content = a.Ad, Style = Arayuz.Kaynak<Style>("SekmeDugmesi"), FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"), MinWidth = 84 };
            d.SetResourceReference(Control.FontSizeProperty, "YaziKucuk");
            AutomationProperties.SetName(d, a.Ad);
            d.Checked += (_, _) =>
            {
                if (!acik.TryGetValue(a.Kimlik, out var i)) acik[a.Kimlik] = i = a.Olustur();
                icerik.Content = i;
            };
            Tasima.Bekleyince(d, () => d.IsChecked = true, Tasima.Ic);
            _dugmeler[a.Kimlik] = d;
            serit.Children.Add(d);
        }
        SetDock(serit, Dock.Top);
        Children.Add(serit);
        Children.Add(icerik);
        _dugmeler[bolumler[0].Kimlik].IsChecked = true;
        IsVisibleChanged += (_, _) => { if (IsVisible) Bak(); };
        Bak();

        void Bak() { if (b.BolumAl(sekme) is { } k && _dugmeler.TryGetValue(k, out var d)) d.IsChecked = true; }
    }
}
