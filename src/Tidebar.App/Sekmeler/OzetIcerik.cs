using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Tidebar.App.Ortam;
using Tidebar.Core;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Sekmeler;

/// <summary>Adanın ilk sayfası: hava, sıradaki ders, çalan şarkı ve bugünün işi. Karta tıklayınca kendi sekmesi açılır.</summary>
internal sealed class OzetIcerik : UniformGrid
{
    private static readonly CultureInfo Tr = Dil.Kultur;
    private readonly Baglam _b;
    private readonly (TextBlock Ust, TextBlock Alt, Button Dugme) _hava, _ders, _sarki, _is;

    public OzetIcerik(Baglam b)
    {
        _b = b;
        (Columns, Margin) = (2, new Thickness(14, 14, 14, 4));
        _hava = Kutucuk("\uE753", Dil.C("Hava"), () => b.SekmeIste("hava"));
        _ders = Kutucuk("\uE7BE", Dil.C("Ders"), () => { if (b.SolPanel is { } sol) sol("sol-ders"); else b.SekmeIste("takvim"); });
        _sarki = Kutucuk("\uE8D6", Dil.C("Müzik"), () => b.SekmeIste("muzik"));
        _is = Kutucuk("\uE73E", Dil.C("Bugün"), () => b.SekmeIste("notlar"));
        IsVisibleChanged += (_, _) => { Ada.Saat.Dakika -= Yaz; if (IsVisible) Ada.Saat.Dakika += Yaz; };
    }

    private (TextBlock, TextBlock, Button) Kutucuk(string simge, string ad, Action yap)
    {
        var (ust, alt) = (Yazi("", 15, kalin: true), Yazi("", 12, soluk: true));
        var s = new TextBlock { Text = simge, Style = Kaynak<Style>("Simge"), FontSize = 20, Margin = new Thickness(0, 0, 12, 0) };
        s.SetResourceReference(TextBlock.ForegroundProperty, "Vurgu");
        var yazi = Dikey(ust, alt);
        yazi.VerticalAlignment = VerticalAlignment.Center;
        var ic = new DockPanel { Children = { s, yazi } };
        var d = new Button { Content = new Border { Style = Kaynak<Style>("KartKutusu"), Child = ic, Margin = default }, Style = Kaynak<Style>("SatirDugmesi"), Padding = new Thickness(3), HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch, Tag = ad };
        d.Click += (_, _) => yap();
        Children.Add(d);
        return (ust, alt, d);
    }

    private static void Yaz((TextBlock Ust, TextBlock Alt, Button Dugme) k, string ust, string alt)
    {
        (k.Ust.Text, k.Alt.Text) = (ust, alt);
        AutomationProperties.SetName(k.Dugme, $"{k.Dugme.Tag}: {ust}, {alt}");
    }

    private void Yaz()
    {
        var (simdi, bugun) = (DateTime.Now, DateOnly.FromDateTime(DateTime.Now));
        HavaYaz();
        if (DersProgrami.Siradaki(_b.Yan.Veri.Dersler, simdi) is { } d)
            Yaz(_ders, d.Ders.Ad, d.Suruyor ? Dil.B($"{d.Ders.Bit:HH:mm} biter") : $"{(d.Bas.Date == simdi.Date ? Dil.C("Bugün") : d.Bas.Date == simdi.Date.AddDays(1) ? Dil.C("Yarın") : d.Bas.ToString("dddd", Tr))} {d.Bas:HH:mm}{(d.Ders.Yer.Length > 0 ? $", {d.Ders.Yer}" : "")}");
        else Yaz(_ders, Dil.C("Ders yok"), Dil.C("Sol panelden programını ekle"));
        var isler = _b.Notlar.Isler.Where(i => !i.Bitti).ToList();
        var gun = _b.Notlar.Gunler.FirstOrDefault(g => g.Tarih >= bugun);
        var yakin = gun is null ? "" : $"{gun.Ad}: {Notlar.Kalan(gun.Tarih, bugun).ToLower(Tr)}";
        if (isler.Count > 0) Yaz(_is, isler[0].Metin, isler.Count > 1 ? Dil.B($"{isler.Count - 1} iş daha var") : yakin.Length > 0 ? yakin : Dil.C("Bugünün tek işi"));
        else Yaz(_is, Dil.C("Bugün boş"), yakin.Length > 0 ? yakin : Dil.C("Yapılacak iş yok"));
        _ = SarkiyiYaz();
        _ = Tazele();

        async Task Tazele() { if (_b.Ayarlar.Simdiki.HavaKonumu is null) return; await HavaHizmeti.Tazele(_b.Ayarlar); HavaYaz(); }
    }

    private void HavaYaz()
    {
        if (HavaHizmeti.Elde(_b.Ayarlar) is { } t) Yaz(_hava, $"{HavaHizmeti.Derece(t.Sicaklik)} {HavaProtokolu.Kod(t.Kod).Ad}", _b.Ayarlar.Simdiki.HavaKonumu!.Ad.Split(',')[0]);
        else if (_b.Ayarlar.Simdiki.HavaKonumu is null) Yaz(_hava, Dil.C("Şehir seç"), Dil.C("Hava için tıkla"));
        else if (_hava.Ust.Text.Length == 0) Yaz(_hava, Dil.C("Hava"), Dil.C("Yükleniyor"));
        else if (_hava.Alt.Text == Dil.C("Yükleniyor")) Yaz(_hava, Dil.C("Hava alınamadı"), Dil.C("İnternetini kontrol et"));
    }

    private async Task SarkiyiYaz()
    {
        var (sarki, sanatci) = await MuzikIcerik.Calan();
        if (sarki is null) Yaz(_sarki, Dil.C("Sessizlik"), Dil.C("Çalan bir şey yok")); else Yaz(_sarki, sarki, sanatci);
    }
}
