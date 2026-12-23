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
    public static IReadOnlyList<AdaSekmesi> Olustur(Baglam baglam)
    {
        var hepsi = Hepsi(baglam);
        var gorunen = hepsi.Where(s => !baglam.Ayarlar.Simdiki.AdaGizli.Contains(s.Kimlik)).ToList();
        // Ada sekmesiz kurulamaz; hepsi kapatılınca saat kalır.
        return gorunen.Count > 0 ? gorunen : [hepsi.First(s => s.Kimlik == "saat")];
    }

    private static IReadOnlyList<AdaSekmesi> Hepsi(Baglam baglam) =>
    [
        // Özet açıksa ada onunla açılır.
        .. baglam.Sekmeler.Where(s => s.Kimlik == "ozet"),
        new("saat", Dil.C("Saat"), "\uE823", () => new SaatIcerigi(baglam)),
        .. baglam.Sekmeler.Where(s => s.Kimlik != "ozet"),
        new("hizli", Dil.C("Hızlı işlemler"), "\uE945", () => HizliIcerik(baglam)),
        new("hakkinda", Dil.C("Hakkında"), "\uE946", HakkindaIcerigi),
    ];

    private static StackPanel HizliIcerik(Baglam baglam)
    {
        var cubuk = new CheckBox { Style = (Style)Application.Current.FindResource("Anahtar") };
        AutomationProperties.SetName(cubuk, Dil.C("Windows görev çubuğunu gizle"));
        void Oku() => cubuk.IsChecked = baglam.Ayarlar.Simdiki.Moduller.GetValueOrDefault("gorev-cubugu");
        cubuk.Click += (_, _) => baglam.Ayarlar.Degistir(a => a.Moduller["gorev-cubugu"] = cubuk.IsChecked == true);

        var ayarlar = new Button { Content = Dil.C("Ayarları aç"), Style = (Style)Application.Current.FindResource("Dugme"), Margin = new Thickness(0, 14, 0, 0) };
        ayarlar.Click += (_, _) => baglam.AyarlariAc();

        DockPanel.SetDock(cubuk, Dock.Right);
        var panel = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(26, 0, 26, 0),
            Children =
            {
                new DockPanel { Children = { cubuk, new TextBlock { Text = Dil.C("Windows görev çubuğunu gizle"), VerticalAlignment = VerticalAlignment.Center } } },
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
            new TextBlock { Text = Dil.C("Acil çıkış: Ctrl+Alt+Shift+Q"), Margin = new Thickness(0, 8, 0, 0), HorizontalAlignment = HorizontalAlignment.Center },
            new TextBlock { Text = Dil.C("MIT lisansı © 2026 Muhammet Oruçoğlu"), Boy = 12, Opacity = 0.8, Margin = new Thickness(0, 8, 0, 0), HorizontalAlignment = HorizontalAlignment.Center },
        },
    };
}
