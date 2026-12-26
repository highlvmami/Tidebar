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

/// <summary>Dock'un uygulama dışındaki düğmeleri: müzik, indirilenler, çöp kutusu, arka planda çalışanlar.</summary>
internal sealed class DockEkleri : IDisposable
{
    public const string Cop = "*cop";
    private const string Muzik = "*muzik", Indirilen = "*indirilen", Ayar = "*ayarlar", Arka = "*arka", Hafif = "*hafif";
    private readonly Baglam _baglam;
    private readonly Action _degisti;
    private readonly DispatcherTimer _copTik = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(60) };
    private const string KutuOneki = "*w:", Akilli = KutuOneki + "akilli";
    public const string Durum = KutuOneki + "durum";
    public static bool Genis(string kimlik) => kimlik is Durum or Akilli;
    private static readonly System.Globalization.CultureInfo Tr = Dil.Kultur;
    private readonly DispatcherTimer _kutuTik = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(5) };
    private Medya? _medya;
    private long _copOge;

    /// <param name="kose">Sol alt köşedeki grup için mi. Her yer yalnızca kendi düğmelerinin işini yapar.</param>
    public DockEkleri(Baglam baglam, Action degisti, bool kose = false)
    {
        (_baglam, _degisti, _kose) = (baglam, degisti, kose);
        _bizim = Bizim();
        _hafif = HafifMod.Acik(baglam.Ayarlar.Simdiki);
        _copTik.Tick += (_, _) => CopaBak();
        _kutuTik.Tick += (_, _) => KutulariYaz();
        _agTik.Tick += (_, _) => { _agTik.Stop(); AgaBak(); };
        baglam.BayrakDegisti += Bayraklar;
        baglam.Ayarlar.Degisti += AyarDegisti;
        baglam.HapDegisti += AkilliDegisti;
        Bayraklar();
    }

    private readonly bool _kose;
    private List<string> _bizim;

    /// <summary>Uygulamalardan önce ve sonra gelen düğmeler. Yerlerini ve sıralarını kullanıcı belirler.</summary>
    public IEnumerable<string> Bas => Gorunen(Yerlesim.Dock(_baglam.Ayarlar.Simdiki).Bas);
    public IEnumerable<string> Son => Gorunen(Yanda ? [.. Yerlesim.Dock(_baglam.Ayarlar.Simdiki).Kose, .. Yerlesim.Dock(_baglam.Ayarlar.Simdiki).Son] : Yerlesim.Dock(_baglam.Ayarlar.Simdiki).Son);
    /// <summary>Sol alt köşedekiler. Dock yandayken köşe grubu olmaz, düğmeleri dock'a geçer.</summary>
    public IEnumerable<string> Kose => Yanda ? [] : Gorunen(Yerlesim.Dock(_baglam.Ayarlar.Simdiki).Kose);

    private bool Yanda => _baglam.Ayarlar.Simdiki.DockKenar != DockKenar.Alt;

    private List<string> Bizim()
    {
        var (bas, son, kose) = Yerlesim.Dock(_baglam.Ayarlar.Simdiki);
        return _kose ? Yanda ? [] : kose : [.. bas, .. son, .. Yanda ? kose : []];
    }

    private bool Var(string ek) => _bizim.Contains(ek) && _baglam.Bayrak(ek);

    private bool _hafif;

    private void AyarDegisti()
    {
        if (_hafif != HafifMod.Acik(_baglam.Ayarlar.Simdiki))
        {
            _hafif = !_hafif;
            if (Var("dock-hafif")) _degisti();
        }
        var yeni = Bizim();
        if (yeni.SequenceEqual(_bizim)) return;
        _bizim = yeni;
        Bayraklar();
    }

    /// <summary>Düğmenin eninin boyuna oranı.</summary>
    public static double Orani(string ek) => ek switch { "dock-w-sarki" => 2.7, "dock-w-saat" => 1.35, "dock-w-akilli" => 4, "dock-w-durum" => 4, _ => 1 };

    public static IReadOnlyList<AcilimOgesi> DosyaOgeleri(IReadOnlyList<string> dosyalar, string klasor) =>
    [
        .. dosyalar.Select(f => new AcilimOgesi(Path.GetFileName(f), IkonDeposu.Kucuk(f, 64), () => Ac(f))),
        new(Dil.C("Klasörü aç"), IkonDeposu.Kucuk(klasor, 64), () => Ac("explorer.exe", $"\"{klasor}\"")),
    ];

    private IEnumerable<string> Gorunen(IEnumerable<string> ekler) => ekler.Where(_baglam.Bayrak).Where(e => e switch
    {
        "dock-muzik" or "dock-w-sarki" => _medya?.Var == true,
        "dock-w-akilli" => AkilliBak() is not null,
        "dock-w-pil" => Windows.System.Power.PowerManager.BatteryStatus != Windows.System.Power.BatteryStatus.NotPresent,
        _ => true,
    }).Select(e => e switch { "dock-muzik" => Muzik, "dock-indirilen" => Indirilen, "dock-cop" => Cop, "dock-ayarlar" => Ayar, "dock-arka" => Arka, "dock-hafif" => Hafif, _ => KutuOneki + e["dock-w-".Length..] });

    public DockDugmesi Olustur(string kimlik, double boyut, Action<ContextMenu, DockDugmesi> menuAc)
    {
        if (kimlik.StartsWith(KutuOneki, StringComparison.Ordinal)) return Kutu(kimlik, boyut);
        var d = kimlik == Cop ? DockDugmesi.Cop(kimlik, boyut) : DockDugmesi.Simgeli(kimlik, "", "", boyut);
        d.MouseRightButtonUp += (_, e) => { e.Handled = true; if (Menu(kimlik) is { } m) menuAc(m, d); };
        d.Click += (_, _) =>
        {
            if (kimlik == Muzik) _medya?.CalDuraklat();
            else if (kimlik == Cop) Ac("explorer.exe", "shell:RecycleBinFolder");
            else if (kimlik == Ayar) _baglam.AyarlariAc();
            else if (kimlik == Arka) ArkaAc(d);
            else if (kimlik == Hafif) _baglam.HafifModCevir();
            else IndirilenAc(d);
        };
        if (kimlik == Indirilen) _indirilen = d;
        if (kimlik == Cop)
        {
            d.MouseEnter += (_, _) => CopaBak();
            d.AllowDrop = true;
            d.DragOver += (_, e) => { e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Move & e.AllowedEffects : DragDropEffects.None; e.Handled = true; };
            d.Drop += (_, e) =>
            {
                // Kaynak uygulama dosyayı kendisi silmesin; taşıma işini Windows'un çöp kutusu yapar.
                (e.Handled, e.Effects) = (true, DragDropEffects.None);
                if (e.Data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } f) d.Dispatcher.InvokeAsync(() => { CopeAt(Window.GetWindow(d)!, f); d.KapakAc(false); });
                else d.KapakAc(false);
            };
        }
        Guncelle(d);
        return d;
    }

    /// <summary>İndirilenler düğmesine basılınca ne açılacağını dock belirler: liste, ızgara veya yelpaze.</summary>
    public required Action<DockDugmesi, IReadOnlyList<string>, string> DosyalariAc { get; init; }
    /// <summary>Süren indirme sayısı değişti; araçlar toplanmışken de görünsün diye.</summary>
    public Action<int>? Indiriliyor { get; init; }
    public required Action HizliAc { get; init; }
    public required Action<DockDugmesi> ArkaAc { get; init; }

    private void IndirilenAc(DockDugmesi d)
    {
        var klasor = Windows.Storage.UserDataPaths.GetDefault().Downloads;
        List<string> l = [];
        try { l = [.. new DirectoryInfo(klasor).EnumerateFiles().Where(f => (f.Attributes & FileAttributes.Hidden) == 0 && !Indirme.Gecici(f.FullName)).OrderByDescending(f => f.LastWriteTimeUtc).Take(15).Select(f => f.FullName)]; }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { }
        DosyalariAc(d, l, klasor);
    }

    public void CopeAt(Window sahip, string[] dosyalar)
    {
        var ne = dosyalar.Length == 1 ? $"\"{Path.GetFileName(dosyalar[0].TrimEnd('\\'))}\"" : Dil.B($"{dosyalar.Length} öğe");
        if (MessageBox.Show(sahip, Dil.B($"{ne} çöp kutusuna taşınsın mı? Çöp kutusundan geri alabilirsin."), "Tidebar", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
        {
            if (CopKutusu.At(dosyalar)) Sesler.Cal(SesTuru.Kagit);
            else _baglam.AdadaGoster(Dil.C("Çöp kutusuna taşınamadı"));
            CopaBak();
        }
    }

    private readonly List<DockDugmesi> _kutular = [];

    private DockDugmesi Kutu(string kimlik, double boyut)
    {
        var ad = kimlik[KutuOneki.Length..];
        if (kimlik == Durum) return Kaydet(DurumDugmesi(boyut));
        if (kimlik == Akilli)
        {
            var a = DockDugmesi.Akilli(kimlik, boyut);
            a.Click += (_, _) => AkilliBak()?.Yap();
            return Kaydet(a);
        }
        var d = DockDugmesi.Kutu(kimlik, ad switch { "sarki" => 2.7, "saat" => 1.35, _ => 1 }, boyut);
        d.Click += (_, _) => _baglam.KomutCalistir("sekme:" + ad switch { "sarki" => "muzik", "saat" => "takvim", _ => ad });
        return Kaydet(d);
    }

    private DockDugmesi Kaydet(DockDugmesi d)
    {
        d.Loaded += (_, _) => { if (!_kutular.Contains(d)) _kutular.Add(d); };
        d.Unloaded += (_, _) => _kutular.Remove(d);
        Guncelle(d);
        return d;
    }

    private void KutulariYaz()
    {
        if (Var("dock-w-akilli") && AkilliBak() is not null != _akilliVar) { _degisti(); return; }
        foreach (var d in _kutular) Guncelle(d);
    }

    private readonly DispatcherTimer _agTik = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(700) };
    private IDisposable? _sesIzle;
    private (string Simge, string Ad) _ag = ("\uE774", "");
    private (double Duzey, bool Sessiz)? _sesi;
    private bool _durumAcik, _akilliVar;
    private DockDugmesi? _indirilen;
    private int _sonIndirme;

    private DockDugmesi DurumDugmesi(double boyut)
    {
        var d = DockDugmesi.Durum(Durum, boyut);
        d.Click += (_, _) => HizliAc();
        d.MouseWheel += (_, e) =>
        {
            e.Handled = true;
            if (Ses.Oku() is not { } s) return;
            if (s.Sessiz) Ses.SessizYaz(false);
            Ses.DuzeyYaz(Math.Clamp(s.Duzey + (e.Delta > 0 ? 0.04 : -0.04), 0, 1));
        };
        d.MouseUp += (_, e) => { if (e.ChangedButton == System.Windows.Input.MouseButton.Middle && Ses.Oku() is { } s) { e.Handled = true; Ses.SessizYaz(!s.Sessiz); } };
        return d;
    }

    private void DurumuIzle(bool acik)
    {
        if (acik == _durumAcik) return;
        _durumAcik = acik;
        if (!acik)
        {
            Windows.Networking.Connectivity.NetworkInformation.NetworkStatusChanged -= AgDegisti;
            _agTik.Stop();
            _sesIzle?.Dispose();
            _sesIzle = null;
            return;
        }
        Windows.Networking.Connectivity.NetworkInformation.NetworkStatusChanged += AgDegisti;
        _sesi = Ses.Oku();
        SesiBagla();
        AgaBak();
    }

    private void SesiBagla() => _sesIzle = Ses.Izle((duzey, sessiz) => _agTik.Dispatcher.InvokeAsync(() => { _sesi = (duzey, sessiz); KutulariYaz(); }));

    // Bağlanırken üst üste birkaç olay gelir; sonuncusundan biraz sonra bir kez bakılır.
    private void AgDegisti(object? s) => _agTik.Dispatcher.InvokeAsync(() => { if (!_durumAcik) return; _agTik.Stop(); _agTik.Start(); });

    private async void AgaBak()
    {
        var ag = await Task.Run<(string, string)>(() =>
        {
            try
            {
                var p = Windows.Networking.Connectivity.NetworkInformation.GetInternetConnectionProfile();
                if (p is null) return ("\uF384", Dil.C("Bağlantı yok"));
                if (!p.IsWlanConnectionProfile) return ("\uE839", Dil.C("Kablolu bağlantı"));
                return (p.GetSignalBars() switch { 1 => "\uE872", 2 => "\uE873", 3 => "\uE874", _ => "\uE701" }, p.ProfileName.Trim());
            }
            catch (Exception h) when (h is System.Runtime.InteropServices.COMException or UnauthorizedAccessException) { return ("\uE774", ""); }
        });
        if (ag == _ag || !_durumAcik) return;
        _ag = ag;
        KutulariYaz();
    }

    private void DurumYaz(DockDugmesi d)
    {
        var s = DateTime.Now;
        // Ses aygıtı değişince eski izleyici susar; beş saniyelik bakış doğru değeri getirir.
        var ses = _sesi ?? (0, true);
        var sesSimgesi = ses.Sessiz ? "\uE74F" : ses.Duzey switch { <= 0.005 => "\uE992", < 0.34 => "\uE993", < 0.67 => "\uE994", _ => "\uE995" };
        string? pil = null;
        var pilAdi = "";
        if (Windows.System.Power.PowerManager.BatteryStatus != Windows.System.Power.BatteryStatus.NotPresent)
        {
            var y = Windows.System.Power.PowerManager.RemainingChargePercent;
            var dolar = Windows.System.Power.PowerManager.BatteryStatus == Windows.System.Power.BatteryStatus.Charging;
            pil = ((char)((dolar ? 0xEBAB : 0xEBA0) + Math.Clamp((int)Math.Round(y / 10.0), 0, 10))).ToString();
            pilAdi = ", " + (dolar ? Dil.B($"Pil %{y}, şarj oluyor") : Dil.B($"Pil %{y}"));
        }
        var sesAdi = ses.Sessiz ? Dil.C("Ses kapalı") : Dil.B($"Ses %{ses.Duzey * 100:0}");
        d.DurumYaz(_ag.Simge, sesSimgesi, pil, s.ToString("HH:mm"), s.ToString("d MMM", Tr), $"{(_ag.Ad.Length > 0 ? _ag.Ad + ", " : "")}{sesAdi}{pilAdi}");
    }

    /// <summary>Sırayla: süren iş, çalan şarkı, üç saat içindeki ders. Hiçbiri yoksa bölme yoktur.</summary>
    private (string Simge, ImageSource? Kapak, string Ust, string Alt, Action Yap)? AkilliBak()
    {
        if (_baglam.SurenIs is { } i)
            return (i.Kimlik switch { "indirme" => "\uE896", "baglanti" => "\uF384", "github" => "\uE943", _ => "\uE916" }, null, i.Yazi, IsAdi(i.Kimlik), i.Eylem ?? (() => _baglam.KomutCalistir(i.Kimlik.StartsWith("sayac", StringComparison.Ordinal) ? "sekme:sayac" : "sekme:ozet")));
        if (_medya is { Var: true, Caliyor: true, Baslik.Length: > 0 })
            return ("\uE8D6", _baglam.CalanKapak, _medya.Baslik, _medya.Sanatci, () => _baglam.KomutCalistir("sekme:muzik"));
        if (DersProgrami.Siradaki(_baglam.Yan.Veri.Dersler, DateTime.Now) is { } d && (d.Suruyor || d.Bas - DateTime.Now < TimeSpan.FromHours(3)))
            return ("\uE7BE", null, d.Ders.Ad, d.Suruyor ? Dil.C("Şu an") : Dil.B($"{d.Bas:HH:mm}, {(int)Math.Ceiling((d.Bas - DateTime.Now).TotalMinutes)} dk sonra"), () => _baglam.KomutCalistir("sol-panel"));
        return null;
    }

    private static string IsAdi(string kimlik) => kimlik switch { "indirme" => Dil.C("İndiriliyor"), "baglanti" => Dil.C("İnternet yok"), "github" => "GitHub", "sayac" or "sayac-ad" => Dil.C("Sayaç"), _ => "" };

    private void AkilliDegisti()
    {
        if (_indirilen is not null && _sonIndirme != _baglam.IndirmeSayisi) { _sonIndirme = _baglam.IndirmeSayisi; Guncelle(_indirilen); }
        if (!Var("dock-w-akilli")) return;
        if (AkilliBak() is not null != _akilliVar) { _degisti(); return; }
        if (_kutular.Find(k => k.Kimlik == Akilli) is { } d) Guncelle(d);
    }

    private void KutuYaz(DockDugmesi d)
    {
        switch (d.Kimlik[KutuOneki.Length..])
        {
            case "durum": DurumYaz(d); break;
            case "akilli":
                _akilliVar = AkilliBak() is not null;
                if (AkilliBak() is { } b2) d.AkilliYaz(b2.Simge, b2.Kapak, b2.Ust, b2.Alt);
                break;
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
            case Indirilen:
                var n = _baglam.IndirmeSayisi;
                d.SimgeYaz("\uE896", n == 0 ? Dil.C("İndirilenler") : Dil.B($"İndirilenler, {n} indirme sürüyor"));
                d.Indiriyor(n);
                Indiriliyor?.Invoke(n);
                break;
            case Ayar: d.SimgeYaz("\uE713", Dil.C("Tidebar ayarları")); break;
            case Hafif: d.SimgeYaz("\uE945", _hafif ? Dil.C("Hafif moddan çık") : Dil.C("Hafif moda geç"), vurgulu: _hafif); break;
            case Arka: d.SimgeYaz("\uE70E", Dil.C("Arka planda çalışanlar")); break;
            case Cop: d.CopYaz(_copOge == 0 ? Dil.C("Çöp kutusu boş") : Dil.B($"Çöp kutusu, {_copOge} öğe"), 1 + Math.Min(0.35, _copOge / 150.0)); break;
        }
    }

    public void Dispose()
    {
        _baglam.BayrakDegisti -= Bayraklar;
        _baglam.Ayarlar.Degisti -= AyarDegisti;
        _baglam.HapDegisti -= AkilliDegisti;
        DurumuIzle(false);
        _copTik.Stop();
        _kutuTik.Stop();
        _medya?.Dispose();
    }

    private void Bayraklar()
    {
        var medya = Var("dock-muzik") || Var("dock-w-sarki") || Var("dock-w-akilli");
        _kutuTik.IsEnabled = Var("dock-w-saat") || Var("dock-w-hava") || Var("dock-w-pil") || Var("dock-w-akilli") || Var("dock-w-durum");
        DurumuIzle(Var("dock-w-durum"));
        if (medya && _medya is null)
        {
            _medya = new Medya();
            _medya.Degisti += _degisti;
            _medya.Baslat();
        }
        else if (!medya) { _medya?.Dispose(); _medya = null; }
        _copTik.IsEnabled = Var("dock-cop");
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
        else if (kimlik == Ayar)
        {
            Ekle(m, Dil.C("Tidebar ayarları"), _baglam.AyarlariAc);
            Ekle(m, Dil.C("Yerleşimi yönet"), () => _baglam.KomutCalistir("yonetim"));
        }
        else if (kimlik == Hafif) Ekle(m, _hafif ? Dil.C("Hafif moddan çık") : Dil.C("Hafif moda geç"), _baglam.HafifModCevir);
        else if (kimlik == Arka) Ekle(m, Dil.C("Görev Yöneticisi"), () => Ac("taskmgr.exe"));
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
