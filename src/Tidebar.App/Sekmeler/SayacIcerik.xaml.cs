using System.Windows;
using System.Windows.Controls;
using Tidebar.Core;

namespace Tidebar.App.Sekmeler;

internal sealed partial class SayacIcerik : UserControl
{
    private readonly SayacHizmeti _hizmet;
    private bool _alarmda, _yaziyor;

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
        // Seçimi yazarken gelen Checked olayı kullanıcının seçimi sayılmaz.
        _yaziyor = true;
        try { Doldur(_hizmet.Sayac); }
        finally { _yaziyor = false; }
    }

    private void Doldur(Sayac s)
    {
        Sure.Text = s.Yazi;
        AlarmTuru.IsChecked = _alarmda;
        SayacAlani.Visibility = _alarmda ? Visibility.Collapsed : Visibility.Visible;
        AlarmAlani.Visibility = _alarmda ? Visibility.Visible : Visibility.Collapsed;
        AlarmKapat.IsEnabled = s.AlarmYerel is not null;
        AlarmDurumu.Text = s.AlarmYerel is { } a ? $"{(a.Date == DateTime.Today ? "Bugün" : "Yarın")} {a:HH:mm} için kurulu" : "Kurulu alarm yok";
        foreach (var d in Turler.Children.OfType<RadioButton>().Where(d => d.Tag is not null))
        {
            d.IsChecked = !_alarmda && Enum.Parse<SayacTuru>((string)d.Tag) == s.Tur;
            // Çalışan sayacın türü değişmez ama alarmdan ona geri dönülebilir.
            d.IsEnabled = !s.Calisiyor || Enum.Parse<SayacTuru>((string)d.Tag) == s.Tur;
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

    private void TurTikla(object o, RoutedEventArgs e) { if (_yaziyor) return; _alarmda = false; _hizmet.Yap(s => s.TurSec(Enum.Parse<SayacTuru>((string)((RadioButton)o).Tag))); }
    private void AlarmTuruTikla(object o, RoutedEventArgs e) { if (_yaziyor) return; _alarmda = true; Yaz(); }
    private void AlarmTusu(object o, System.Windows.Input.KeyEventArgs e) { if (e.Key == System.Windows.Input.Key.Enter) AlarmKur(); }
    private void AlarmKurTikla(object o, RoutedEventArgs e) => AlarmKur();
    private void AlarmKapatTikla(object o, RoutedEventArgs e) => _hizmet.Yap(s => s.AlarmIptal());

    private void AlarmKur()
    {
        var oldu = false;
        _hizmet.Yap(s => oldu = s.AlarmKur(AlarmSaati.Text));
        if (oldu) AlarmSaati.Clear(); else AlarmDurumu.Text = "Saati 07:30 gibi yaz";
    }
    private void AzaltTikla(object o, RoutedEventArgs e) => _hizmet.Yap(s => s.DakikaDegistir(-1));
    private void ArtirTikla(object o, RoutedEventArgs e) => _hizmet.Yap(s => s.DakikaDegistir(5));
    private void BaslatTikla(object o, RoutedEventArgs e) => _hizmet.Yap(s => s.BaslatDuraklat());
    private void SifirlaTikla(object o, RoutedEventArgs e) => _hizmet.Yap(s => s.Sifirla());
    private void AtlaTikla(object o, RoutedEventArgs e) => _hizmet.Yap(s => s.Atla());
}
