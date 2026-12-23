using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace Tidebar.App.Sekmeler;

internal sealed partial class TelefonIcerik : UserControl
{
    private readonly TelefonHizmeti _hizmet;
    private string? _hata;

    public TelefonIcerik(TelefonHizmeti hizmet)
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
        var adres = _hizmet.Adres;
        Kod.Source = adres is null ? null : QrIcerik.Ciz(adres);
        KodKutusu.Visibility = adres is null ? Visibility.Collapsed : Visibility.Visible;
        AcKapat.Content = adres is null ? Dil.C("Başlat") : Dil.C("Kapat");
        Baslik.Text = adres is null ? Dil.C("Telefondan dosya al") : Dil.C("Bağlantı açık");
        Aciklama.Text = _hata ?? (adres is null
            ? Dil.C("Telefon ve bilgisayar aynı Wi-Fi'da olmalı. Yalnızca evindeki gibi güvendiğin bir ağda kullan, aktarım şifreli değil.")
            : Dil.B($"Kodu telefonun kamerasıyla okut. Windows güvenlik duvarı sorarsa izin ver. {TelefonHizmeti.AcikKalmaDakikasi} dakika dosya gelmezse kendiliğinden kapanır."));
        Son.Text = _hizmet.SonDosya is { } s ? Dil.B($"Son gelen: {Path.GetFileName(s)}") : "";
        KlasorDugmesi.Visibility = _hizmet.SonDosya is null ? Visibility.Collapsed : Visibility.Visible;
    }

    private void AcKapatTikla(object s, RoutedEventArgs e)
    {
        _hata = null;
        if (_hizmet.Adres is null) _hata = _hizmet.Ac(); else _hizmet.Kapat();
        Yaz();
    }

    private void KlasorTikla(object s, RoutedEventArgs e)
    {
        try { Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{_hizmet.SonDosya}\""))?.Dispose(); }
        catch (Win32Exception) { Son.Text = Dil.C("Klasör açılamadı"); }
    }
}
