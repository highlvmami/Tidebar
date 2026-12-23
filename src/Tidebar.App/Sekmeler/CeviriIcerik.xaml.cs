using System.Windows;
using System.Windows.Controls;
using Tidebar.App.YapayZeka;
using Tidebar.Core.YapayZeka;

namespace Tidebar.App.Sekmeler;

/// <summary>Kullanıcının kendi Gemini anahtarıyla çeviri. Metin yalnızca düğmeye basınca gider.</summary>
internal sealed partial class CeviriIcerik : UserControl
{
    private readonly GeminiHizmeti _gemini;

    public CeviriIcerik(GeminiHizmeti gemini)
    {
        InitializeComponent();
        _gemini = gemini;
        IsVisibleChanged += (_, _) => { if (IsVisible && Dugmeler.IsEnabled) Durum.Text = Hazir(); };
    }

    private string Hazir() => _gemini.AnahtarVar ? Dil.C("Düğmeye basınca metin Gemini'ye gider") : Dil.C("Önce sağ kenardaki panelden Gemini anahtarını ekle");

    private async Task Cevir(GeminiIsi i)
    {
        Dugmeler.IsEnabled = Kopyala.IsEnabled = false;
        Durum.Text = Dil.C("Çevriliyor...");
        try
        {
            var (tamam, metin) = await _gemini.Calistir(i, Yazi.Text, Dil.C("Ada"));
            Sonuc.Text = tamam ? metin : "";
            Kopyala.IsEnabled = tamam;
            Durum.Text = tamam ? Hazir() : metin;
        }
        finally { Dugmeler.IsEnabled = true; }
    }

    private async void TurkceTikla(object s, RoutedEventArgs e) => await Cevir(GeminiProtokolu.Turkceye);
    private async void IngilizceTikla(object s, RoutedEventArgs e) => await Cevir(GeminiProtokolu.Ingilizceye);
    private void KopyalaTikla(object s, RoutedEventArgs e) => Durum.Text = Pano.Yaz(Sonuc.Text) ? Dil.C("Kopyalandı") : Dil.C("Pano meşgul, yeniden dene");
}
