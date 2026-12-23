using System.Diagnostics;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Tidebar.Native;
using Tidebar.Render;

namespace Tidebar.App.Pencereler;

/// <summary>Geliştirici ekranı: son karelerin süresi, CPU ve bellek kullanımı.</summary>
internal sealed class KareEkrani : Window
{
    private const int Sayi = 120;
    private static KareEkrani? s_acik;
    private readonly Queue<double> _kareler = new();
    private readonly DispatcherTimer _tik = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly Cizim _cizim;
    private TimeSpan _cpu = Process.GetCurrentProcess().TotalProcessorTime;
    private string _ozet = "";

    private KareEkrani()
    {
        Title = Dil.C("Tidebar kare süresi");
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = new SolidColorBrush(Color.FromArgb(220, 0, 0, 0));
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        (Left, Top, Width, Height) = (12, 12, 300, 120);
        IsHitTestVisible = false;
        Content = _cizim = new Cizim(this);
        AnimasyonMotoru.KareCizildi += Ekle;
        _tik.Tick += (_, _) => Olc();
        _tik.Start();
        Olc();
    }

    public static void AcKapat()
    {
        if (s_acik is not null) { s_acik.Close(); return; }
        s_acik = new KareEkrani();
        s_acik.Closed += (_, _) => s_acik = null;
        s_acik.Show();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        Pencere.KatmanYap(new WindowInteropHelper(this).Handle);
    }

    protected override void OnClosed(EventArgs e)
    {
        AnimasyonMotoru.KareCizildi -= Ekle;
        _tik.Stop();
        base.OnClosed(e);
    }

    private void Ekle(double ms)
    {
        _kareler.Enqueue(ms);
        if (_kareler.Count > Sayi) _kareler.Dequeue();
        _cizim.InvalidateVisual();
    }

    private void Olc()
    {
        using var s = Process.GetCurrentProcess();
        var cpu = (s.TotalProcessorTime - _cpu).TotalSeconds / Environment.ProcessorCount * 100;
        _cpu = s.TotalProcessorTime;
        _ozet = Dil.B($"CPU %{cpu:F1}   RAM {s.PrivateMemorySize64 / 1048576} MB   {(AnimasyonMotoru.Calisiyor ? Dil.C("çiziyor") : Dil.C("boşta"))}");
        _cizim.InvalidateVisual();
    }

    private sealed class Cizim(KareEkrani ekran) : FrameworkElement
    {
        private static readonly Typeface Yazi = new("Consolas");
        private static readonly Pen Sinir = new(Brushes.Gray, 1);

        protected override void OnRender(DrawingContext c)
        {
            var k = ekran._kareler;
            var kare = k.Count == 0 ? Dil.C("henüz kare yok") : Dil.B($"ort {k.Average():F1} ms   en uzun {k.Max():F1} ms   {1000 / k.Average():F0} kare/sn");
            Yaz(c, kare, 6);
            Yaz(c, ekran._ozet, 22);
            const double taban = 114, olcek = 1.6;
            c.DrawLine(Sinir, new Point(6, taban - 16.7 * olcek), new Point(294, taban - 16.7 * olcek));
            var x = 6.0;
            foreach (var ms in k)
            {
                var b = Math.Min(ms, 44) * olcek;
                c.DrawRectangle(ms < 18 ? Brushes.MediumAquamarine : ms < 34 ? Brushes.Orange : Brushes.OrangeRed, null, new Rect(x, taban - b, 2, b));
                x += 2.4;
            }
        }

        private void Yaz(DrawingContext c, string metin, double y) =>
            c.DrawText(new FormattedText(metin, System.Globalization.CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Yazi, 11, Brushes.White,
                VisualTreeHelper.GetDpi(this).PixelsPerDip), new Point(6, y));
    }
}
