using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Tidebar.App.DockAlani;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.App.Yan;
using Tidebar.Core;
using Tidebar.Native;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Bakim;

/// <param name="Yol">Windows yolu vermiyorsa null.</param>
/// <param name="Ikon">İkonun alınacağı yer: program dosyası veya mağaza uygulamasının kimliği.</param>
internal sealed record Uygulama(string Ad, string? Yol, string? Ikon = null)
{
    /// <summary>Süreç adından programın dosyası ve görünen adı. Oyunlara yolu sorulmaz.</summary>
    public static Uygulama Bul(IReadOnlyList<SurecOkumasi> okuma, string ad, IReadOnlySet<string>? oyunlar = null)
    {
        if (oyunlar?.Contains(ad) == true) return new(ad, null);
        var (yol, pid) = okuma.Where(s => s.Ad.Equals(ad, StringComparison.OrdinalIgnoreCase)).Select(s => (Yol: TepsiUygulamalari.Yolu((uint)s.Kimlik), Kimlik: (uint)s.Kimlik)).FirstOrDefault(x => x.Yol is not null);
        if (yol is null) return new(ad, null);
        var ikon = TepsiUygulamalari.Kimligi(pid) is { } k ? Kabuk.UygulamaOneki + k : yol;
        try { if (FileVersionInfo.GetVersionInfo(yol).FileDescription?.Trim() is { Length: > 0 and < 60 } a) return new(a, yol, ikon); }
        catch (FileNotFoundException) { }
        return new(ad, yol, ikon);
    }
}

/// <summary>Şu an işlemciyi en çok kullanan uygulamalar. Kapatmadan önce sorar.</summary>
internal sealed class KasmaPenceresi : AracPenceresi
{
    private const int EnCok = 8;
    private static readonly string Windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows) + "\\";
    private readonly Baglam _baglam;
    private readonly DispatcherTimer _tik = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(2) };
    private readonly StackPanel _liste = new();
    private readonly TextBlock _durum = Uzun(Dil.C("Ölçülüyor..."), 13);
    private readonly Dictionary<string, Sira> _satirlar = new(StringComparer.OrdinalIgnoreCase);
    private List<SurecOkumasi>? _once;
    private DateTime _an;
    private bool _mesgul;

    private sealed record Sira(FrameworkElement Kutu, TextBlock Alt, Image Resim);

    public static void Ac(Baglam b) => Goster(() => new KasmaPenceresi(b));

    private KasmaPenceresi(Baglam b) : base(Dil.C("Tidebar bilgisayarı ne yoruyor"), 560, 600)
    {
        _baglam = b;
        Liste.Children.Add(Yazi(Dil.C("Bilgisayarı ne yoruyor?"), 20, kalin: true));
        Liste.Children.Add(Uzun(Dil.C("En çok yoran üsttedir, liste iki saniyede bir yenilenir."), soluk: true));
        Liste.Children.Add(_durum);
        Liste.Children.Add(_liste);
        _tik.Tick += async (_, _) => await Yenile();
        Loaded += async (_, _) => { _tik.Start(); await Yenile(); };
        Closed += (_, _) => _tik.Stop();
    }

    private IReadOnlySet<string> Oyun => Oyunlar.Liste(_baglam.Ayarlar.Simdiki.EkOyunlar);

    private async Task Yenile()
    {
        if (_mesgul || WindowState == WindowState.Minimized) return;
        _mesgul = true;
        try
        {
            var okuma = await Task.Run(SurecYuku.Oku);
            var simdi = DateTime.UtcNow;
            var (once, sure) = (_once, simdi - _an);
            (_once, _an) = (okuma, simdi);
            if (once is null) return;
            var hepsi = YukOlcumu.Fark(once, okuma, sure);
            var toplam = hepsi.Where(u => u.Ad.Length > 0 && u.Ad != "Idle").Sum(u => u.Cekirdek) / Environment.ProcessorCount;
            _durum.Text = Dil.B($"İşlemci %{Math.Min(100, toplam * 100):0}, bellek %{SistemOlcer.BellekOrani() * 100:0} dolu");
            var secilen = hepsi.Where(u => KasmaDedektifi.Sayilir(u.Ad)).Take(EnCok).ToList();
            var ikonlar = new List<(Image Resim, string Yer)>();
            foreach (var u in secilen.Where(u => !_satirlar.ContainsKey(u.Ad)))
            {
                var oyun = Oyun;
                var a = await Task.Run(() => Uygulama.Bul(okuma, u.Ad, oyun));
                _satirlar[u.Ad] = Satir(u.Ad, a);
                if (a.Ikon is { } yer) ikonlar.Add((_satirlar[u.Ad].Resim, yer));
            }
            foreach (var u in secilen) _satirlar[u.Ad].Alt.Text = Aciklama(u);
            if (ikonlar.Count > 0) _ = IkonlariGetir(ikonlar);
            // Fare listenin üstündeyken satırlar yer değiştirmez, yanlış uygulamaya basılmasın.
            if (_liste.IsMouseOver && _liste.Children.Count > 0) return;
            var yeni = secilen.Select(u => _satirlar[u.Ad].Kutu).ToList();
            if (yeni.SequenceEqual(_liste.Children.Cast<FrameworkElement>())) return;
            _liste.Children.Clear();
            foreach (var k in yeni) _liste.Children.Add(k);
        }
        finally { _mesgul = false; }
    }

    private static async Task IkonlariGetir(List<(Image Resim, string Yer)> l)
    {
        var gelen = await IkonDeposu.KabukIsi(() => l.Select(x => IkonDeposu.Kucuk(x.Yer, 64) ?? (x.Yer.StartsWith(Kabuk.UygulamaOneki, StringComparison.Ordinal) ? null : IkonDeposu.Kucuk(x.Yer))).ToList());
        for (var i = 0; i < l.Count; i++) l[i].Resim.Source = gelen[i];
    }

    private static string Aciklama(UygulamaYuku u)
    {
        var yazi = Dil.B($"İşlemci %{u.Cekirdek * 100 / Environment.ProcessorCount:0.#}, bellek {Indirme.Boyut(u.Bellek)}");
        return u.Cekirdek >= KasmaDedektifi.Sinir ? yazi + Dil.C(", bir çekirdeği tek başına dolduruyor") : yazi;
    }

    private Sira Satir(string surec, Uygulama a)
    {
        var alt = Yazi("", 12, soluk: true);
        var resim = new Image { Width = 26, Height = 26, Margin = new Thickness(0, 0, 12, 0) };
        RenderOptions.SetBitmapScalingMode(resim, BitmapScalingMode.HighQuality);
        var sessiz = new CheckBox { Content = Dil.C("Haber ver"), IsChecked = !_baglam.Ayarlar.Simdiki.KasmaSessiz.Contains(surec, StringComparer.OrdinalIgnoreCase), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 10, 0), ToolTip = Dil.C("Kapalıysa bu uygulama yorsa da ada söylemez") };
        sessiz.SetResourceReference(ForegroundProperty, "Metin");
        AutomationProperties.SetName(sessiz, Dil.B($"{a.Ad} için haber ver"));
        sessiz.Click += (_, _) => _baglam.Ayarlar.Degistir(x => { x.KasmaSessiz.RemoveAll(s => s.Equals(surec, StringComparison.OrdinalIgnoreCase)); if (sessiz.IsChecked != true) x.KasmaSessiz.Add(surec); });
        var sag = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Children = { sessiz } };
        // Windows'un kendi parçaları ve yolu bilinmeyenler kapatılmaz.
        if (a.Yol is { } yol && !yol.StartsWith(Windows, StringComparison.OrdinalIgnoreCase))
        {
            var kapat = Dugme(Dil.C("Kapat"), () => { });
            AutomationProperties.SetName(kapat, Dil.B($"{a.Ad} uygulamasını kapat"));
            kapat.Click += async (_, _) => { kapat.IsEnabled = false; await Kapat(surec, a.Ad, yol); kapat.IsEnabled = true; };
            sag.Children.Add(kapat);
        }
        DockPanel.SetDock(resim, Dock.Left);
        DockPanel.SetDock(sag, Dock.Right);
        var ad = Yazi(a.Ad, 13.5);
        ad.TextTrimming = TextTrimming.CharacterEllipsis;
        alt.TextTrimming = TextTrimming.CharacterEllipsis;
        return new(new DockPanel { MinHeight = 52, Margin = new Thickness(2, 2, 2, 2), Children = { resim, sag, new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { ad, alt } } } }, alt, resim);
    }

    private async Task Kapat(string surec, string ad, string yol)
    {
        if (MessageBox.Show(this, Dil.B($"{ad} kapatılsın mı? Kaydedilmemiş iş kaybolabilir."), "Tidebar", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        var oyun = Oyun;
        var sonuc = await Task.Run(() => TepsiUygulamalari.Kapat(yol, oyun));
        if (sonuc == KapatmaSonucu.Soruyor && MessageBox.Show(this, Dil.B($"{ad} kapanmadı, bir şey soruyor olabilir. Zorla kapatılsın mı?"), "Tidebar", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes)
            sonuc = await Task.Run(() => TepsiUygulamalari.Kapat(yol, oyun, zorla: true));
        if (sonuc == KapatmaSonucu.Kapandi) { if (_satirlar.Remove(surec, out var s)) _liste.Children.Remove(s.Kutu); }
        else if (sonuc == KapatmaSonucu.Olmadi) MessageBox.Show(this, Dil.B($"{ad} kapatılamadı, Windows izin vermedi."), "Tidebar", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
