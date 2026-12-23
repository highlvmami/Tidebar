using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Tidebar.Core;
using Tidebar.Core.Ayar;
using Tidebar.App.Gorsel;

namespace Tidebar.App.Sekmeler;

/// <summary>Seçilen şehrin hava durumu. Şehir seçilmeden internete istek gitmez; sekme açılınca en çok yarım saatte bir yenilenir.</summary>
internal sealed partial class HavaIcerik : UserControl
{
    private static readonly CultureInfo Tr = Dil.Kultur;
    private readonly AyarDeposu _ayarlar;
    private bool _mesgul;

    public HavaIcerik(AyarDeposu ayarlar)
    {
        InitializeComponent();
        _ayarlar = ayarlar;
        IsVisibleChanged += async (_, _) => { if (IsVisible) await Yenile(); };
    }

    private async Task Yenile()
    {
        if (_ayarlar.Simdiki.HavaKonumu is not { } yer) { AramayiAc(Dil.C("Şehrini yaz. Yalnızca seçtiğin şehrin konumu Open-Meteo'ya gider.")); return; }
        if (HavaHizmeti.Elde(_ayarlar) is { } eldeki) Yaz(yer, eldeki);
        else { Arama.Visibility = Visibility.Collapsed; Tahmin.Visibility = Visibility.Visible; Yer.Text = yer.Ad; Durum.Text = Dil.C("Yükleniyor..."); Yay.Visibility = Visibility.Collapsed; }
        var taze = await HavaHizmeti.Tazele(_ayarlar);
        if (_ayarlar.Simdiki.HavaKonumu != yer) return;
        if (HavaHizmeti.Elde(_ayarlar) is not { } t) { Durum.Text = Dil.C("Hava durumu alınamadı"); return; }
        Yaz(yer, t);
        if (!taze) Ayrinti.Text = Dil.B($"{HavaHizmeti.Son!.Value.An.ToLocalTime():HH:mm} verisi, yenilenemedi");
    }

    private void Yaz(HavaKonumu yer, HavaTahmini t)
    {
        Arama.Visibility = Visibility.Collapsed;
        Tahmin.Visibility = Visibility.Visible;
        var (simge, ad) = HavaProtokolu.Kod(t.Kod);
        (Simge.Text, Durum.Text, Yer.Text) = (simge, ad, yer.Ad);
        Derece.Text = $"{Tam(t.Sicaklik)}°";
        Ayrinti.Text = Dil.B($"Hissedilen {Tam(t.Hissedilen)}°, nem %{t.Nem}");
        Gunler.Children.Clear();
        // Güneş saatleri gelmediyse geceyi saatten tahmin et.
        var oradaSaat = t.OradaSaat(DateTime.UtcNow).Hour;
        Sahne.Yaz(t.Kod, t.Gunler is [{ Dogus: not null }, ..] ? t.GunesYolu(DateTime.UtcNow) is null : oradaSaat is < 6 or >= 20);
        Yay.Visibility = t.Gunler is [{ Dogus: not null, Batis: not null }, ..] ? Visibility.Visible : Visibility.Collapsed;
        Yay.Yaz(t);
        foreach (var g in t.Gunler)
        {
            var (s, a) = HavaProtokolu.Kod(g.Kod);
            var kutu = new StackPanel { ToolTip = g.Yagis is { } y ? Dil.B($"{a}, yağış ihtimali %{y}") : a };
            kutu.Children.Add(new TextBlock { Text = g.Tarih == DateOnly.FromDateTime(DateTime.Now) ? Dil.C("Bugün") : g.Tarih.ToString("ddd", Tr), Boy = 11.5, Opacity = 0.8, HorizontalAlignment = HorizontalAlignment.Center });
            kutu.Children.Add(new TextBlock { Text = s, FontFamily = new FontFamily("Segoe UI Emoji"), FontSize = 18, Margin = new Thickness(0, 2, 0, 2), HorizontalAlignment = HorizontalAlignment.Center });
            kutu.Children.Add(new TextBlock { Text = $"{Tam(g.EnYuksek)}° / {Tam(g.EnDusuk)}°", Boy = 11.5, HorizontalAlignment = HorizontalAlignment.Center });
            Gunler.Children.Add(kutu);
        }
    }

    // Eksi sıfır yazılmasın.
    private static string Tam(double d) => ((int)Math.Round(d, MidpointRounding.AwayFromZero)).ToString(Tr);

    private void AramayiAc(string durum)
    {
        Tahmin.Visibility = Visibility.Collapsed;
        Arama.Visibility = Visibility.Visible;
        AramaDurumu.Text = durum;
        Sonuclar.ItemsSource = null;
    }

    private async Task Ara()
    {
        if (Sehir.Text.Trim().Length < 2 || _mesgul) return;
        _mesgul = true;
        try
        {
            AramaDurumu.Text = Dil.C("Aranıyor...");
            var json = await HavaHizmeti.Al(HavaProtokolu.AramaAdresi(Sehir.Text));
            var liste = json is null ? [] : HavaProtokolu.AramaOku(json);
            Sonuclar.ItemsSource = liste;
            AramaDurumu.Text = json is null ? Dil.C("Bağlanılamadı, internetini kontrol et") : liste.Count == 0 ? Dil.C("Bulunamadı") : Dil.C("Şehrini seç");
        }
        finally { _mesgul = false; }
    }

    private async void AraTikla(object s, RoutedEventArgs e) => await Ara();
    private async void SehirTusu(object s, KeyEventArgs e) { if (e.Key == Key.Enter) await Ara(); }

    private async void SehirSecildi(object s, RoutedEventArgs e)
    {
        var yer = (HavaKonumu)((FrameworkElement)s).DataContext;
        _ayarlar.Degistir(a => a.HavaKonumu = yer);
        await Yenile();
    }

    private void DegistirTikla(object s, RoutedEventArgs e) => AramayiAc(Dil.C("Yeni şehri yaz"));
    private void KaynakTikla(object s, RoutedEventArgs e) => Process.Start(new ProcessStartInfo(HavaProtokolu.Kaynak) { UseShellExecute = true })?.Dispose();
}
