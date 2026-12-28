using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using Tidebar.App.Gorsel;
using Tidebar.Native;

namespace Tidebar.App.EkranArac;

/// <summary>İki nokta arasını ölçer. Saydam bir örtüdür, ekranın görüntüsünü almaz. Shift çizgiyi yatay veya dikey tutar, Esc kapatır.</summary>
internal sealed class Cetvel : Window
{
    private const double Uc = 7;
    private static Cetvel? s_acik;
    private readonly Ekran _ekran;
    private readonly Line[] _cizgiler = [new(), new(), new(), new(), new(), new()];
    private readonly TextBlock _yazi = new() { Boy = 13, Text = Dil.C("İki nokta arasını sürükle. Shift düz tutar, Esc kapatır") };
    private readonly Border _etiket;
    private Point? _bas;

    public static void Ac()
    {
        if (s_acik is { } a) { a.Activate(); return; }
        (s_acik = new Cetvel()).Show();
    }

    private Cetvel()
    {
        var i = Pencere.Imlec();
        _ekran = Ekran.Hepsi().FirstOrDefault(e => i.X >= e.Alan.Sol && i.X < e.Alan.Sag && i.Y >= e.Alan.Ust && i.Y < e.Alan.Alt) ?? Ekran.Hepsi().First(e => e.Ana);
        (WindowStyle, ResizeMode, AllowsTransparency, ShowInTaskbar, Topmost, Cursor) = (WindowStyle.None, ResizeMode.NoResize, true, false, true, Cursors.Cross);
        // Tamamen saydam piksel tıklamayı almaz.
        Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0));
        WindowStartupLocation = WindowStartupLocation.Manual;
        Title = Dil.C("Tidebar ekran cetveli");
        _yazi.SetResourceReference(TextBlock.ForegroundProperty, "Metin");
        _etiket = new Border { Background = Yan.Arayuz.Kaynak<Brush>("Zemin"), Kose = 9, Padding = new Thickness(10, 6, 10, 6), Child = _yazi, IsHitTestVisible = false };
        var tuval = new Canvas();
        // Önce koyu, üstüne renkli çizgi: açık ve koyu zeminde de görünür.
        for (var n = 0; n < _cizgiler.Length; n++)
        {
            var c = _cizgiler[n];
            (c.StrokeThickness, c.IsHitTestVisible, c.Visibility) = (n < 3 ? 4 : 1.5, false, Visibility.Collapsed);
            if (n < 3) c.Stroke = new SolidColorBrush(Color.FromArgb(150, 0, 0, 0)); else c.SetResourceReference(Shape.StrokeProperty, "Vurgu");
            tuval.Children.Add(c);
        }
        tuval.Children.Add(_etiket);
        Content = tuval;
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { e.Handled = true; Close(); } };
        MouseRightButtonUp += (_, _) => Close();
        Loaded += (_, _) =>
        {
            Activate();
            Canvas.SetLeft(_etiket, (ActualWidth - _etiket.ActualWidth) / 2);
            Canvas.SetTop(_etiket, 60);
        };
        Closed += (_, _) => s_acik = null;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var (p, a) = (new WindowInteropHelper(this).Handle, _ekran.Alan);
        // İkincisi, başka ölçekli ekrana geçerken bozulan boyutu düzeltir.
        Pencere.EnUsteYerlestir(p, a.Sol, a.Ust, a.Genislik, a.Yukseklik);
        Pencere.EnUsteYerlestir(p, a.Sol, a.Ust, a.Genislik, a.Yukseklik);
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        _bas = e.GetPosition(this);
        CaptureMouse();
        Ciz(_bas.Value, _bas.Value);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_bas is { } b) Ciz(b, e.GetPosition(this));
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        // Ölçü ekranda kalır, yeni sürükleme yeni ölçü başlatır.
        _bas = null;
        ReleaseMouseCapture();
    }

    private void Ciz(Point a, Point b)
    {
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)) b = Math.Abs(b.X - a.X) >= Math.Abs(b.Y - a.Y) ? new Point(b.X, a.Y) : new Point(a.X, b.Y);
        var o = _ekran.Olcek;
        var (en, boy) = (Math.Abs(Math.Round(b.X * o) - Math.Round(a.X * o)), Math.Abs(Math.Round(b.Y * o) - Math.Round(a.Y * o)));
        var v = b - a;
        // Uçlardaki kısa çizgiler ölçü çizgisine diktir.
        var dik = v.Length < 0.5 ? new Vector(0, Uc) : new Vector(-v.Y, v.X) / v.Length * Uc;
        (Point, Point)[] yer = [(a, b), (a - dik, a + dik), (b - dik, b + dik)];
        for (var n = 0; n < _cizgiler.Length; n++)
        {
            var (c, (p, q)) = (_cizgiler[n], yer[n % 3]);
            (c.X1, c.Y1, c.X2, c.Y2, c.Visibility) = (p.X, p.Y, q.X, q.Y, Visibility.Visible);
        }
        _yazi.Text = en == 0 || boy == 0 ? Dil.B($"{en + boy:0} piksel") : Dil.B($"{Math.Sqrt(en * en + boy * boy):0} piksel, yatay {en:0}, dikey {boy:0}");
        _etiket.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var boyut = _etiket.DesiredSize;
        Canvas.SetLeft(_etiket, Math.Clamp(b.X + 16, 0, Math.Max(0, ActualWidth - boyut.Width)));
        Canvas.SetTop(_etiket, b.Y + 16 + boyut.Height > ActualHeight ? b.Y - 16 - boyut.Height : b.Y + 16);
    }
}
