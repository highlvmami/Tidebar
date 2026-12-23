using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Native;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Gorsel;

/// <summary>Tema düzenleyici. Değişiklikler bütün Tidebar'da o anda görünür, kaydedilmezse geri alınır.</summary>
internal sealed class TemaStudyosu : Window
{
    private static TemaStudyosu? s_acik;
    private readonly Baglam _baglam;
    private readonly StackPanel _sol = new(), _sag = new() { Margin = new Thickness(18, 0, 0, 0) };
    private readonly TextBlock _uyari = Uzun("", 12.5);
    private Tema _tema;

    public static void Goster(Baglam b)
    {
        if (s_acik is null)
        {
            s_acik = new TemaStudyosu(b);
            s_acik.Closed += (_, _) => { s_acik = null; b.Tema.Deneme = null; };
            s_acik.Show();
        }
        s_acik.Activate();
    }

    private TemaStudyosu(Baglam b)
    {
        _baglam = b;
        _tema = TemaHizmeti.Bul(b.Ayarlar.Simdiki.Tema, b.Ayarlar.Simdiki.OzelTemalar);
        (Title, Width, Height, MinWidth, MinHeight, WindowStartupLocation) = (Dil.C("Tidebar tema stüdyosu"), 720, 600, 600, 420, WindowStartupLocation.CenterScreen);
        SetResourceReference(BackgroundProperty, "Zemin");
        SetResourceReference(ForegroundProperty, "Metin");
        SetBinding(FontFamilyProperty, new System.Windows.Data.Binding(nameof(Palet.Yazi)) { Source = Palet.Tek });
        BaslikCubugu.Bagla(this);
        var g = new Grid { Margin = new Thickness(20) };
        g.ColumnDefinitions.Add(new() { Width = new GridLength(210) });
        g.ColumnDefinitions.Add(new());
        var sag = Kaydir(_sag);
        Grid.SetColumn(sag, 1);
        g.Children.Add(Kaydir(_sol));
        g.Children.Add(sag);
        Content = g;
        Sol();
        Sag();
    }

    private void Sol()
    {
        _sol.Children.Clear();
        foreach (var t in Tema.Hazir.Concat(_baglam.Ayarlar.Simdiki.OzelTemalar))
        {
            var ozel = !Tema.Hazir.Contains(t);
            var renkler = Yatay([.. ((string[])[t.Zemin, t.Kart, t.Vurgu, t.Metin]).Select(r => new Border { Width = 14, Height = 14, Kose = 7, Margin = new Thickness(0, 0, 3, 0), Background = Firca(r), BorderThickness = new Thickness(1), BorderBrush = Kaynak<Brush>("Kenar") })]);
            var satir = new Button { Style = Kaynak<Style>("SatirDugmesi"), HorizontalContentAlignment = HorizontalAlignment.Stretch, Content = Dikey(Yazi(t.Gorunen, 13.5, kalin: t.Ad == _baglam.Ayarlar.Simdiki.Tema), renkler), Margin = new Thickness(0, 0, 0, 6) };
            renkler.Margin = new Thickness(0, 4, 0, 0);
            AutomationProperties.SetName(satir, t.Gorunen);
            satir.Click += (_, _) => { _tema = t; _baglam.Tema.Deneme = null; _baglam.Ayarlar.Degistir(a => a.Tema = t.Ad); Sol(); Sag(); };
            var d = new DockPanel();
            if (ozel)
            {
                var sil = Simge("\uE74D", Dil.B($"Temayı sil: {t.Ad}"), () => { _baglam.Ayarlar.Degistir(a => { a.OzelTemalar.RemoveAll(x => x.Ad == t.Ad); if (a.Tema == t.Ad) a.Tema = "Deniz"; }); Sol(); }, 28);
                DockPanel.SetDock(sil, Dock.Right);
                d.Children.Add(sil);
            }
            d.Children.Add(satir);
            _sol.Children.Add(d);
        }
        _sol.Children.Add(Dugme(Dil.C("Dosyadan al"), IceAktar));
    }

    private void Sag()
    {
        _sag.Children.Clear();
        _sag.Children.Add(Yazi(Dil.C("Düzenle"), 18, kalin: true));
        _sag.Children.Add(Uzun(Dil.C("Kaydırdıkça bütün Tidebar'da görünür. Kaydetmeden kapatırsan eski hâline döner."), soluk: true));
        Renk(Dil.C("Zemin"), t => t.Zemin, (t, r) => t with { Zemin = r });
        Renk(Dil.C("Kart"), t => t.Kart, (t, r) => t with { Kart = r });
        Renk(Dil.C("Kenar"), t => t.Kenar, (t, r) => t with { Kenar = r });
        Renk(Dil.C("Yazı"), t => t.Metin, (t, r) => t with { Metin = r });
        Renk(Dil.C("İkinci yazı"), t => t.Soluk, (t, r) => t with { Soluk = r });
        Renk(Dil.C("Vurgu"), t => t.Vurgu, (t, r) => t with { Vurgu = r });
        Renk(Dil.C("Uyarı"), t => t.Uyari, (t, r) => t with { Uyari = r });
        Surgu(Dil.C("Camın doluluğu"), 0.2, 1, _tema.Cam, d => Dene(_tema with { Cam = Math.Round(d, 2) }));
        Surgu(Dil.C("Köşe yuvarlaklığı"), 0, 1.5, _tema.Kose, d => Dene(_tema with { Kose = Math.Round(d, 2) }));
        _uyari.SetResourceReference(TextBlock.ForegroundProperty, "Uyari");
        _uyari.Margin = new Thickness(0, 8, 0, 8);
        _sag.Children.Add(_uyari);
        _sag.Children.Add(Sarmal(Dugme(Dil.C("Kaydet"), Kaydet), Dugme(Dil.C("Dosyaya ver"), DisaAktar), Dugme(Dil.C("Geri al"), () => { _tema = TemaHizmeti.Bul(_baglam.Ayarlar.Simdiki.Tema, _baglam.Ayarlar.Simdiki.OzelTemalar); _baglam.Tema.Deneme = null; Sag(); })));
        Denetle();
    }

    private void Renk(string ad, Func<Tema, string> al, Func<Tema, string, Tema> yaz)
    {
        var ornek = new Border { Width = 28, Height = 28, Kose = 8, Background = Firca(al(_tema)), BorderThickness = new Thickness(1), BorderBrush = Kaynak<Brush>("Kenar"), Margin = new Thickness(0, 0, 10, 0) };
        var kutu = Kutu(Dil.B($"{ad} rengi, #RRGGBB"));
        (kutu.Text, kutu.Width, kutu.MaxLength, kutu.Margin) = (al(_tema), 96, 7, new Thickness(0, 0, 10, 0));
        var ton = new Slider { Minimum = 0, Maximum = 359, Width = 104, VerticalAlignment = VerticalAlignment.Center, Value = Hsv(al(_tema)).H, ToolTip = Dil.C("Ton") };
        var isik = new Slider { Minimum = 0, Maximum = 1, Width = 72, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0), Value = Hsv(al(_tema)).V, ToolTip = Dil.C("Parlaklık") };
        AutomationProperties.SetName(ton, Dil.B($"{ad} tonu"));
        AutomationProperties.SetName(isik, Dil.B($"{ad} parlaklığı"));
        var ben = false;
        kutu.TextChanged += (_, _) =>
        {
            if (Tema.Renk(kutu.Text) is null) return;
            ornek.Background = Firca(kutu.Text);
            if (!ben) { ben = true; var (h, _, v) = Hsv(kutu.Text); (ton.Value, isik.Value) = (h, v); ben = false; }
            Dene(yaz(_tema, kutu.Text.ToUpperInvariant()));
        };
        void Kaydi() { if (ben) return; ben = true; kutu.Text = Hsv(ton.Value, Math.Max(0.12, Hsv(kutu.Text).S), isik.Value); ben = false; }
        ton.ValueChanged += (_, _) => Kaydi();
        isik.ValueChanged += (_, _) => Kaydi();
        var yazi = Yazi(ad);
        yazi.Width = 84;
        var s = Yatay(yazi, ornek, kutu, ton, isik);
        s.Margin = new Thickness(0, 8, 0, 0);
        _sag.Children.Add(s);
    }

    private void Surgu(string ad, double enAz, double enCok, double deger, Action<double> degisti)
    {
        var s = new Slider { Minimum = enAz, Maximum = enCok, Value = deger, Width = 220, VerticalAlignment = VerticalAlignment.Center };
        AutomationProperties.SetName(s, ad);
        s.ValueChanged += (_, e) => degisti(e.NewValue);
        var y = Yazi(ad);
        y.Width = 160;
        var p = Yatay(y, s);
        p.Margin = new Thickness(0, 12, 0, 0);
        _sag.Children.Add(p);
    }

    private void Dene(Tema t)
    {
        _tema = t;
        _baglam.Tema.Deneme = t;
        Denetle();
    }

    private void Denetle()
    {
        var k = Tema.Karsitlik(_tema.Metin, _tema.Zemin);
        _uyari.Text = k < 4.5 ? Dil.B($"Yazı zeminde zor okunuyor (karşıtlık {k:0.0}, en az 4,5 olmalı).") : Tema.Karsitlik(_tema.Soluk, _tema.Zemin) < 4.5 ? Dil.C("İkinci yazı rengi zeminde zor okunuyor.") : "";
    }

    private void Kaydet()
    {
        var ad = Masaustu.MasaustuModulleri.Sor(Dil.C("Temanın adı"), Tema.Hazir.Any(t => t.Ad == _tema.Ad) ? _tema.Ad + " 2" : _tema.Ad);
        if (ad is null) return;
        if (Tema.Hazir.Any(t => t.Ad == ad)) { MessageBox.Show(this, Dil.C("Bu ad hazır bir temaya ait, başka bir ad yaz."), "Tidebar"); return; }
        Ekle(_tema with { Ad = ad });
    }

    private void Ekle(Tema t)
    {
        _tema = t;
        _baglam.Ayarlar.Degistir(a => { a.OzelTemalar.RemoveAll(x => x.Ad == t.Ad); a.OzelTemalar.Add(t); a.Tema = t.Ad; });
        _baglam.Tema.Deneme = null;
        _baglam.OlayBildir("tema");
        Sol();
        Sag();
    }

    private void DisaAktar()
    {
        var d = new SaveFileDialog { FileName = _tema.Ad + ".tidebar-tema.json", Filter = Dil.C("Tidebar teması|*.json") };
        if (d.ShowDialog(this) == true) try { File.WriteAllText(d.FileName, _tema.Yaz()); } catch (Exception h) when (h is IOException or UnauthorizedAccessException) { MessageBox.Show(this, Dil.C("Dosya yazılamadı."), "Tidebar"); }
    }

    private void IceAktar()
    {
        var d = new OpenFileDialog { Filter = Dil.C("Tidebar teması|*.json") };
        if (d.ShowDialog(this) != true) return;
        try
        {
            if (new FileInfo(d.FileName).Length < 100_000 && Tema.Oku(File.ReadAllText(d.FileName)) is { } t) { Ekle(Tema.Hazir.Any(x => x.Ad == t.Ad) ? t with { Ad = t.Ad.Length > 34 ? t.Ad[..34] + Dil.C(" özel") : t.Ad + Dil.C(" özel") } : t); return; }
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { }
        MessageBox.Show(this, Dil.C("Bu dosya geçerli bir Tidebar teması değil."), "Tidebar");
    }

    private static SolidColorBrush Firca(string r) { var (x, y, z) = Tema.Renk(r) ?? default; return new(Color.FromRgb(x, y, z)); }

    private static (double H, double S, double V) Hsv(string renk)
    {
        var (r, g, b) = Tema.Renk(renk) ?? default;
        double en = Math.Max(r, Math.Max(g, b)), az = Math.Min(r, Math.Min(g, b)), f = en - az;
        var h = f == 0 ? 0 : en == r ? 60 * ((g - b) / f % 6) : en == g ? 60 * ((b - r) / f + 2) : 60 * ((r - g) / f + 4);
        return (h < 0 ? h + 360 : h, en == 0 ? 0 : f / en, en / 255);
    }

    private static string Hsv(double h, double s, double v)
    {
        double K(double n) { var k = (n + h / 60) % 6; return v - v * s * Math.Max(0, Math.Min(1, Math.Min(k, 4 - k))); }
        return Tema.Hex((int)Math.Round(K(5) * 255), (int)Math.Round(K(3) * 255), (int)Math.Round(K(1) * 255));
    }
}
