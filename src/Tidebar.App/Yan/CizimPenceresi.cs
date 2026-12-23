using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Tidebar.App.Gorsel;
using Tidebar.Core;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Yan;

/// <summary>Kalem, fosforlu ve silgiyle çizilen tahta. Çizim kendiliğinden saklanır, resim olarak kaydedilir veya kopyalanır.</summary>
internal sealed class CizimPenceresi : AracPenceresi
{
    private static readonly Color[] Renkler = [Color.FromRgb(31, 41, 55), Color.FromRgb(220, 38, 38), Color.FromRgb(234, 138, 0), Color.FromRgb(22, 145, 72), Color.FromRgb(20, 130, 150), Color.FromRgb(37, 99, 235), Color.FromRgb(147, 51, 234)];
    private readonly InkCanvas _tahta = new() { Background = Brushes.White, Cursor = Cursors.Pen, UseCustomCursor = false };
    private readonly Stack<(StrokeCollection Eklenen, StrokeCollection Silinen)> _geri = new(), _ileri = new();
    private readonly DispatcherTimer _gecikme = new() { Interval = TimeSpan.FromSeconds(2) };
    private Color _renk = Renkler[0];
    private double _kalinlik = 3;
    private bool _fosforlu, _uygulaniyor;

    public CizimPenceresi() : base(Dil.C("Tidebar çizim tahtası"), 980, 700)
    {
        System.Windows.Automation.AutomationProperties.SetName(_tahta, Dil.C("Çizim alanı"));
        Yukle();
        _tahta.Strokes.StrokesChanged += Degisti;
        _gecikme.Tick += (_, _) => Sakla();
        Closing += (_, _) => { if (_gecikme.IsEnabled) Sakla(); };

        var arac = new WrapPanel { Margin = new Thickness(0, 0, 0, 10), VerticalAlignment = VerticalAlignment.Center };
        foreach (var (r, ad) in Renkler.Zip((string[])[Dil.C("Siyah"), Dil.C("Kırmızı"), Dil.C("Turuncu"), Dil.C("Yeşil"), Dil.C("Su yeşili"), Dil.C("Mavi"), Dil.C("Mor")]))
        {
            var d = Simge("", ad, () => { _renk = r; Uygula(); }, 34);
            d.Content = new Ellipse { Width = 20, Height = 20, Fill = new SolidColorBrush(r), Stroke = Brushes.White, StrokeThickness = 1.5 };
            arac.Children.Add(d);
        }
        var kal = new Slider { Minimum = 1, Maximum = 24, Value = _kalinlik, Width = 110, Margin = new Thickness(10, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center, IsMoveToPointEnabled = true };
        System.Windows.Automation.AutomationProperties.SetName(kal, Dil.C("Kalınlık"));
        kal.ToolTip = Dil.C("Kalınlık");
        kal.ValueChanged += (_, e) => { _kalinlik = e.NewValue; Uygula(); };
        arac.Children.Add(kal);
        foreach (var d in (Button[])[
            Dugme(Dil.C("Kalem"), () => { _fosforlu = false; Uygula(); }), Dugme(Dil.C("Fosforlu"), () => { _fosforlu = true; Uygula(); }), Dugme(Dil.C("Silgi"), () => _tahta.EditingMode = InkCanvasEditingMode.EraseByStroke), Dugme(Dil.C("Seç"), () => _tahta.EditingMode = InkCanvasEditingMode.Select),
            Dugme(Dil.C("Geri al"), () => Oynat(_geri, _ileri, true)), Dugme(Dil.C("Yinele"), () => Oynat(_ileri, _geri, false)), Dugme(Dil.C("Temizle"), () => _tahta.Strokes.Remove(_tahta.Strokes.Clone().Count == 0 ? [] : new StrokeCollection(_tahta.Strokes))),
            Dugme(Dil.C("Kopyala"), () => { if (Resim() is { } r) Sekmeler.Pano.Yaz(r); }), Dugme(Dil.C("Resim olarak kaydet"), Kaydet)])
        { d.Margin = new Thickness(0, 0, 6, 4); arac.Children.Add(d); }
        DockPanel.SetDock(arac, Dock.Top);
        Content = new DockPanel { Margin = new Thickness(18, 14, 18, 18), Children = { arac, new Border { Kose = 12, BorderThickness = new Thickness(1), BorderBrush = Kaynak<Brush>("Ortu33"), Child = _tahta } } };
        PreviewKeyDown += (_, e) =>
        {
            if (Keyboard.Modifiers != ModifierKeys.Control) return;
            if (e.Key == Key.Z) { e.Handled = true; Oynat(_geri, _ileri, true); }
            else if (e.Key == Key.Y) { e.Handled = true; Oynat(_ileri, _geri, false); }
            else if (e.Key == Key.S) { e.Handled = true; Kaydet(); }
        };
        Uygula();
    }

    private void Uygula()
    {
        _tahta.EditingMode = InkCanvasEditingMode.Ink;
        var k = _fosforlu ? _kalinlik * 4 : _kalinlik;
        _tahta.DefaultDrawingAttributes = new DrawingAttributes { Color = _renk, Width = k, Height = k, FitToCurve = true, IsHighlighter = _fosforlu };
    }

    private void Degisti(object s, StrokeCollectionChangedEventArgs e)
    {
        _gecikme.Stop();
        _gecikme.Start();
        if (_uygulaniyor) return;
        _geri.Push((e.Added, e.Removed));
        _ileri.Clear();
    }

    private void Oynat(Stack<(StrokeCollection Eklenen, StrokeCollection Silinen)> al, Stack<(StrokeCollection, StrokeCollection)> koy, bool geri)
    {
        if (!al.TryPop(out var a)) return;
        _uygulaniyor = true;
        var (cikar, ekle) = geri ? (a.Eklenen, a.Silinen) : (a.Silinen, a.Eklenen);
        foreach (var c in cikar) _tahta.Strokes.Remove(c);
        foreach (var c in ekle) if (!_tahta.Strokes.Contains(c)) _tahta.Strokes.Add(c);
        _uygulaniyor = false;
        koy.Push(a);
    }

    private void Yukle()
    {
        try
        {
            if (!File.Exists(Yollar.Varsayilan.Cizim)) return;
            using var d = File.OpenRead(Yollar.Varsayilan.Cizim);
            _tahta.Strokes = new StrokeCollection(d);
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException or ArgumentException) { }
    }

    private void Sakla()
    {
        _gecikme.Stop();
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Yollar.Varsayilan.Cizim)!);
            var gecici = Yollar.Varsayilan.Cizim + ".yeni";
            using (var d = File.Create(gecici)) _tahta.Strokes.Save(d);
            File.Move(gecici, Yollar.Varsayilan.Cizim, overwrite: true);
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { }
    }

    private RenderTargetBitmap? Resim()
    {
        if (_tahta.ActualWidth < 1 || _tahta.ActualHeight < 1) return null;
        // İki kat çözünürlük: büyütünce çizgiler pürüzlenmesin.
        var (en, boy) = (_tahta.ActualWidth, _tahta.ActualHeight);
        var g = new DrawingVisual();
        using (var c = g.RenderOpen()) { c.DrawRectangle(Brushes.White, null, new Rect(0, 0, en, boy)); _tahta.Strokes.Draw(c); }
        var r = new RenderTargetBitmap((int)(en * 2), (int)(boy * 2), 192, 192, PixelFormats.Pbgra32);
        r.Render(g);
        r.Freeze();
        return r;
    }

    private void Kaydet()
    {
        if (Resim() is not { } r) return;
        var d = new Microsoft.Win32.SaveFileDialog { Title = Dil.C("Çizimi kaydet"), Filter = "PNG resmi|*.png", FileName = Dil.B($"Çizim {DateTime.Now:yyyy-MM-dd HH.mm}.png"), InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures) };
        if (d.ShowDialog(this) != true) return;
        try
        {
            using var y = File.Create(d.FileName);
            var k = new PngBitmapEncoder { Frames = { BitmapFrame.Create(r) } };
            k.Save(y);
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { MessageBox.Show(this, Dil.C("Resim kaydedilemedi. Başka bir klasör dene."), "Tidebar"); }
    }
}
