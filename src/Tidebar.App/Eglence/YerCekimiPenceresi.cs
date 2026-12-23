using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Tidebar.App.DockAlani;
using Tidebar.Core;
using Tidebar.Native;
using Tidebar.Render;
using static Tidebar.App.Yan.Arayuz;
using Tidebar.App.Gorsel;

namespace Tidebar.App.Eglence;

/// <summary>Masaüstündeki öğelerin kopyaları düşer ve fırlatılır. Gerçek dosyalara ve ikonların yerine dokunulmaz; pencere kapanınca masaüstü olduğu gibidir.</summary>
internal sealed class YerCekimiPenceresi : Window
{
    private const double R = 34, SatirBoy = 92, SutunEn = 82;
    private const int EnFazla = 60;
    private static YerCekimiPenceresi? s_acik;
    private readonly YerCekimi _dunya;
    private readonly List<(Cisim C, FrameworkElement O, RotateTransform A, TranslateTransform Y)> _ogeler = [];
    private readonly Func<double, bool> _kare;
    private Cisim? _tutulan;
    private Point _son;
    private long _an;

    public static void Ac(Ekran e)
    {
        if (s_acik is not null) { s_acik.Close(); return; }
        s_acik = new YerCekimiPenceresi(e);
        s_acik.Show();
        s_acik.Activate();
    }

    private YerCekimiPenceresi(Ekran e)
    {
        (Title, WindowStyle, ResizeMode, ShowInTaskbar, Topmost, WindowStartupLocation) = (Dil.C("Tidebar yer çekimi"), WindowStyle.None, ResizeMode.NoResize, false, true, WindowStartupLocation.Manual);
        (Left, Top, Width, Height) = (e.Alan.Sol / e.Olcek, e.Alan.Ust / e.Olcek, e.Alan.Genislik / e.Olcek, e.Alan.Yukseklik / e.Olcek);
        Background = Zemin();
        Foreground = Brushes.White;
        _dunya = new YerCekimi(Width, Height);
        _kare = Kare;
        var tuval = new Canvas();
        var dosyalar = Dosyalar().Take(EnFazla).ToList();
        var satir = Math.Max(1, (int)(Height / SatirBoy) - 1);
        foreach (var (yol, i) in dosyalar.Select((y, i) => (y, i)))
        {
            var c = new Cisim(R + 8 + i / satir * SutunEn, R + 8 + i % satir * SatirBoy, R) { Vx = Random.Shared.Next(-160, 220), Vy = Random.Shared.Next(-300, 60) };
            var ad = new TextBlock { Text = Path.GetFileNameWithoutExtension(yol), Boy = 11, MaxWidth = 78, TextTrimming = TextTrimming.CharacterEllipsis, HorizontalAlignment = HorizontalAlignment.Center };
            var (a, t) = (new RotateTransform(), new TranslateTransform());
            var o = new Grid
            {
                Width = 2 * R, Height = 2 * R, RenderTransformOrigin = new Point(0.5, 0.5), Cursor = Cursors.Hand, Background = Brushes.Transparent,
                RenderTransform = new TransformGroup { Children = { a, t } },
                Children = { new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { new Image { Source = IkonDeposu.Al(yol), Width = 44, Height = 44 }, ad } } },
            };
            o.MouseLeftButtonDown += (_, m) => { (_tutulan, c.Tutuluyor, _son, _an) = (c, true, m.GetPosition(this), Environment.TickCount64); CaptureMouse(); Uyan(); };
            _dunya.Cisimler.Add(c);
            _ogeler.Add((c, o, a, t));
            tuval.Children.Add(o);
        }
        var yazi = Yazi(dosyalar.Count == 0 ? Dil.C("Masaüstünde ikon yok. Çıkmak için Esc") : Dil.C("İkonları tutup fırlat. Çıkmak için Esc"), 14);
        yazi.HorizontalAlignment = HorizontalAlignment.Center;
        var cik = Dugme(Dil.C("Masaüstüne dön"), Close);
        cik.HorizontalAlignment = HorizontalAlignment.Center;
        Content = new Grid { Children = { tuval, new Border { Child = Dikey(yazi, cik), Background = new SolidColorBrush(Color.FromArgb(150, 0, 0, 0)), Kose = 14, Padding = new Thickness(16, 10, 10, 6), Margin = new Thickness(0, 60, 0, 0), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top } } };
        ((StackPanel)((Border)((Grid)Content).Children[1]).Child).Children.OfType<Button>().First().Margin = new Thickness(0, 8, 0, 4);

        MouseMove += (_, m) => Surukle(m.GetPosition(this));
        MouseLeftButtonUp += (_, _) => ReleaseMouseCapture();
        LostMouseCapture += (_, _) => { if (_tutulan is { } t) (t.Tutuluyor, _tutulan) = (false, null); Uyan(); };
        PreviewKeyDown += (_, k) => { if (k.Key == Key.Escape) Close(); };
        Loaded += (_, _) => Uyan();
        Closed += (_, _) => { s_acik = null; _ogeler.Clear(); };
    }

    private static IEnumerable<string> Dosyalar()
    {
        foreach (var k in (Environment.SpecialFolder[])[Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.CommonDesktopDirectory])
        {
            string[] l;
            try { l = Directory.GetFileSystemEntries(Environment.GetFolderPath(k)); }
            catch (Exception h) when (h is IOException or UnauthorizedAccessException) { continue; }
            foreach (var y in l) if ((File.GetAttributes(y) & (FileAttributes.Hidden | FileAttributes.System)) == 0) yield return y;
        }
    }

    private static Brush Zemin()
    {
        try
        {
            if (Native.Masaustu.DuvarKagidi() is { } y && File.Exists(y))
            {
                var r = new BitmapImage();
                r.BeginInit();
                (r.CacheOption, r.DecodePixelWidth, r.UriSource) = (BitmapCacheOption.OnLoad, 1920, new Uri(y));
                r.EndInit();
                r.Freeze();
                return new ImageBrush(r) { Stretch = Stretch.UniformToFill };
            }
        }
        catch (Exception h) when (h is IOException or NotSupportedException or FileFormatException) { }
        return Kaynak<Brush>("Zemin");
    }

    private void Uyan() { _dunya.Uyandir(); AnimasyonMotoru.Baslat(_kare, "yercekimi"); }

    private void Surukle(Point n)
    {
        if (_tutulan is not { } t) return;
        var sn = Math.Max(0.008, (Environment.TickCount64 - _an) / 1000.0);
        // Son hareketin hızı, bırakınca fırlatma hızı olur.
        (t.Vx, t.Vy) = (Math.Clamp(0.6 * t.Vx + 0.4 * (n.X - _son.X) / sn, -3000, 3000), Math.Clamp(0.6 * t.Vy + 0.4 * (n.Y - _son.Y) / sn, -3000, 3000));
        (t.X, t.Y, _son, _an) = (n.X, n.Y, n, Environment.TickCount64);
        Uyan();
    }

    private bool Kare(double sn)
    {
        var suruyor = _dunya.Ilerle(sn);
        foreach (var (c, _, a, y) in _ogeler) (a.Angle, y.X, y.Y) = (c.Aci, c.X - R, c.Y - R);
        return suruyor && _ogeler.Count > 0;
    }
}
