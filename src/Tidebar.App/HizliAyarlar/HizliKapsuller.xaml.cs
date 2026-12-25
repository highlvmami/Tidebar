using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Tidebar.Native;

namespace Tidebar.App.HizliAyarlar;

/// <summary>Hızlı ayarların kapsüllü görünümü: açık anahtar vurgu rengiyle dolar.</summary>
internal sealed partial class HizliKapsuller : UserControl
{
    private readonly HizliModel _model;
    private readonly Ortam.Baglam _b;
    private readonly Action _kapan;

    public HizliKapsuller(Ortam.Baglam b, Action kapan)
    {
        (_model, _b, _kapan) = (new(b), b, kapan);
        InitializeComponent();
        DataContext = _model;
        var a = b.Ayarlar.Simdiki;
        bool Acik(string k) => !a.HizliGizli.Contains(k);
        if (!Acik("baglanti")) { Anahtarlar.Children.Remove(Wifi); Anahtarlar.Children.Remove(Bluetooth); }
        if (!Acik("hafif")) { Anahtarlar.Children.Remove(Hafif); Anahtarlar.Children.Remove(Odak); }
        else if (Yerlesim("hafif") < Yerlesim("baglanti")) { Anahtarlar.Children.Remove(Hafif); Anahtarlar.Children.Remove(Odak); Anahtarlar.Children.Insert(0, Hafif); Anahtarlar.Children.Insert(1, Odak); }
        if (!Acik("ses")) Duzeyler.Visibility = Sesler.Visibility = Visibility.Collapsed;
        else if (Yerlesim("ses") < Math.Min(Yerlesim("baglanti"), Yerlesim("hafif"))) { Bolumler.Children.Remove(Duzeyler); Bolumler.Children.Insert(0, Duzeyler); }
        if (!Acik("pil") || PilBilgisi.Kisa() is null) Pil.Visibility = Visibility.Collapsed;
        int Yerlesim(string k) => Core.Yerlesim.Hizli(a).IndexOf(k);
    }

    /// <summary>Ayrı kapsül olarak çizilecek öğeler.</summary>
    public IEnumerable<FrameworkElement> Kapsuller => [Wifi, Bluetooth, Hafif, Odak, Ses, ParlaklikKaydirici, Karistirici, Pil, Sesler, Ayarlar];

    public Task Yenile() => _model.Yenile(SesKaydirici.IsMouseCaptured || ParlaklikKaydirici.IsMouseCaptured);

    private void HafifTikla(object s, RoutedEventArgs e) => _model.Hafif.Cevir();
    private void OdakTikla(object s, RoutedEventArgs e) => _model.Odak.Cevir();
    private void SessizTikla(object s, RoutedEventArgs e) => _model.SessizCevir();

    private async void RadyoTikla(object s, RoutedEventArgs e)
    {
        var d = (Button)s;
        d.IsEnabled = false;
        try { await _model.Cevir((RadyoDugmesi)d.DataContext); }
        finally { d.IsEnabled = true; }
    }

    private void SeslerTikla(object s, RoutedEventArgs e)
    {
        Karistirici.Child ??= new Sekmeler.SesIcerik();
        Karistirici.Visibility = Karistirici.IsVisible ? Visibility.Collapsed : Visibility.Visible;
    }

    private void AyarTikla(object s, RoutedEventArgs e)
    {
        var m = new ContextMenu { PlacementTarget = (UIElement)s, Placement = PlacementMode.Top };
        if (!_b.Ayarlar.Simdiki.HizliGizli.Contains("kisayol"))
        {
            Ekle(Dil.C("Wi-Fi ağları"), () => Ac("ms-availablenetworks:"));
            Ekle(Dil.C("Bluetooth aygıtları"), () => Ac("ms-settings:bluetooth"));
            Ekle(Dil.C("Ses aygıtları"), () => Ac("ms-settings:sound"));
            Ekle(Dil.C("Gece ışığı"), () => Ac("ms-settings:nightlight"));
            Ekle(Dil.C("Güç ayarları"), () => Ac("ms-settings:powersleep"));
            Ekle(Dil.C("Windows'un paneli"), () => Kabuk.WindowsTusu('A'));
            m.Items.Add(new Separator());
        }
        Ekle(Dil.C("Tidebar ayarları"), () => _b.AyarBolumuAc("genel"));
        m.IsOpen = true;
        void Ekle(string ad, Action yap) => DockAlani.DockEkleri.Ekle(m, ad, () => { _kapan(); yap(); });
    }

    private static void Ac(string adres)
    {
        try { Process.Start(new ProcessStartInfo(adres) { UseShellExecute = true })?.Dispose(); }
        // Bu Windows sürümünde o sayfa yoksa genel ayarlar açılır.
        catch (Win32Exception) { Kabuk.WindowsTusu('I'); }
    }
}
