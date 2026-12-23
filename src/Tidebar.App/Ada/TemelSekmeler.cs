using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.App.Gorsel;

namespace Tidebar.App.Ada;

/// <summary>Adanın her zaman duran sekmeleri ve modüllerin eklediği sekmeler.</summary>
internal static class TemelSekmeler
{
    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    public static IReadOnlyList<AdaSekmesi> Olustur(Baglam baglam) =>
    [
        new("saat", "Saat", "\uE823", SaatIcerigi),
        .. baglam.Sekmeler,
        new("hizli", "Hızlı işlemler", "\uE945", () => HizliIcerik(baglam)),
        new("hakkinda", "Hakkında", "\uE946", HakkindaIcerigi),
    ];

    private static StackPanel SaatIcerigi()
    {
        var saat = new TextBlock { Boy = 46, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center };
        var tarih = new TextBlock { Boy = 14, Opacity = 0.85, HorizontalAlignment = HorizontalAlignment.Center };
        void Yenile()
        {
            var n = DateTime.Now;
            saat.Text = n.ToString("HH:mm", Turkce);
            tarih.Text = n.ToString("d MMMM yyyy, dddd", Turkce);
        }
        var panel = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { saat, tarih } };
        panel.Loaded += (_, _) => Saat.Dakika += Yenile;
        panel.Unloaded += (_, _) => Saat.Dakika -= Yenile;
        return panel;
    }

    private static StackPanel HizliIcerik(Baglam baglam)
    {
        var cubuk = new CheckBox { Style = (Style)Application.Current.FindResource("Anahtar") };
        AutomationProperties.SetName(cubuk, "Windows görev çubuğunu gizle");
        void Oku() => cubuk.IsChecked = baglam.Ayarlar.Simdiki.Moduller.GetValueOrDefault("gorev-cubugu");
        cubuk.Click += (_, _) => baglam.Ayarlar.Degistir(a => a.Moduller["gorev-cubugu"] = cubuk.IsChecked == true);

        var ayarlar = new Button { Content = "Ayarları aç", Style = (Style)Application.Current.FindResource("Dugme"), Margin = new Thickness(0, 14, 0, 0) };
        ayarlar.Click += (_, _) => baglam.AyarlariAc();

        DockPanel.SetDock(cubuk, Dock.Right);
        var panel = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(26, 0, 26, 0),
            Children =
            {
                new DockPanel { Children = { cubuk, new TextBlock { Text = "Windows görev çubuğunu gizle", VerticalAlignment = VerticalAlignment.Center } } },
                ayarlar,
            },
        };
        panel.Loaded += (_, _) => { Oku(); baglam.Ayarlar.Degisti += Oku; };
        panel.Unloaded += (_, _) => baglam.Ayarlar.Degisti -= Oku;
        return panel;
    }

    private static StackPanel HakkindaIcerigi() => new()
    {
        VerticalAlignment = VerticalAlignment.Center,
        HorizontalAlignment = HorizontalAlignment.Center,
        Children =
        {
            new TextBlock { Text = $"{UygulamaBilgisi.Ad} {UygulamaBilgisi.Surum}", Boy = 20, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center },
            new TextBlock { Text = "Acil çıkış: Ctrl+Alt+Shift+Q", Margin = new Thickness(0, 8, 0, 0), HorizontalAlignment = HorizontalAlignment.Center },
            new TextBlock { Text = "MIT lisansı © 2026 Muhammet Oruçoğlu", Boy = 12, Opacity = 0.8, Margin = new Thickness(0, 8, 0, 0), HorizontalAlignment = HorizontalAlignment.Center },
        },
    };
}
