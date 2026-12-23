using System.Windows;
using System.Windows.Controls;
using Tidebar.Core;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Sekmeler;

internal sealed partial class SayacIcerik : UserControl
{
    private readonly SayacHizmeti _hizmet;
    private enum Alan { Sayac, Alarm, Adli }
    private Alan _alan;
    private bool _yaziyor;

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
        AdliMetin.TextChanged += (_, _) => AdliIpucu.Visibility = AdliMetin.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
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
        (AlarmTuru.IsChecked, AdliTuru.IsChecked) = (_alan == Alan.Alarm, _alan == Alan.Adli);
        foreach (var (alan, p) in ((Alan, FrameworkElement)[])[(Alan.Sayac, SayacAlani), (Alan.Alarm, AlarmAlani), (Alan.Adli, AdliAlani)]) p.Visibility = _alan == alan ? Visibility.Visible : Visibility.Collapsed;
        // Odak ilerledikçe su yükselir, molada çekilir.
        var gecen = s.Sure > TimeSpan.Zero ? 1 - s.Deger / s.Sure : 0;
        Su.Yaz(_alan != Alan.Sayac || s.Tur == SayacTuru.Kronometre || !s.Calisiyor && !s.Duraklatildi ? 0 : s.Tur == SayacTuru.Pomodoro && s.Asama != PomodoroAsamasi.Odak ? 1 - gecen : gecen, s.Calisiyor);
        if (_alan == Alan.Adli) AdlilariYaz();
        AlarmKapat.IsEnabled = s.AlarmYerel is not null;
        AlarmDurumu.Text = s.AlarmYerel is { } a ? Dil.B($"{(a.Date == DateTime.Today ? Dil.C("Bugün") : Dil.C("Yarın"))} {a:HH:mm} için kurulu") : Dil.C("Kurulu alarm yok");
        foreach (var d in Turler.Children.OfType<RadioButton>().Where(d => d.Tag is not null))
        {
            d.IsChecked = _alan == Alan.Sayac && Enum.Parse<SayacTuru>((string)d.Tag) == s.Tur;
            // Çalışan sayacın türü değişmez ama alarmdan ona geri dönülebilir.
            d.IsEnabled = !s.Calisiyor || Enum.Parse<SayacTuru>((string)d.Tag) == s.Tur;
        }
        Azalt.Visibility = Artir.Visibility = s.Tur == SayacTuru.GeriSayim && !s.Calisiyor ? Visibility.Visible : Visibility.Hidden;
        Atla.Visibility = s.Tur == SayacTuru.Pomodoro ? Visibility.Visible : Visibility.Collapsed;
        Baslat.Content = s.Calisiyor ? Dil.C("Duraklat") : s.Duraklatildi ? Dil.C("Sürdür") : Dil.C("Başlat");
        Sifirla.IsEnabled = s.Calisiyor || s.Duraklatildi;
        Aciklama.Text = s.Tur switch
        {
            SayacTuru.Pomodoro => Dil.B($"{SayacHizmeti.AsamaAdi(s.Asama)} · {s.BitenOdak} odak tamamlandı"),
            SayacTuru.GeriSayim => Dil.C("Süre dolunca haber verir"),
            _ => Dil.C("Geçen süre"),
        };
    }

    private void TurTikla(object o, RoutedEventArgs e) { if (_yaziyor) return; _alan = Alan.Sayac; _hizmet.Yap(s => s.TurSec(Enum.Parse<SayacTuru>((string)((RadioButton)o).Tag))); }
    private void AlarmTuruTikla(object o, RoutedEventArgs e) { if (_yaziyor) return; _alan = Alan.Alarm; Yaz(); }
    private void AdliTuruTikla(object o, RoutedEventArgs e) { if (_yaziyor) return; _alan = Alan.Adli; Yaz(); }

    private void AdliTusu(object o, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key != System.Windows.Input.Key.Enter) return;
        e.Handled = true;
        if (_hizmet.AdliEkle(AdliMetin.Text)) { AdliMetin.Clear(); AdliIpucu.Text = Dil.C("Adı ve süresi, örneğin çay 5"); }
        else { AdliMetin.Clear(); AdliIpucu.Text = _hizmet.Adlilar.Count >= AdliSayaclar.EnCok ? Dil.C("En çok 12 sayaç çalışır") : Dil.C("Süresini de yaz: çay 5, ödev 1 saat 20 dk"); }
    }

    private void AdlilariYaz()
    {
        var simdi = DateTime.UtcNow;
        var sirali = _hizmet.Adlilar.OrderBy(s => s.Bitis).ToList();
        // Her saniye yalnızca yazı değişir; satırlar liste değişince yeniden kurulur.
        if (!sirali.SequenceEqual(AdliListe.Children.OfType<FrameworkElement>().Select(x => x.Tag as AdliSayac)))
        {
            AdliListe.Children.Clear();
            foreach (var s in sirali)
            {
                var satir = new DockPanel { Tag = s, Margin = new Thickness(4, 1, 0, 1) };
                var (sil, kalan, ad) = (Simge("\uE711", Dil.B($"Durdur: {s.Ad}"), () => _hizmet.AdliSil(s), 26), Yazi("", 15, kalin: true), Yazi(s.Ad, 13));
                kalan.Margin = new Thickness(10, 0, 8, 0);
                DockPanel.SetDock(sil, Dock.Right);
                DockPanel.SetDock(kalan, Dock.Right);
                satir.Children.Add(sil);
                satir.Children.Add(kalan);
                satir.Children.Add(ad);
                AdliListe.Children.Add(satir);
            }
        }
        foreach (DockPanel d in AdliListe.Children) ((TextBlock)d.Children[1]).Text = Sayac.Bicim(((AdliSayac)d.Tag).Bitis - simdi, yukari: true);
    }

    private void AlarmTusu(object o, System.Windows.Input.KeyEventArgs e) { if (e.Key == System.Windows.Input.Key.Enter) AlarmKur(); }
    private void AlarmKurTikla(object o, RoutedEventArgs e) => AlarmKur();
    private void AlarmKapatTikla(object o, RoutedEventArgs e) => _hizmet.Yap(s => s.AlarmIptal());

    private void AlarmKur()
    {
        var oldu = false;
        _hizmet.Yap(s => oldu = s.AlarmKur(AlarmSaati.Text));
        if (oldu) AlarmSaati.Clear(); else AlarmDurumu.Text = Dil.C("Saati 07:30 gibi yaz");
    }
    private void AzaltTikla(object o, RoutedEventArgs e) => _hizmet.Yap(s => s.DakikaDegistir(-1));
    private void ArtirTikla(object o, RoutedEventArgs e) => _hizmet.Yap(s => s.DakikaDegistir(5));
    private void BaslatTikla(object o, RoutedEventArgs e) => _hizmet.Yap(s => s.BaslatDuraklat());
    private void SifirlaTikla(object o, RoutedEventArgs e) => _hizmet.Yap(s => s.Sifirla());
    private void AtlaTikla(object o, RoutedEventArgs e) => _hizmet.Yap(s => s.Atla());
}
