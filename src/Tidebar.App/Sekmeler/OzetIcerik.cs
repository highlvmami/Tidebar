using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Tidebar.App.Ortam;
using Tidebar.Core;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Sekmeler;

/// <summary>
/// Adanın ilk sayfası: solda gün, sağda hava, altında sıradaki ders, iş ve yakın sınav. Boş olan satır hiç yer tutmaz.
/// Çalan şarkı burada yoktur, adanın sol kapsülünde zaten yazar.
/// </summary>
internal sealed class OzetIcerik : StackPanel
{
    private const int YakinGun = 14;
    private static readonly CultureInfo Tr = Dil.Kultur;
    private readonly Baglam _b;
    private readonly TextBlock _gun = Yazi("", 28, kalin: true), _tarih = Yazi("", 13, soluk: true),
        _derece = Yazi("", 28, kalin: true), _hava = Yazi("", 13, soluk: true), _havaSimgesi = Isaret("", 22);
    private readonly Button _tarihDugmesi, _havaDugmesi;
    private readonly StackPanel _satirlar = new() { Margin = new Thickness(0, 12, 0, 0) };

    public OzetIcerik(Baglam b)
    {
        _b = b;
        (VerticalAlignment, Margin) = (VerticalAlignment.Center, new Thickness(14, 6, 14, 6));
        _hava.HorizontalAlignment = _derece.HorizontalAlignment = HorizontalAlignment.Right;
        _havaSimgesi.Margin = new Thickness(0, 2, 10, 0);
        var ust = Yatay(_havaSimgesi, _derece);
        ust.HorizontalAlignment = HorizontalAlignment.Right;
        _tarihDugmesi = Dugmesi(Dikey(_gun, _tarih), () => b.SekmeIste("takvim"));
        _havaDugmesi = Dugmesi(Dikey(ust, _hava), () => b.SekmeIste("hava"));
        DockPanel.SetDock(_havaDugmesi, Dock.Right);
        _tarihDugmesi.HorizontalAlignment = HorizontalAlignment.Left;
        Children.Add(new DockPanel { Children = { _havaDugmesi, _tarihDugmesi } });
        Children.Add(_satirlar);
        IsVisibleChanged += (_, _) => { Ada.Saat.Dakika -= Yaz; if (IsVisible) Ada.Saat.Dakika += Yaz; };
    }

    private static Button Dugmesi(UIElement ic, Action yap)
    {
        var d = new Button { Content = ic, Style = Kaynak<Style>("SatirDugmesi") };
        d.Click += (_, _) => yap();
        return d;
    }

    private static TextBlock Isaret(string simge, double boyut)
    {
        var s = new TextBlock { Text = simge, Style = Kaynak<Style>("Simge"), FontSize = boyut, VerticalAlignment = VerticalAlignment.Center };
        s.SetResourceReference(TextBlock.ForegroundProperty, "Vurgu");
        return s;
    }

    private void Satir(string simge, string metin, string sagda, Action yap)
    {
        var (s, sag, yazi) = (Isaret(simge, 16), Yazi(sagda, 13, soluk: true), Yazi(metin, 14));
        s.Margin = new Thickness(0, 0, 12, 0);
        sag.Margin = new Thickness(12, 0, 0, 0);
        sag.VerticalAlignment = yazi.VerticalAlignment = VerticalAlignment.Center;
        DockPanel.SetDock(sag, Dock.Right);
        var d = Dugmesi(new DockPanel { Children = { s, sag, yazi } }, yap);
        AutomationProperties.SetName(d, sagda.Length > 0 ? $"{metin}, {sagda}" : metin);
        _satirlar.Children.Add(d);
    }

    private void Yaz()
    {
        var (simdi, bugun) = (DateTime.Now, DateOnly.FromDateTime(DateTime.Now));
        (_gun.Text, _tarih.Text) = (simdi.ToString("dddd", Tr), simdi.ToString("M", Tr));
        AutomationProperties.SetName(_tarihDugmesi, $"{_gun.Text}, {_tarih.Text}");
        HavaYaz();

        _satirlar.Children.Clear();
        // Uzaktaki ders bugünü ilgilendirmez, en çok yarınki görünür.
        if (DersProgrami.Siradaki(_b.Yan.Veri.Dersler, simdi) is { } d && d.Bas.Date <= simdi.Date.AddDays(1))
            Satir("\uE7BE", d.Ders.Yer.Length > 0 ? $"{d.Ders.Ad}, {d.Ders.Yer}" : d.Ders.Ad,
                d.Suruyor ? Dil.B($"{d.Ders.Bit:HH:mm} biter") : d.Bas.Date == simdi.Date ? $"{d.Bas:HH:mm}" : $"{Dil.C("Yarın")} {d.Bas:HH:mm}", () => _b.SekmeIste("takvim", "ders"));
        var isler = _b.Notlar.Isler.Where(i => !i.Bitti).ToList();
        if (isler.Count > 0) Satir("\uE73E", isler[0].Metin, isler.Count > 1 ? Dil.B($"{isler.Count - 1} iş daha var") : "", () => _b.SekmeIste("notlar", "is"));
        if (_b.Notlar.Gunler.FirstOrDefault(g => g.Tarih >= bugun && g.Tarih <= bugun.AddDays(YakinGun)) is { } gun)
            Satir("\uE787", gun.Ad, Notlar.Kalan(gun.Tarih, bugun), () => _b.SekmeIste("takvim", "sinav"));
        if (_satirlar.Children.Count == 0) Satir("\uE710", Dil.C("Bugün boş"), Dil.C("İş ekle"), () => _b.SekmeIste("notlar", "is"));
        _ = Tazele();

        async Task Tazele() { if (_b.Ayarlar.Simdiki.HavaKonumu is null) return; await HavaHizmeti.Tazele(_b.Ayarlar); HavaYaz(); }
    }

    private void HavaYaz()
    {
        var t = HavaHizmeti.Elde(_b.Ayarlar);
        var secilmemis = _b.Ayarlar.Simdiki.HavaKonumu is null;
        _havaSimgesi.Visibility = _derece.Visibility = t is null ? Visibility.Collapsed : Visibility.Visible;
        // İnternet yokken boş uyarı göstermek yerine hava hiç görünmez.
        _havaDugmesi.Visibility = t is null && !secilmemis ? Visibility.Collapsed : Visibility.Visible;
        if (t is null) _hava.Text = Dil.C("Şehir seç");
        else
        {
            var gece = DateTime.Now.Hour is < 7 or >= 19;
            _havaSimgesi.Text = t.Kod > 1 ? "\uE753" : gece ? "\uE708" : "\uE706";
            (_derece.Text, _hava.Text) = (HavaHizmeti.Derece(t.Sicaklik), HavaProtokolu.Kod(t.Kod).Ad);
        }
        AutomationProperties.SetName(_havaDugmesi, $"{Dil.C("Hava")}: {(t is null ? "" : _derece.Text + " ")}{_hava.Text}");
    }
}
