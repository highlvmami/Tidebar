using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Tidebar.Native;

namespace Tidebar.App.EkranArac;

/// <summary>İmlecin olduğu ekranın donmuş görüntüsü üstünde alan veya renk seçtirir. Esc vazgeçer.</summary>
internal sealed class AlanSecici : Window
{
    private readonly Ekran _ekran;
    private readonly byte[] _veri;
    private readonly BitmapSource _goruntu;
    private readonly bool _renkSec;
    // Dört ayrı dikdörtgen: tek delikli şekil her harekette bütün ekranı yeniden çizdiriyordu.
    private readonly System.Windows.Shapes.Rectangle[] _karartma = [new(), new(), new(), new()];
    private readonly Canvas _karartmaAlani = new() { IsHitTestVisible = false };
    private readonly Border _cerceve = new() { BorderThickness = new Thickness(1.5), IsHitTestVisible = false, Visibility = Visibility.Collapsed, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
    private readonly Border _etiket;
    private readonly TextBlock _yazi = new() { FontSize = 13, Foreground = Brushes.White };
    private readonly Border _ornek = new() { Width = 22, Height = 22, CornerRadius = new CornerRadius(6), Margin = new Thickness(0, 0, 8, 0), Visibility = Visibility.Collapsed };
    private Point? _bas;

    public AlanSecici(bool renk)
    {
        _renkSec = renk;
        var i = Pencere.Imlec();
        _ekran = Ekran.Hepsi().FirstOrDefault(e => i.X >= e.Alan.Sol && i.X < e.Alan.Sag && i.Y >= e.Alan.Ust && i.Y < e.Alan.Alt) ?? Ekran.Hepsi().First(e => e.Ana);
        using (var y = new EkranYakala(_ekran.Alan)) _veri = y.Al();
        _goruntu = BitmapSource.Create(_ekran.Alan.Genislik, _ekran.Alan.Yukseklik, 96, 96, PixelFormats.Bgra32, null, _veri, _ekran.Alan.Genislik * 4);
        _goruntu.Freeze();
        (WindowStyle, ResizeMode, ShowInTaskbar, Topmost, Cursor) = (WindowStyle.None, ResizeMode.NoResize, false, true, Cursors.Cross);
        WindowStartupLocation = WindowStartupLocation.Manual;
        Title = renk ? "Tidebar renk seçici" : "Tidebar alan seçimi";
        var (en, boy) = (_ekran.Alan.Genislik / _ekran.Olcek, _ekran.Alan.Yukseklik / _ekran.Olcek);
        _cerceve.BorderBrush = Yan.Arayuz.Kaynak<Brush>("Vurgu");
        _etiket = new Border { Background = Yan.Arayuz.Kaynak<Brush>("Zemin"), CornerRadius = new CornerRadius(9), Padding = new Thickness(10, 6, 10, 6), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false, Child = new StackPanel { Orientation = Orientation.Horizontal, Children = { _ornek, _yazi } } };
        _yazi.Text = renk ? "Bir renge tıkla, Esc vazgeçer" : "Alanı sürükleyerek seç, Esc vazgeçer";
        _etiket.Margin = new Thickness(en / 2 - 130, 40, 0, 0);
        foreach (var k in _karartma) { k.Fill = new SolidColorBrush(Color.FromArgb(110, 0, 0, 0)); _karartmaAlani.Children.Add(k); }
        if (!renk) Karart(new Rect(0, 0, 0, 0), en, boy);
        Content = new Grid { Children = { new Image { Source = _goruntu, Stretch = Stretch.Fill }, _karartmaAlani, _cerceve, _etiket } };
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { e.Handled = true; DialogResult = false; } };
        MouseRightButtonUp += (_, _) => DialogResult = false;
        Loaded += (_, _) => Activate();
    }

    public (BitmapSource Resim, Dikdortgen Alan)? Sonuc { get; private set; }
    public string? Renk { get; private set; }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var (p, a) = (new WindowInteropHelper(this).Handle, _ekran.Alan);
        Pencere.EnUsteYerlestir(p, a.Sol, a.Ust, a.Genislik, a.Yukseklik);
        Pencere.EnUsteYerlestir(p, a.Sol, a.Ust, a.Genislik, a.Yukseklik);
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        var n = e.GetPosition(this);
        if (_renkSec) { Renk = RenkAl(n); DialogResult = true; return; }
        _bas = n;
        CaptureMouse();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var n = e.GetPosition(this);
        if (_renkSec)
        {
            _yazi.Text = RenkAl(n);
            _ornek.Visibility = Visibility.Visible;
            _ornek.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(_yazi.Text));
            _etiket.Margin = new Thickness(Math.Min(n.X + 18, ActualWidth - 130), Math.Min(n.Y + 18, ActualHeight - 50), 0, 0);
            return;
        }
        if (_bas is not { } b) return;
        var r = new Rect(b, n);
        Karart(r, ActualWidth, ActualHeight);
        _cerceve.Visibility = Visibility.Visible;
        (_cerceve.Margin, _cerceve.Width, _cerceve.Height) = (new Thickness(r.X, r.Y, 0, 0), r.Width, r.Height);
        _yazi.Text = $"{r.Width * _ekran.Olcek:0} × {r.Height * _ekran.Olcek:0}";
        _etiket.Margin = new Thickness(r.X, r.Bottom + 8 > ActualHeight - 40 ? Math.Max(0, r.Y - 40) : r.Bottom + 8, 0, 0);
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (_bas is not { } b) return;
        _bas = null;
        ReleaseMouseCapture();
        var r = new Rect(b, e.GetPosition(this));
        var o = _ekran.Olcek;
        var (x, y) = (Math.Max(0, (int)(r.X * o)), Math.Max(0, (int)(r.Y * o)));
        var (en, boy) = (Math.Min((int)(r.Width * o), _goruntu.PixelWidth - x), Math.Min((int)(r.Height * o), _goruntu.PixelHeight - y));
        if (en < 4 || boy < 4) return;
        var kesik = new WriteableBitmap(new CroppedBitmap(_goruntu, new Int32Rect(x, y, en, boy)));
        kesik.Freeze();
        Sonuc = (kesik, new Dikdortgen(_ekran.Alan.Sol + x, _ekran.Alan.Ust + y, _ekran.Alan.Sol + x + en, _ekran.Alan.Ust + y + boy));
        DialogResult = true;
    }

    private void Karart(Rect r, double en, double boy)
    {
        Rect[] y = [new(0, 0, en, r.Y), new(0, r.Bottom, en, Math.Max(0, boy - r.Bottom)), new(0, r.Y, r.X, r.Height), new(r.Right, r.Y, Math.Max(0, en - r.Right), r.Height)];
        for (var i = 0; i < 4; i++) { Canvas.SetLeft(_karartma[i], y[i].X); Canvas.SetTop(_karartma[i], y[i].Y); (_karartma[i].Width, _karartma[i].Height) = (y[i].Width, y[i].Height); }
    }

    private string RenkAl(Point n)
    {
        var x = Math.Clamp((int)(n.X * _ekran.Olcek), 0, _goruntu.PixelWidth - 1);
        var y = Math.Clamp((int)(n.Y * _ekran.Olcek), 0, _goruntu.PixelHeight - 1);
        var i = (y * _goruntu.PixelWidth + x) * 4;
        return $"#{_veri[i + 2]:X2}{_veri[i + 1]:X2}{_veri[i]:X2}";
    }
}
