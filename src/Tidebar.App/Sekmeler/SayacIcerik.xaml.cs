using System.Windows;
using System.Windows.Controls;
using Tidebar.Core;

namespace Tidebar.App.Sekmeler;

internal sealed partial class SayacIcerik : UserControl
{
    private readonly SayacHizmeti _hizmet;

    public SayacIcerik(SayacHizmeti hizmet)
    {
        InitializeComponent();
        _hizmet = hizmet;
        IsVisibleChanged += (_, _) =>
        {
            _hizmet.Degisti -= Yaz;
            if (!IsVisible) return;
            _hizmet.Degisti += Yaz;
            Yaz();
        };
        Unloaded += (_, _) => _hizmet.Degisti -= Yaz;
    }

    private void Yaz()
    {
        var s = _hizmet.Sayac;
        Sure.Text = s.Yazi;
        foreach (RadioButton d in Turler.Children)
        {
            d.IsChecked = Enum.Parse<SayacTuru>((string)d.Tag) == s.Tur;
            d.IsEnabled = !s.Calisiyor;
        }
        Azalt.Visibility = Artir.Visibility = s.Tur == SayacTuru.GeriSayim && !s.Calisiyor ? Visibility.Visible : Visibility.Hidden;
        Atla.Visibility = s.Tur == SayacTuru.Pomodoro ? Visibility.Visible : Visibility.Collapsed;
        Baslat.Content = s.Calisiyor ? "Duraklat" : s.Duraklatildi ? "Sürdür" : "Başlat";
        Sifirla.IsEnabled = s.Calisiyor || s.Duraklatildi;
        Aciklama.Text = s.Tur switch
        {
            SayacTuru.Pomodoro => $"{SayacHizmeti.AsamaAdi(s.Asama)} · {s.BitenOdak} odak tamamlandı",
            SayacTuru.GeriSayim => "Süre dolunca haber verir",
            _ => "Geçen süre",
        };
    }

    private void TurTikla(object o, RoutedEventArgs e) => _hizmet.Yap(s => s.TurSec(Enum.Parse<SayacTuru>((string)((RadioButton)o).Tag)));
    private void AzaltTikla(object o, RoutedEventArgs e) => _hizmet.Yap(s => s.DakikaDegistir(-1));
    private void ArtirTikla(object o, RoutedEventArgs e) => _hizmet.Yap(s => s.DakikaDegistir(5));
    private void BaslatTikla(object o, RoutedEventArgs e) => _hizmet.Yap(s => s.BaslatDuraklat());
    private void SifirlaTikla(object o, RoutedEventArgs e) => _hizmet.Yap(s => s.Sifirla());
    private void AtlaTikla(object o, RoutedEventArgs e) => _hizmet.Yap(s => s.Atla());
}
