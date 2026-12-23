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
    private readonly TextBox _ad = Kutu(Dil.C("Komutun adı, örneğin proje")), _hedef = Kutu(Dil.C("Uygulama, klasör veya https:// adresi"));
    private readonly TextBlock _hata = Uzun("", 12.5);
    private readonly StackPanel _komutlar = new();

    public KomutPenceresi(Baglam baglam) : base(Dil.C("Tidebar kendi komutların"), 560, 620)
    {
        _baglam = baglam;
        _hata.SetResourceReference(TextBlock.ForegroundProperty, "Uyari");
        _hata.Visibility = Visibility.Collapsed;
        Liste.Children.Add(Yazi(Dil.C("Kendi komutların"), 20, kalin: true));
        Liste.Children.Add(Uzun(Dil.C("Adını arama kutusuna yazınca açılır. Adreste {} varsa komuttan sonra yazdığın metin oraya gelir: \"ders fizik\" gibi."), soluk: true));
        var ekle = Dugme(Dil.C("Ekle"), Ekle);
        ekle.Margin = new Thickness(6, 0, 0, 0);
        Liste.Children.Add(Kart(Dikey(Ipuclu(_ad, Dil.C("Komutun adı, örneğin proje")), Ipuclu(_hedef, Dil.C("Uygulama, klasör veya https:// adresi")), _hata,
            Yatay(Dugme(Dil.C("Dosya seç"), DosyaSec), Dugme(Dil.C("Klasör seç"), KlasorSec), ekle))));
        Liste.Children.Add(_komutlar);
        Yaz();
    }

    private void Yaz()
    {
        _komutlar.Children.Clear();
        foreach (var k in _baglam.Ayarlar.Simdiki.KendiKomutlari)
            _komutlar.Children.Add(Kart(Satir(k.Ad, k.Hedef, null, null, Simge("\uE74D", Dil.B($"Sil: {k.Ad}"), () => { _baglam.Ayarlar.Degistir(a => a.KendiKomutlari.Remove(k)); Yaz(); }))));
        if (_komutlar.Children.Count == 0) _komutlar.Children.Add(new Gorsel.Bos("\uE756", Dil.C("Henüz komutun yok. Sık açtığın bir klasöre veya siteye kısa bir ad ver.")));
    }

    private void Ekle()
    {
        var (ad, hedef) = (_ad.Text.Trim(), _hedef.Text.Trim().Trim('"'));
        var hata = KendiKomutu.Denetle(ad, hedef, y => File.Exists(y) || Directory.Exists(y))
            ?? (_baglam.Ayarlar.Simdiki.KendiKomutlari.Exists(k => k.Ad.Equals(ad, StringComparison.CurrentCultureIgnoreCase)) ? Dil.C("Bu adda bir komutun var") : null);
        (_hata.Text, _hata.Visibility) = (hata ?? "", hata is null ? Visibility.Collapsed : Visibility.Visible);
        if (hata is not null) return;
        _baglam.Ayarlar.Degistir(a => a.KendiKomutlari.Add(new KendiKomutu(ad, hedef)));
        _ad.Text = _hedef.Text = "";
        Yaz();
    }

    private void DosyaSec()
    {
        var d = new Microsoft.Win32.OpenFileDialog { Title = Dil.C("Komutun açacağı dosya") };
        if (d.ShowDialog(this) == true) _hedef.Text = d.FileName;
    }

    private void KlasorSec()
    {
        var d = new Microsoft.Win32.OpenFolderDialog { Title = Dil.C("Komutun açacağı klasör") };
        if (d.ShowDialog(this) == true) _hedef.Text = d.FolderName;
    }
}
