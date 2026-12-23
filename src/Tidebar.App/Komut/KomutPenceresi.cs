using System.IO;
using System.Windows;
using System.Windows.Controls;
using Tidebar.App.Ortam;
using Tidebar.App.Gizlilik;
using Tidebar.App.Yan;
using Tidebar.Core.Arama;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Komut;

/// <summary>Kullanıcının kendi komutlarını eklediği ve sildiği pencere.</summary>
internal sealed class KomutPenceresi : AracPenceresi
{
    private readonly Baglam _baglam;
    private readonly TextBox _ad = Kutu("Komutun adı, örneğin proje"), _hedef = Kutu("Uygulama, klasör veya https:// adresi");
    private readonly TextBlock _hata = Uzun("", 12.5);
    private readonly StackPanel _komutlar = new();

    public KomutPenceresi(Baglam baglam) : base("Tidebar kendi komutların", 560, 620)
    {
        _baglam = baglam;
        _hata.SetResourceReference(TextBlock.ForegroundProperty, "Uyari");
        _hata.Visibility = Visibility.Collapsed;
        Liste.Children.Add(Yazi("Kendi komutların", 20, kalin: true));
        Liste.Children.Add(Uzun("Adını arama kutusuna yazınca açılır. Adreste {} varsa komuttan sonra yazdığın metin oraya gelir: \"ders fizik\" gibi.", soluk: true));
        var ekle = Dugme("Ekle", Ekle);
        ekle.Margin = new Thickness(6, 0, 0, 0);
        Liste.Children.Add(Kart(Dikey(Ipuclu(_ad, "Komutun adı, örneğin proje"), Ipuclu(_hedef, "Uygulama, klasör veya https:// adresi"), _hata,
            Yatay(Dugme("Dosya seç", DosyaSec), Dugme("Klasör seç", KlasorSec), ekle))));
        Liste.Children.Add(_komutlar);
        Yaz();
    }

    private void Yaz()
    {
        _komutlar.Children.Clear();
        foreach (var k in _baglam.Ayarlar.Simdiki.KendiKomutlari)
            _komutlar.Children.Add(Kart(Satir(k.Ad, k.Hedef, null, null, Simge("\uE74D", $"Sil: {k.Ad}", () => { _baglam.Ayarlar.Degistir(a => a.KendiKomutlari.Remove(k)); Yaz(); }))));
        if (_komutlar.Children.Count == 0) _komutlar.Children.Add(new Gorsel.Bos("\uE756", "Henüz komutun yok. Sık açtığın bir klasöre veya siteye kısa bir ad ver."));
    }

    private void Ekle()
    {
        var (ad, hedef) = (_ad.Text.Trim(), _hedef.Text.Trim().Trim('"'));
        var hata = KendiKomutu.Denetle(ad, hedef, y => File.Exists(y) || Directory.Exists(y))
            ?? (_baglam.Ayarlar.Simdiki.KendiKomutlari.Exists(k => k.Ad.Equals(ad, StringComparison.CurrentCultureIgnoreCase)) ? "Bu adda bir komutun var" : null);
        (_hata.Text, _hata.Visibility) = (hata ?? "", hata is null ? Visibility.Collapsed : Visibility.Visible);
        if (hata is not null) return;
        _baglam.Ayarlar.Degistir(a => a.KendiKomutlari.Add(new KendiKomutu(ad, hedef)));
        _ad.Text = _hedef.Text = "";
        Yaz();
    }

    private void DosyaSec()
    {
        var d = new Microsoft.Win32.OpenFileDialog { Title = "Komutun açacağı dosya" };
        if (d.ShowDialog(this) == true) _hedef.Text = d.FileName;
    }

    private void KlasorSec()
    {
        var d = new Microsoft.Win32.OpenFolderDialog { Title = "Komutun açacağı klasör" };
        if (d.ShowDialog(this) == true) _hedef.Text = d.FolderName;
    }
}
