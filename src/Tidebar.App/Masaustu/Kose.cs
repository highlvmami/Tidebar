using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Core.Modul;
using Tidebar.Native;
using Tidebar.Render;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Masaustu;

/// <summary>İmleç köşede kısa süre durunca seçili komutu çalıştırır.</summary>
internal sealed class KoseModulu(Baglam baglam) : IModul
{
    private const int Pay = 2, Bekle = 3, SolDugme = 1;
    private readonly DispatcherTimer _tik = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(100) };
    private int _kose = -1, _sure;

    public void Baslat() { _tik.Tick += Bak; _tik.Start(); }
    public void Durdur() { _tik.Stop(); _tik.Tick -= Bak; }

    private void Bak(object? s, EventArgs e)
    {
        var (x, y) = Pencere.Imlec();
        var k = baglam.Izleyici.TamEkran != 0 || Native.Masaustu.TusBasili(SolDugme) ? -1 : Bul(x, y);
        if (k != _kose) { (_kose, _sure) = (k, 0); return; }
        // Köşeden çıkmadan ikinci kez çalışmaz.
        if (k < 0 || ++_sure != Bekle) return;
        if (baglam.Ayarlar.Simdiki.Koseler.ElementAtOrDefault(k) is { Length: > 0 } komut) baglam.KomutCalistir(komut);
    }

    private static int Bul(int x, int y)
    {
        foreach (var e in Ekran.Hepsi())
        {
            var a = e.Alan;
            if (x < a.Sol || x >= a.Sag || y < a.Ust || y >= a.Alt) continue;
            var (sol, sag, ust, alt) = (x - a.Sol < Pay, a.Sag - x <= Pay, y - a.Ust < Pay, a.Alt - y <= Pay);
            return sol && ust ? 0 : sag && ust ? 1 : sol && alt ? 2 : sag && alt ? 3 : -1;
        }
        return -1;
    }
}

/// <summary>Öndeki pencerenin arkasına karartma koyar.</summary>
internal sealed class OdakModulu(Baglam baglam) : IModul
{
    private readonly DispatcherTimer _tik = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(250) };
    private readonly List<(Window P, nint T)> _perdeler = [];
    private nint _onde;

    public void Baslat()
    {
        foreach (var e in Ekran.Hepsi())
        {
            var p = MasaustuModulleri.Ortu(e.Alan, e.Olcek, new Border { Background = new SolidColorBrush(Color.FromArgb(150, 0, 0, 0)) }, ustte: false);
            p.Show();
            _perdeler.Add((p, new WindowInteropHelper(p).Handle));
        }
        _tik.Tick += Bak;
        _tik.Start();
        baglam.OlayBildir("odak");
        Bak(null, EventArgs.Empty);
    }

    public void Durdur()
    {
        _tik.Stop();
        _tik.Tick -= Bak;
        foreach (var (p, _) in _perdeler) p.Close();
        _perdeler.Clear();
        _onde = 0;
    }

    private void Bak(object? s, EventArgs e)
    {
        var p = AcikPencereler.Ondeki();
        if (p == _onde || p == 0) return;
        // Ada, dock ve paneller zaten en üsttedir; onlara geçince karartma yerinde kalır.
        if (IzgaraModulu.Pencereler(baglam).All(x => x.Tutamac != p)) return;
        _onde = p;
        foreach (var (_, t) in _perdeler) Native.Masaustu.ArkasinaKoy(t, p);
    }
}

/// <summary>Boştayken saatli bekleme ekranı.</summary>
internal sealed class BeklemeModulu(Baglam baglam) : IModul
{
    private readonly DispatcherTimer _tik = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(15) };
    private List<BeklemePenceresi> _acik = [];
    private Func<IEnumerable<Komut.Komut>>? _komutlar;

    public void Baslat()
    {
        _tik.Tick += Bak;
        _tik.Start();
        baglam.KomutKaynaklari.Add(_komutlar = () => [new("bekleme", Dil.C("Bekleme ekranını göster"), "\uE7F4", Goster)]);
    }

    public void Durdur()
    {
        _tik.Stop();
        _tik.Tick -= Bak;
        baglam.KomutKaynaklari.Remove(_komutlar!);
        Kapat();
    }

    private void Bak(object? s, EventArgs e)
    {
        // Kilit ekranının arkasında kimse görmez, orada boşuna çizmesin.
        if (_acik.Count > 0) { if (Guc.Kilitli) Kapat(); return; }
        if (KullanimDurumu.Bosta < TimeSpan.FromMinutes(Math.Clamp(baglam.Ayarlar.Simdiki.BeklemeDakika, 1, 120))) return;
        if (baglam.Izleyici.TamEkran != 0 || KullanimDurumu.KayitVeyaGorusme || Native.Masaustu.EkranAcikKalsinIsteniyor() || Guc.Kilitli) return;
        Goster();
    }

    private void Goster()
    {
        if (_acik.Count > 0) return;
        _acik = [.. Ekran.Hepsi().Select(e => new BeklemePenceresi(e, Kapat))];
        foreach (var p in _acik) p.Show();
        _acik[0].Activate();
    }

    private void Kapat()
    {
        var l = _acik;
        _acik = [];
        foreach (var p in l) p.Close();
    }
}

internal sealed class BeklemePenceresi : Window
{
    private readonly TextBlock _saat = Yazi("", 120);
    private readonly TextBlock _gun = Yazi("", 24, soluk: true);
    private readonly TranslateTransform _yer = new();
    private readonly TranslateTransform[] _dalgalar = [new(), new(), new()];
    private readonly DispatcherTimer _tik = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(66) };
    private Point? _ilk;
    private double _t;

    public BeklemePenceresi(Ekran e, Action kapat)
    {
        (WindowStyle, ResizeMode, ShowInTaskbar, Topmost, WindowStartupLocation, Cursor, Title) = (WindowStyle.None, ResizeMode.NoResize, false, true, WindowStartupLocation.Manual, Cursors.None, Dil.C("Tidebar bekleme ekranı"));
        (Left, Top, Width, Height) = (e.Alan.Sol / e.Olcek, e.Alan.Ust / e.Olcek, e.Alan.Genislik / e.Olcek, e.Alan.Yukseklik / e.Olcek);
        var (z, v) = (Tema.Hazir[0], Palet.Tek.Vurgu);
        Background = new SolidColorBrush(Color.FromRgb(4, 12, 19));
        Foreground = new SolidColorBrush(Color.FromRgb(234, 246, 245));
        _saat.FontWeight = FontWeights.Light;
        (_saat.HorizontalAlignment, _gun.HorizontalAlignment) = (HorizontalAlignment.Center, HorizontalAlignment.Center);
        var izgara = new Grid { ClipToBounds = true };
        for (var i = 0; i < 3; i++)
        {
            var g = new StreamGeometry();
            using (var c = g.Open())
            {
                c.BeginFigure(new Point(-400, 400), true, true);
                for (var x = -400.0; x <= Width + 400; x += 40) c.LineTo(new Point(x, 60 + 26 * Math.Sin(x / 200 * Math.PI * (1 - i * 0.2) + i)), true, true);
                c.LineTo(new Point(Width + 400, 400), true, false);
            }
            g.Freeze();
            izgara.Children.Add(new Path { Data = g, Fill = new SolidColorBrush(Color.FromArgb((byte)(26 + i * 12), v.R, v.G, v.B)), RenderTransform = _dalgalar[i], VerticalAlignment = VerticalAlignment.Bottom, Height = 200 - i * 40, Stretch = Stretch.None });
        }
        izgara.Children.Add(new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, RenderTransform = _yer, Children = { _saat, _gun } });
        Content = izgara;
        _tik.Tick += (_, _) => Kare();
        Loaded += (_, _) => { Kare(); _tik.Start(); };
        Closed += (_, _) => _tik.Stop();
        PreviewKeyDown += (_, _) => kapat();
        PreviewMouseDown += (_, _) => kapat();
        PreviewMouseMove += (_, o) =>
        {
            // Pencere açılınca Windows bir kez sahte fare hareketi gönderir.
            var n = o.GetPosition(this);
            if (_ilk is not { } i) { _ilk = n; return; }
            if ((n - i).Length > 8) kapat();
        };
    }

    private void Kare()
    {
        var s = DateTime.Now;
        (_saat.Text, _gun.Text) = (s.ToString("HH.mm"), s.ToString(Dil.GunBicimi));
        if (AnimasyonMotoru.HareketAzalt) return;
        _t += 0.066;
        for (var i = 0; i < 3; i++) (_dalgalar[i].X, _dalgalar[i].Y) = (180 * Math.Sin(_t * 0.11 * (i + 1)), 8 * Math.Sin(_t * 0.5 + i));
        // Yazı yavaşça gezer, ekranda iz bırakmaz.
        (_yer.X, _yer.Y) = (Width * 0.12 * Math.Sin(_t * 0.021), Height * 0.12 * Math.Sin(_t * 0.034) - 60);
    }
}

/// <summary>İmleci izleyen küçük noktalar. Her nokta küçük bir penceredir, bütün ekranı yeniden çizmekten ucuzdur.</summary>
internal sealed class ImlecIziModulu(Baglam baglam) : IModul
{
    private const int Adet = 7;
    private readonly DispatcherTimer _bak = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(50) };
    private readonly List<(Window P, nint T, double Boy)> _noktalar = [];
    private readonly (double X, double Y)[] _yer = new (double, double)[Adet];
    private (int X, int Y) _son;
    private bool _acik;

    public void Baslat() { _bak.Tick += Bak; _bak.Start(); _son = Pencere.Imlec(); }

    public void Durdur()
    {
        _bak.Stop();
        _bak.Tick -= Bak;
        _acik = false;
        foreach (var (p, _, _) in _noktalar) p.Close();
        _noktalar.Clear();
    }

    private void Bak(object? s, EventArgs e)
    {
        var n = Pencere.Imlec();
        if (n == _son || _acik || AnimasyonMotoru.HareketAzalt || baglam.Izleyici.TamEkran != 0) { _son = n; return; }
        _son = n;
        if (_noktalar.Count == 0) Olustur();
        for (var i = 0; i < Adet; i++) _yer[i] = (n.X, n.Y);
        _acik = true;
        foreach (var (p, _, _) in _noktalar) p.Visibility = Visibility.Visible;
        AnimasyonMotoru.Baslat(Kare, "imlec-iz");
    }

    private void Olustur()
    {
        for (var i = 0; i < Adet; i++)
        {
            var boy = 13.0 - i * 1.4;
            var nokta = new Ellipse { Opacity = 0.7 - i * 0.08 };
            nokta.SetResourceReference(Shape.FillProperty, "Vurgu");
            var p = MasaustuModulleri.Ortu(new Dikdortgen(-50, -50, -50 + (int)boy, -50 + (int)boy), 1, nokta, ustte: true);
            p.Show();
            _noktalar.Add((p, new WindowInteropHelper(p).Handle, boy));
        }
    }

    private bool Kare(double saniye)
    {
        if (!_acik) return false;
        var n = Pencere.Imlec();
        double hx = n.X + 6, hy = n.Y + 8, fark = 0;
        for (var i = 0; i < Adet; i++)
        {
            var k = 1 - Math.Exp(-saniye * (30 - i * 2));
            _yer[i] = (_yer[i].X + (hx - _yer[i].X) * k, _yer[i].Y + (hy - _yer[i].Y) * k);
            fark = Math.Max(fark, Math.Abs(hx - _yer[i].X) + Math.Abs(hy - _yer[i].Y));
            var b = _noktalar[i].Boy;
            Pencere.EnUsteYerlestir(_noktalar[i].T, (int)(_yer[i].X - b / 2), (int)(_yer[i].Y - b / 2), (int)b, (int)b);
            (hx, hy) = _yer[i];
        }
        if (fark > 0.8) return true;
        _acik = false;
        foreach (var (p, _, _) in _noktalar) p.Visibility = Visibility.Hidden;
        return false;
    }
}

/// <summary>Kendi çizdiğimiz ok imleci. Yalnızca oturum için geçerlidir, kayıtlı imleç ayarı değişmez.</summary>
internal sealed class ImlecPaketiModulu(Baglam baglam) : IModul
{
    private (int, Color) _son;

    public void Baslat()
    {
        baglam.Ayarlar.Degisti += Uygula;
        Palet.Tek.Degisti += Uygula;
        Uygula();
    }

    public void Durdur()
    {
        baglam.Ayarlar.Degisti -= Uygula;
        Palet.Tek.Degisti -= Uygula;
        _son = default;
        Native.Masaustu.GeriAl(Yollar.Varsayilan.GeciciDurum, "imlec");
    }

    private void Uygula()
    {
        var paket = baglam.Ayarlar.Simdiki.ImlecPaketi;
        var renk = paket switch { 1 => Color.FromRgb(20, 20, 20), 2 => Colors.White, _ => Palet.Tek.Vurgu };
        if (_son == (paket, renk)) return;
        _son = (paket, renk);
        var boy = paket == 2 ? 64 : 32;
        var ok = Geometry.Parse("M2,2 L2,24 L8,18.5 L12,27.5 L16,25.7 L12.2,17 L20,17 Z");
        var kenar = new Pen(paket == 1 ? Brushes.White : new SolidColorBrush(Color.FromRgb(12, 20, 28)), 1.6) { LineJoin = PenLineJoin.Round };
        var g = new DrawingVisual();
        using (var c = g.RenderOpen()) { c.PushTransform(new ScaleTransform(boy / 32.0, boy / 32.0)); c.DrawGeometry(new SolidColorBrush(renk), kenar, ok); }
        var r = new System.Windows.Media.Imaging.RenderTargetBitmap(boy, boy, 96, 96, PixelFormats.Pbgra32);
        r.Render(g);
        var v = new byte[boy * boy * 4];
        new System.Windows.Media.Imaging.FormatConvertedBitmap(r, PixelFormats.Bgra32, null, 0).CopyPixels(v, boy * 4, 0);
        const uint NormalOk = 32512;
        Native.Masaustu.ImlecDegistir(Yollar.Varsayilan.GeciciDurum, NormalOk, v, boy, boy / 16, boy / 16);
    }
}
