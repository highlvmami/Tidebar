using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Tidebar.Core;

namespace Tidebar.App.Sekmeler;

internal sealed partial class HesapIcerik : UserControl
{
    private static readonly string Ornek = Dil.C("Örnek: 12,5*4   200+%18   5 km mil   98 F C");

    public HesapIcerik()
    {
        InitializeComponent();
        Yenile();
    }

    private void Yenile()
    {
        var s = Hesap.Coz(Yazi.Text);
        Sonuc.Text = s ?? "";
        Kopyala.IsEnabled = s is not null;
        Aciklama.Text = Ornek;
    }

    private void KopyalaSonuc()
    {
        // Binlik noktaları başka programlarda ondalık sanılabilir.
        if (Sonuc.Text.Length > 0) Aciklama.Text = Pano.Yaz(Sonuc.Text.Replace(".", "")) ? Dil.C("Sonuç kopyalandı") : Dil.C("Pano meşgul, yeniden dene");
    }

    private void YaziDegisti(object s, TextChangedEventArgs e) => Yenile();
    private void KopyalaTikla(object s, RoutedEventArgs e) => KopyalaSonuc();
    private void Tus(object s, KeyEventArgs e) { if (e.Key == Key.Enter) KopyalaSonuc(); }
}
