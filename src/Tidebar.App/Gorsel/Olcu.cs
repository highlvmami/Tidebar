using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using Tidebar.Core;

namespace Tidebar.App.Gorsel;

/// <summary>Olcek'teki basamakları uygulamanın kaynaklarına yazar. DynamicResource kullanan her yer o anda değişir.</summary>
internal static class Olcu
{
    private static double s_yazi = 1;

    public static void Uygula(double kose, double yazi, Yogunluk yogunluk)
    {
        if (Application.Current?.Resources is not { } k) return;
        s_yazi = Olcek.YaziCarpani(yazi);
        foreach (var (ad, boyut) in Olcek.Yazilar) Koy(k, ad, Math.Round(boyut * s_yazi * 2) / 2);
        foreach (var (ad, r) in Olcek.Koseler) Koy(k, ad, new CornerRadius(r * kose));
        var b = Olcek.BoslukCarpani(yogunluk);
        Koy(k, "DolguSatir", new Thickness(8, 5 * b, 8, 5 * b));
        Koy(k, "DolguMenu", new Thickness(8, 6 * b, 8, 6 * b));
        Koy(k, "DolguDugme", new Thickness(16, 8 * b, 16, 8 * b));
        Koy(k, "DolguKart", new Thickness(12, 10 * b, 12, 10 * b));
        Koy(k, "DolguAyar", new Thickness(16, 14 * b, 16, 14 * b));
        Koy(k, "AraKart", new Thickness(0, 0, 0, 8 * b));
    }

    // Aynı değeri yeniden yazmak bütün pencereleri boşuna yeniden yerleştirir.
    private static void Koy(ResourceDictionary k, string ad, object deger) { if (!deger.Equals(k[ad])) k[ad] = deger; }

    public static T Yazi<T>(T e, double boyut) where T : FrameworkElement
    {
        if (Olcek.YaziAdi(boyut) is { } ad) e.SetResourceReference(TextElement.FontSizeProperty, ad);
        else e.SetValue(TextElement.FontSizeProperty, boyut * s_yazi);
        return e;
    }

    /// <summary>6, 10 veya 14 piksele en yakın basamak; temanın köşe ayarıyla çarpılır.</summary>
    public static Border Kose(Border b, double r)
    {
        b.SetResourceReference(Border.CornerRadiusProperty, Olcek.Koseler.MinBy(k => Math.Abs(k.Kose - r)).Ad);
        return b;
    }
}

/// <summary>Nesne kurarken kullanılan kısa yollar: <c>new TextBlock { Boy = 13 }</c>, <c>new Border { Kose = 10 }</c>.</summary>
internal static class OlcuKisayollari
{
    extension(TextBlock t) { public double Boy { set => Olcu.Yazi(t, value); } }
    extension(Control c) { public double Boy { set => Olcu.Yazi(c, value); } }
    extension(Border b) { public double Kose { set => Olcu.Kose(b, value); } }
}
