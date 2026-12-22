using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using Tidebar.App.Gorsel;
using Tidebar.Native;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Yan;

/// <summary>Tidebar'ın başlıklı pencereleri: kurallar, istatistik, ağ gibi. Her türden aynı anda bir tane açılır.</summary>
internal abstract class AracPenceresi : Window
{
    private static readonly Dictionary<Type, AracPenceresi> Acik = [];
    protected StackPanel Liste { get; } = new() { Margin = new Thickness(20, 14, 20, 20) };

    protected AracPenceresi(string ad, double en, double boy)
    {
        (Title, Width, Height, MinWidth, MinHeight, WindowStartupLocation, FontSize) = (ad, en, boy, 380, 320, WindowStartupLocation.CenterScreen, 13);
        SetResourceReference(BackgroundProperty, "Zemin");
        SetResourceReference(ForegroundProperty, "Metin");
        SetBinding(FontFamilyProperty, new System.Windows.Data.Binding(nameof(Palet.Yazi)) { Source = Palet.Tek });
        SourceInitialized += (_, _) => Pencere.KoyuBaslik(new WindowInteropHelper(this).Handle);
        PreviewKeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Escape) Close(); };
        Content = Kaydir(Liste);
        Closed += (_, _) => Acik.Remove(GetType());
    }

    public static void Goster<T>(Func<T> kur) where T : AracPenceresi
    {
        if (!Acik.TryGetValue(typeof(T), out var p)) { Acik[typeof(T)] = p = kur(); p.Show(); }
        if (p.WindowState == WindowState.Minimized) p.WindowState = WindowState.Normal;
        // Köşe veya kuraldan açılınca Windows öne geçirmeye izin vermez; pencere en azından diğerlerinin üstüne çıksın.
        p.Topmost = true;
        p.Topmost = false;
        p.Activate();
    }

    /// <summary>Pencerelerde açıklama ile altındaki kart arasında boşluk bırakır.</summary>
    protected static TextBlock Uzun(string metin, double boyut = 12.5, bool soluk = false)
    {
        var y = Arayuz.Uzun(metin, boyut, soluk);
        y.Margin = new Thickness(0, 3, 0, 9);
        return y;
    }

    public static ComboBox Secim(IEnumerable<string> adlar, string ad, double en = double.NaN)
    {
        var c = new ComboBox { ItemsSource = adlar.ToList(), SelectedIndex = 0, Width = en, Margin = new Thickness(0, 0, 6, 6), MinHeight = 32, VerticalContentAlignment = VerticalAlignment.Center };
        System.Windows.Automation.AutomationProperties.SetName(c, ad);
        return c;
    }
}
