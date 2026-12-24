using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.App.Yan;
using Tidebar.Core;
using Tidebar.Core.Ayar;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Pencereler;

/// <summary>Hazır görünüm paketleri, yazı tipi, hareket hızı ve görünümü dosyayla paylaşma. Her değişiklik geri alınabilir.</summary>
internal sealed class GorunumPenceresi : AracPenceresi
{
    private static readonly (string Ad, int Hiz)[] Hizlar = [(Dil.C("Çok yavaş"), 50), (Dil.C("Yavaş"), 75), (Dil.C("Normal"), 100), (Dil.C("Hızlı"), 135), (Dil.C("Çok hızlı"), 180)];
    private readonly Baglam _b;
    private readonly Stack<GorunumDosyasi> _geri = new();
    private readonly List<string> _yazilar;

    public GorunumPenceresi(Baglam b) : base(Dil.C("Tidebar görünümü"), 720, 720)
    {
        _b = b;
        Height = Math.Min(Height, SystemParameters.WorkArea.Height - 20);
        // Simge yazı tipleri harf çizmez; listeye girmez.
        _yazilar = [.. Fonts.SystemFontFamilies.Where(HarfVar).Select(f => f.Source).Where(s => s.Length <= 80).Distinct().Order(StringComparer.CurrentCultureIgnoreCase)];
        Yaz();
    }

    private static bool HarfVar(FontFamily f)
    {
        try { return f.GetTypefaces().FirstOrDefault() is { } t && t.TryGetGlyphTypeface(out var g) && !g.Symbol && "aığşÇ".All(h => g.CharacterToGlyphMap.ContainsKey(h)); }
        catch (Exception h) when (h is IOException or ArgumentException or NotSupportedException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException) { return false; }
    }

    private Ayarlar A => _b.Ayarlar.Simdiki;
    private GorunumDosyasi Simdiki() => GorunumDosyasi.Al(A, TemaHizmeti.Bul(A.Tema, A.OzelTemalar), YerlesimIsleri.Durum(_b));

    private void Uygula(GorunumDosyasi g, bool geriEkle = true)
    {
        var once = YerlesimIsleri.Durum(_b);
        if (geriEkle) _geri.Push(Simdiki());
        _b.Ayarlar.Degistir(a => g.Uygula(a, YerlesimIsleri.Izlenen(_b).Where(k => _b.Moduller!.Tanimlar.First(t => t.Kimlik == k).VarsayilanAcik).ToHashSet()));
        YerlesimIsleri.AdayiYenile(_b, once, YerlesimIsleri.Durum(_b));
        _b.OlayBildir("tema");
        Yaz();
    }

    private void Degistir(Action<Ayarlar> i) { _geri.Push(Simdiki()); _b.Ayarlar.Degistir(i); Yaz(); }

    private void Yaz()
    {
        Liste.Children.Clear();
        Liste.Children.Add(Yazi(Dil.C("Görünüm"), 20, kalin: true));
        Liste.Children.Add(Uzun(Dil.C("Bir paket seçince tema, ölçüler ve yerleşim birlikte değişir. Uygulamaların, notların ve kısayolların yerinde kalır."), soluk: true));

        var paketler = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2, Margin = new Thickness(-4, 0, -4, 4) };
        foreach (var p in GorunumDosyasi.Paketler) paketler.Children.Add(PaketKarti(p.Ad, p.Aciklama, p.Yerlesim, p.Gorunum));
        Liste.Children.Add(paketler);
        var geri = Dugme(Dil.C("Geri al"), () => { if (_geri.TryPop(out var g)) Uygula(g, geriEkle: false); });
        geri.IsEnabled = _geri.Count > 0;
        (geri.HorizontalAlignment, geri.Margin) = (HorizontalAlignment.Left, new Thickness(0, 0, 0, 4));
        Liste.Children.Add(geri);

        Liste.Children.Add(Baslik(Dil.C("Yazı ve hareket")));
        List<string> adlar = [Dil.C("Temanın yazısı"), .. _yazilar];
        var secili = A.YaziTipi.Length == 0 ? 0 : adlar.FindIndex(1, x => x == A.YaziTipi);
        // Başka bilgisayardan gelen yazı tipi burada kurulu olmayabilir.
        if (secili < 0) { adlar.Insert(1, A.YaziTipi); secili = 1; }
        var yazi = Secim(adlar, Dil.C("Yazı tipi"), 260);
        yazi.SelectedIndex = secili;
        yazi.SelectionChanged += (_, _) => { if (yazi.SelectedIndex >= 0) Degistir(a => a.YaziTipi = yazi.SelectedIndex == 0 ? "" : adlar[yazi.SelectedIndex]); };
        var hiz = Secim(Hizlar.Select(h => h.Ad), Dil.C("Hareket hızı"), 260);
        hiz.SelectedIndex = Enumerable.Range(0, Hizlar.Length).MinBy(i => Math.Abs(Hizlar[i].Hiz - A.HareketHizi));
        hiz.SelectionChanged += (_, _) => { if (hiz.SelectedIndex >= 0) Degistir(a => a.HareketHizi = Hizlar[hiz.SelectedIndex].Hiz); };
        Liste.Children.Add(Kart(Dikey(Sira(Dil.C("Yazı tipi"), yazi), Sira(Dil.C("Hareket hızı"), hiz))));
        if (Render.AnimasyonMotoru.HareketAzalt) Liste.Children.Add(Uzun(Dil.C("Hareketi azalt açık olduğu için hız ayarı şu an etkisiz."), 12, soluk: true));

        Liste.Children.Add(Baslik(Dil.C("Paylaş")));
        Liste.Children.Add(Kart(Dikey(
            Uzun(Dil.C("Temanı ve yerleşimini tek dosyaya koyar. İçinde uygulama listen, notların, şehrin veya kısayolların olmaz."), soluk: true),
            Sarmal(Dugme(Dil.C("Dosyaya ver"), Ver), Dugme(Dil.C("Dosyadan al"), Al)))));
        Liste.Children.Add(Sarmal(Dugme(Dil.C("Tema stüdyosu"), () => TemaStudyosu.Goster(_b)), Dugme(Dil.C("Yönetim ekranı"), () => _b.KomutCalistir("yonetim"))));
    }

    private static DockPanel Sira(string ad, ComboBox c)
    {
        c.Margin = new Thickness(0, 3, 0, 3);
        DockPanel.SetDock(c, Dock.Right);
        var y = Yazi(ad);
        y.VerticalAlignment = VerticalAlignment.Center;
        return new DockPanel { Children = { c, y } };
    }

    private Button PaketKarti(string ad, string aciklama, string yerlesim, GorunumDosyasi g)
    {
        var t = g.Tema!;
        var aciklamaYazisi = Uzun(Dil.C(aciklama), 12, soluk: true);
        aciklamaYazisi.Margin = new Thickness(0, 2, 0, 0);
        var d = new Button
        {
            Style = Kaynak<Style>("SatirDugmesi"), Margin = new Thickness(4), Padding = new Thickness(8), HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Top,
            Content = Dikey(Resim(t, g), Yazi(Dil.C(ad), 15, kalin: true), aciklamaYazisi),
        };
        AutomationProperties.SetName(d, Dil.B($"{Dil.C(ad)} görünüm paketi"));
        d.Click += (_, _) =>
        {
            var acik = Yerlesim.Hazirlar.FirstOrDefault(h => h.Ad == yerlesim).Acik;
            // Paketin kendisi değişmesin diye kopyasına yerleşim eklenir.
            var kopya = GorunumDosyasi.Oku(g.Yaz())!;
            kopya.Yerlesim = acik is null ? null : Yerlesim.HazirKur(acik, YerlesimIsleri.Bolgeler, YerlesimIsleri.Durum(_b));
            Uygula(kopya);
        };
        return d;
    }

    /// <summary>Paketin renkleri ve ölçüleriyle çizilmiş küçük ekran.</summary>
    private static Border Resim(Tema t, GorunumDosyasi g)
    {
        SolidColorBrush F(string r, byte a = 255) { var (x, y, z) = Tema.Renk(r) ?? default; return new(Color.FromArgb(a, x, y, z)); }
        var kose = t.Kose;
        Border Parca(double en, double boy, double c, UIElement? ic = null) => new()
        {
            Width = en, Height = boy, CornerRadius = new CornerRadius(c * kose), Background = F(t.Zemin), BorderBrush = F(t.Kenar), BorderThickness = new Thickness(1), Child = ic,
        };
        var ada = Parca(g.AdaHapEni * 0.42, 18, 9 * g.AdaKose / 100.0, new TextBlock { Text = "12:45", FontSize = 9, FontWeight = FontWeights.SemiBold, FontFamily = new FontFamily(t.Yazi), Foreground = F(t.Metin), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
        (ada.HorizontalAlignment, ada.VerticalAlignment, ada.Margin) = (HorizontalAlignment.Center, VerticalAlignment.Top, new Thickness(0, 6, 0, 0));
        var ikonlar = Yatay([.. Enumerable.Range(0, 5).Select(i => new Border { Width = g.DockBoyu * 0.34, Height = g.DockBoyu * 0.34, CornerRadius = new CornerRadius(3 * kose), Margin = new Thickness(2, 0, 2, 0), Background = F(i == 2 ? t.Vurgu : t.Kenar) })]);
        (ikonlar.HorizontalAlignment, ikonlar.VerticalAlignment) = (HorizontalAlignment.Center, VerticalAlignment.Center);
        var dock = Parca(g.DockBoyu * 2.7, g.DockBoyu * 0.34 + 9, 8, ikonlar);
        (dock.HorizontalAlignment, dock.VerticalAlignment, dock.Margin) = (HorizontalAlignment.Center, VerticalAlignment.Bottom, new Thickness(0, 0, 0, 6));
        var satirlar = Dikey([.. Enumerable.Range(0, 4).Select(i => new Border { Height = 7, CornerRadius = new CornerRadius(2 * kose), Margin = new Thickness(5, 5, 5, 0), Background = F(i == 0 ? t.Vurgu : t.Kart) })]);
        var panel = Parca(g.PanelEni * 0.15, 62, 6, satirlar);
        (panel.HorizontalAlignment, panel.VerticalAlignment, panel.Margin) = (HorizontalAlignment.Right, VerticalAlignment.Center, new Thickness(0, 0, 6, 0));
        return new Border
        {
            Height = 118, Kose = 10, Margin = new Thickness(0, 0, 0, 8), ClipToBounds = true,
            Background = new LinearGradientBrush(F(t.Kart).Color, F(t.Vurgu).Color, 55) { GradientStops = { new GradientStop(F(t.Kenar).Color, 0.6) } },
            Child = new Grid { Children = { ada, dock, panel } },
        };
    }

    private void Ver()
    {
        var d = new SaveFileDialog { FileName = Dil.C("Görünümüm") + GorunumDosyasi.Uzanti, Filter = Dil.C("Tidebar görünümü|*.json") };
        if (d.ShowDialog(this) != true) return;
        try { File.WriteAllText(d.FileName, Simdiki().Yaz()); }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { MessageBox.Show(this, Dil.C("Dosya yazılamadı."), "Tidebar"); }
    }

    private void Al()
    {
        var d = new OpenFileDialog { Filter = Dil.C("Tidebar görünümü|*.json") };
        if (d.ShowDialog(this) != true) return;
        GorunumDosyasi? g = null;
        try { if (new FileInfo(d.FileName).Length <= GorunumDosyasi.EnBuyuk) g = GorunumDosyasi.Oku(File.ReadAllText(d.FileName)); }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { }
        if (g is null) MessageBox.Show(this, Dil.C("Bu dosya geçerli bir Tidebar görünümü değil."), "Tidebar");
        else Uygula(g);
    }
}
