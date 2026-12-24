using System.Windows;
using System.Windows.Controls;
using Tidebar.Core;

namespace Tidebar.App.Sekmeler;

internal sealed partial class PanoIcerik : UserControl
{
    private sealed record Oge(string Metin, string Ozet);
    private readonly PanoGecmisi _gecmis;

    public PanoIcerik(PanoGecmisi gecmis)
    {
        InitializeComponent();
        _gecmis = gecmis;
        IsVisibleChanged += (_, _) =>
        {
            _gecmis.Degisti -= Yaz;
            if (!IsVisible) return;
            _gecmis.Degisti += Yaz;
            Yaz();
        };
        Unloaded += (_, _) => _gecmis.Degisti -= Yaz;
    }

    private void Yaz()
    {
        Liste.ItemsSource = _gecmis.Ogeler.Select(m => new Oge(m, PanoGecmisi.Ozet(m))).ToList();
        Temizle.IsEnabled = _gecmis.Ogeler.Count > 0;
        Durum.Text = _gecmis.Ogeler.Count > 0 ? Dil.C("Yeniden kopyalamak için tıkla") : Dil.C("Kopyaladığın metinler burada görünür");
    }

    private void OgeYuklendi(object s, RoutedEventArgs e)
    {
        var d = (Button)s;
        if (d.Tag is not null) return;
        d.Tag = true;
        // Panodan kopya gider, geçmiş yerinde kalır.
        Gorsel.Tasima.Kaynak(d, () => (d.DataContext as Oge)?.Metin, null);
    }

    private void KopyalaTikla(object s, RoutedEventArgs e) =>
        Durum.Text = Pano.Yaz(((Oge)((Button)s).DataContext).Metin) ? Dil.C("Kopyalandı") : Dil.C("Pano meşgul, yeniden dene");

    private void SilTikla(object s, RoutedEventArgs e) => _gecmis.Sil(((Oge)((Button)s).DataContext).Metin);
    private void TemizleTikla(object s, RoutedEventArgs e) => _gecmis.Temizle();
}
