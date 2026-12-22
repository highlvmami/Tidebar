using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Tidebar.Core.Guncelleme;
using Tidebar.Native;

namespace Tidebar.App.Pencereler;

/// <summary>Sürüm notları: güncellemeden sonra "Yenilikler", ayarlardan bütün geçmiş. Notlar uygulamanın içindedir, internet gerekmez.</summary>
internal sealed class NotlarPenceresi : Window
{
    private static readonly Lazy<IReadOnlyList<SurumNotu>> Hepsi = new(() =>
    {
        using var akis = typeof(NotlarPenceresi).Assembly.GetManifestResourceStream("CHANGELOG.md")!;
        return SurumNotlari.Coz(new StreamReader(akis).ReadToEnd());
    });

    public static IReadOnlyList<SurumNotu> Notlar => Hepsi.Value;

    public NotlarPenceresi(string baslik, IReadOnlyList<SurumNotu> notlar)
    {
        Title = baslik;
        Width = 480;
        MaxHeight = 620;
        MinHeight = 200;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = (Brush)FindResource("Zemin");
        Foreground = (Brush)FindResource("Metin");
        FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
        FontSize = 14;
        UseLayoutRounding = true;

        var liste = new StackPanel { Margin = new Thickness(24, 20, 24, 20) };
        Ekle(baslik, 22, FontWeights.SemiBold, new Thickness(0, 0, 0, 12));
        if (notlar.Count == 0) Ekle("Henüz yayımlanmış sürüm notu yok.", 14, FontWeights.Normal, default);
        foreach (var n in notlar)
        {
            Ekle($"{n.Surum}   {n.Tarih}", 16, FontWeights.SemiBold, new Thickness(0, 10, 0, 4));
            foreach (var b in n.Bolumler)
            {
                Ekle(b.Baslik, 13, FontWeights.SemiBold, new Thickness(0, 8, 0, 2), "Vurgu");
                foreach (var m in b.Maddeler) Ekle("•  " + m, 13.5, FontWeights.Normal, new Thickness(0, 3, 0, 3));
            }
        }
        var tamam = new Button { Content = "Tamam", Style = (Style)FindResource("Dugme"), IsDefault = true, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(24, 0, 24, 20) };
        tamam.Click += (_, _) => Close();
        DockPanel.SetDock(tamam, Dock.Bottom);
        Content = new DockPanel { Children = { tamam, new ScrollViewer { Content = liste, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } } };
        KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };

        void Ekle(string metin, double boyut, FontWeight kalinlik, Thickness bosluk, string renk = "Metin") => liste.Children.Add(new TextBlock
        {
            Text = metin, FontSize = boyut, FontWeight = kalinlik, Margin = bosluk, TextWrapping = TextWrapping.Wrap, Foreground = (Brush)FindResource(renk),
        });
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        Pencere.KoyuBaslik(new WindowInteropHelper(this).Handle);
    }
}
