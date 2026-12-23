using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using Path = System.IO.Path;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Native;

namespace Tidebar.App.DockAlani;

/// <summary>Dock'un uygulama dışındaki düğmeleri: müzik, indirilenler, çöp kutusu.</summary>
internal sealed class DockEkleri : IDisposable
{
    public const string Cop = "*cop";
    private const string Muzik = "*muzik", Indirilen = "*indirilen";
    private readonly Baglam _baglam;
    private readonly Action _degisti;
    private readonly DispatcherTimer _copTik = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(60) };
    private const string KutuOneki = "*w:";
    private static readonly System.Globalization.CultureInfo Tr = Dil.Kultur;
    private readonly DispatcherTimer _kutuTik = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(5) };
    private Medya? _medya;
    private long _copOge;

    public DockEkleri(Baglam baglam, Action degisti)
    {
        (_baglam, _degisti) = (baglam, degisti);
        _copTik.Tick += (_, _) => CopaBak();
        _kutuTik.Tick += (_, _) => KutulariYaz();
        baglam.BayrakDegisti += Bayraklar;
        Bayraklar();
    }

    /// <summary>Uygulamalardan önce gelen düğmeler.</summary>
    public IEnumerable<string> Bas => _medya?.Var == true && _baglam.Bayrak("dock-muzik") ? [Muzik] : [];
    public IEnumerable<string> Son
    {
        get
        {
            if (_baglam.Bayrak("dock-w-sarki") && _medya?.Var == true) yield return KutuOneki + "sarki";
            if (_baglam.Bayrak("dock-w-hava")) yield return KutuOneki + "hava";
            if (_baglam.Bayrak("dock-w-pil") && Windows.System.Power.PowerManager.BatteryStatus != Windows.System.Power.BatteryStatus.NotPresent) yield return KutuOneki + "pil";
            if (_baglam.Bayrak("dock-w-saat")) yield return KutuOneki + "saat";
            if (_baglam.Bayrak("dock-indirilen")) yield return Indirilen;
            if (_baglam.Bayrak("dock-cop")) yield return Cop;
        }
    }

    public DockDugmesi Olustur(string kimlik, double boyut, Action<ContextMenu, DockDugmesi> menuAc)
    {
        if (kimlik.StartsWith(KutuOneki, StringComparison.Ordinal)) return Kutu(kimlik, boyut);
        var d = kimlik == Cop ? DockDugmesi.Cop(kimlik, boyut) : DockDugmesi.Simgeli(kimlik, "", "", boyut);
        d.MouseRightButtonUp += (_, e) => { e.Handled = true; if (Menu(kimlik) is { } m) menuAc(m, d); };
        d.Click += (_, _) =>
        {
            if (kimlik == Muzik) _medya?.CalDuraklat();
            else if (kimlik == Cop) Ac("explorer.exe", "shell:RecycleBinFolder");
            else IndirilenAc(d);
        };
        if (kimlik == Cop)
        {
            d.MouseEnter += (_, _) => CopaBak();
            d.AllowDrop = true;
            d.DragOver += (_, e) => { e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Move & e.AllowedEffects : DragDropEffects.None; e.Handled = true; };
            d.Drop += (_, e) =>
            {
                // Kaynak uygulama dosyayı kendisi silmesin; taşıma işini Windows'un çöp kutusu yapar.
                (e.Handled, e.Effects) = (true, DragDropEffects.None);
                if (e.Data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } f) d.Dispatcher.InvokeAsync(() => CopeAt(d, f));
                else d.KapakAc(false);
            };
        }
        Guncelle(d);
        return d;
    }

    /// <summary>İndirilenler düğmesine basılınca ne açılacağını dock belirler: liste, ızgara veya yelpaze.</summary>
    public required Action<DockDugmesi, IReadOnlyList<string>, string> DosyalariAc { get; init; }

    private void IndirilenAc(DockDugmesi d)
    {
        var klasor = Windows.Storage.UserDataPaths.GetDefault().Downloads;
        List<string> l = [];
        try { l = [.. new DirectoryInfo(klasor).EnumerateFiles().Where(f => (f.Attributes & FileAttributes.Hidden) == 0 && !Indirme.Gecici(f.FullName)).OrderByDescending(f => f.LastWriteTimeUtc).Take(15).Select(f => f.FullName)]; }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { }
        DosyalariAc(d, l, klasor);
    }

    private void CopeAt(DockDugmesi d, string[] dosyalar)
    {
        var ne = dosyalar.Length == 1 ? $"\"{Path.GetFileName(dosyalar[0].TrimEnd('\\'))}\"" : Dil.B($"{dosyalar.Length} öğe");
        if (MessageBox.Show(Window.GetWindow(d)!, Dil.B($"{ne} çöp kutusuna taşınsın mı? Çöp kutusundan geri alabilirsin."), "Tidebar", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
        {
            if (CopKutusu.At(dosyalar)) Sesler.Cal(SesTuru.Kagit);
            else _baglam.AdadaGoster(Dil.C("Çöp kutusuna taşınamadı"));
            CopaBak();
        }
        d.KapakAc(false);
    }

    private readonly List<DockDugmesi> _kutular = [];

    private DockDugmesi Kutu(string kimlik, double boyut)
    {
        var ad = kimlik[KutuOneki.Length..];
        var d = DockDugmesi.Kutu(kimlik, ad switch { "sarki" => 2.7, "saat" => 1.35, _ => 1 }, boyut);
        d.Click += (_, _) => _baglam.KomutCalistir("sekme:" + ad switch { "sarki" => "muzik", "saat" => "takvim", _ => ad });
        d.Loaded += (_, _) => { if (!_kutular.Contains(d)) _kutular.Add(d); };
        d.Unloaded += (_, _) => _kutular.Remove(d);
        Guncelle(d);
        return d;
    }

    private void KutulariYaz() { foreach (var d in _kutular) Guncelle(d); }

    private void KutuYaz(DockDugmesi d)
    {
        switch (d.Kimlik[KutuOneki.Length..])
        {
            case "saat":
                var s = DateTime.Now;
                d.KutuYaz(s.ToString("HH:mm"), s.ToString("d MMM", Tr), s.ToString(Dil.GunBicimi, Tr));
                break;
            case "hava":
                if (_baglam.Ayarlar.Simdiki.HavaKonumu is null) d.KutuYaz("\uE753", Dil.C("Seç"), Dil.C("Hava durumu için şehir seç"), simge: true);
                else if (Ada.HapEkleri.Al(_baglam, "hava", KutulariYaz) is { } h) d.KutuYaz(h.Simge, h.Yazi, $"{_baglam.Ayarlar.Simdiki.HavaKonumu.Ad}, {h.Yazi}", simge: true);
                else d.KutuYaz("\uE753", "...", Dil.C("Hava durumu alınıyor"), simge: true);
                break;
            case "pil":
                var y = Windows.System.Power.PowerManager.RemainingChargePercent;
                var dolar = Windows.System.Power.PowerManager.BatteryStatus == Windows.System.Power.BatteryStatus.Charging;
                d.KutuYaz(dolar ? "\uE83E" : "\uE83F", Dil.B($"%{y}"), dolar ? Dil.B($"Pil %{y}, şarj oluyor") : Dil.B($"Pil %{y}"), simge: true);
                break;
            default:
                d.KutuYaz(_medya?.Baslik is { Length: > 0 } b ? b : Dil.C("Müzik"), _medya?.Caliyor != true ? Dil.C("Durdu") : _medya.Sanatci.Length > 0 ? _medya.Sanatci : Dil.C("Çalıyor"), _medya?.Sarki is { Length: > 0 } t ? t : Dil.C("Müzik"));
                break;
        }
    }

    public void Guncelle(DockDugmesi d)
    {
        if (d.Kimlik.StartsWith(KutuOneki, StringComparison.Ordinal)) { KutuYaz(d); return; }
        switch (d.Kimlik)
        {
            case Muzik: d.SimgeYaz(_medya?.Caliyor == true ? "\uE769" : "\uE768", _medya?.Sarki is { Length: > 0 } s ? s : Dil.C("Müzik")); break;
            case Indirilen: d.SimgeYaz("\uE896", Dil.C("İndirilenler")); break;
            case Cop: d.CopYaz(_copOge == 0 ? Dil.C("Çöp kutusu boş") : Dil.B($"Çöp kutusu, {_copOge} öğe"), 1 + Math.Min(0.35, _copOge / 150.0)); break;
        }
    }

    public void Dispose()
    {
        _baglam.BayrakDegisti -= Bayraklar;
        _copTik.Stop();
        _kutuTik.Stop();
        _medya?.Dispose();
    }

    private void Bayraklar()
    {
        var medya = _baglam.Bayrak("dock-muzik") || _baglam.Bayrak("dock-w-sarki");
        _kutuTik.IsEnabled = _baglam.Bayrak("dock-w-saat") || _baglam.Bayrak("dock-w-hava") || _baglam.Bayrak("dock-w-pil");
        if (medya && _medya is null)
        {
            _medya = new Medya();
            _medya.Degisti += _degisti;
            _medya.Baslat();
        }
        else if (!medya) { _medya?.Dispose(); _medya = null; }
        _copTik.IsEnabled = _baglam.Bayrak("dock-cop");
        if (_copTik.IsEnabled) CopaBak();
        _degisti();
    }

    private void CopaBak()
    {
        if (CopKutusu.Bak() is not { } b || b.Oge == _copOge) return;
        _copOge = b.Oge;
        _degisti();
    }

    private ContextMenu? Menu(string kimlik)
    {
        var m = new ContextMenu();
        if (kimlik == Muzik)
        {
            Ekle(m, Dil.C("Sonraki şarkı"), () => _medya?.Sonraki());
            Ekle(m, Dil.C("Önceki şarkı"), () => _medya?.Onceki());
        }
        else if (kimlik == Cop)
        {
            Ekle(m, Dil.C("Çöp kutusunu boşalt"), () =>
            {
                if (CopKutusu.Bak() is not { Oge: > 0 } || !CopKutusu.Bosalt()) return;
                if (CopKutusu.Bak() is { Oge: 0 }) Sesler.Cal(SesTuru.Kagit);
                CopaBak();
            }).IsEnabled = _copOge > 0;
        }
        else return null;
        return m;
    }

    internal static MenuItem Ekle(ItemsControl menu, string ad, Action yap, string? ikonYolu = null)
    {
        var m = new MenuItem { Header = new TextBlock { Text = ad } };
        if (ikonYolu is not null && IkonDeposu.Kucuk(ikonYolu) is { } i) m.Icon = new Image { Source = i, Width = 16, Height = 16 };
        m.Click += (_, _) => yap();
        menu.Items.Add(m);
        return m;
    }

    internal static void Ac(string yol, string arguman = "")
    {
        try { Process.Start(new ProcessStartInfo(yol, arguman) { UseShellExecute = true })?.Dispose(); }
        catch (Exception h) when (h is System.ComponentModel.Win32Exception or FileNotFoundException) { }
    }

    /// <summary>Suya dokununca ikonun altından yayılan iki yassı halka.</summary>
    public static void Halka(Canvas tuval, Point orta)
    {
        for (var i = 0; i < 2; i++)
        {
            var e = new Ellipse { Width = 150, Height = 34, StrokeThickness = 2, IsHitTestVisible = false, RenderTransformOrigin = new Point(0.5, 0.5), Opacity = 0 };
            e.SetResourceReference(Shape.StrokeProperty, "Vurgu");
            var buyu = new ScaleTransform(0.1, 0.1);
            e.RenderTransform = buyu;
            Canvas.SetLeft(e, orta.X - 75);
            Canvas.SetTop(e, orta.Y - 17);
            tuval.Children.Add(e);
            var (sure, bekle) = (TimeSpan.FromMilliseconds(620), TimeSpan.FromMilliseconds(i * 130));
            var b = new DoubleAnimation(0.1, 1, sure) { BeginTime = bekle, EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            buyu.BeginAnimation(ScaleTransform.ScaleXProperty, b);
            buyu.BeginAnimation(ScaleTransform.ScaleYProperty, b);
            var sol = new DoubleAnimation(0.8, 0, sure) { BeginTime = bekle };
            sol.Completed += (_, _) => tuval.Children.Remove(e);
            e.BeginAnimation(UIElement.OpacityProperty, sol);
        }
    }

    /// <summary>Dock'tan kaldırılan ikonun yerinde dağılan duman.</summary>
    public static void Duman(Canvas tuval, Point orta)
    {
        for (var i = 0; i < 16; i++)
        {
            var (aci, uzak, boy) = (Random.Shared.NextDouble() * Math.PI * 2, 14 + Random.Shared.NextDouble() * 34, 10 + Random.Shared.NextDouble() * 18);
            var kay = new TranslateTransform();
            var e = new Ellipse { Width = boy, Height = boy, IsHitTestVisible = false, RenderTransform = kay, Fill = new RadialGradientBrush(Color.FromArgb(190, 215, 225, 230), Color.FromArgb(0, 215, 225, 230)) };
            Canvas.SetLeft(e, orta.X - boy / 2);
            Canvas.SetTop(e, orta.Y - boy / 2);
            tuval.Children.Add(e);
            var sure = TimeSpan.FromMilliseconds(450 + Random.Shared.Next(250));
            var yumusak = new CubicEase { EasingMode = EasingMode.EaseOut };
            kay.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(Math.Cos(aci) * uzak, sure) { EasingFunction = yumusak });
            kay.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(Math.Sin(aci) * uzak - 16, sure) { EasingFunction = yumusak });
            var sol = new DoubleAnimation(0, sure);
            sol.Completed += (_, _) => tuval.Children.Remove(e);
            e.BeginAnimation(UIElement.OpacityProperty, sol);
        }
    }
}
