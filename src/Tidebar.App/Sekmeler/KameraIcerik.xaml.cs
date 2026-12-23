using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Windows.Graphics.Imaging;
using Windows.Media.Capture;
using Windows.Media.Capture.Frames;
using Windows.Media.MediaProperties;

namespace Tidebar.App.Sekmeler;

/// <summary>
/// Kamera aynası. Kamera yalnızca düğmeye basınca açılır, sekme veya ada kapanınca durur.
/// Görüntü kaydedilmez ve hiçbir yere gönderilmez; mikrofon hiç açılmaz.
/// </summary>
internal sealed partial class KameraIcerik : UserControl
{
    private static readonly string Aciklama = Dil.C("Görüntü yalnızca burada görünür, kaydedilmez. Ada kapanınca kamera da kapanır.");
    private MediaCapture? _kamera;
    private MediaFrameReader? _okuyucu;
    private WriteableBitmap? _resim;
    private byte[] _tampon = [];
    private int _ciziliyor, _sira;

    public KameraIcerik()
    {
        InitializeComponent();
        Durum.Text = Aciklama;
        Goruntu.RelativeTransform = new ScaleTransform(-1, 1, 0.5, 0.5);
        IsVisibleChanged += async (_, _) => { if (!IsVisible) await Kapat(Aciklama); };
        Unloaded += async (_, _) => await Kapat(Aciklama);
    }

    private async void AcTikla(object s, RoutedEventArgs e)
    {
        Ac.IsEnabled = false;
        Durum.Text = Dil.C("Kamera açılıyor...");
        try { await Baslat(); }
        catch (UnauthorizedAccessException) { await Kapat(Dil.C("Kamera izni kapalı. Windows ayarlarında Gizlilik, Kamera bölümünden masaüstü uygulamalarına izin ver.")); }
        catch (Exception h) when (h is COMException or InvalidOperationException or ArgumentException) { await Kapat(Dil.C("Kamera açılamadı. Başka bir uygulama kullanıyor veya kapağı kapalı olabilir.")); }
        finally { Ac.IsEnabled = true; }
    }

    private async void KapatTikla(object s, RoutedEventArgs e) => await Kapat(Aciklama);

    private async Task Baslat()
    {
        var sira = ++_sira;
        var kamera = new MediaCapture();
        MediaFrameReader? okuyucu = null;
        try
        {
            await kamera.InitializeAsync(new MediaCaptureInitializationSettings
            {
                StreamingCaptureMode = StreamingCaptureMode.Video,
                MemoryPreference = MediaCaptureMemoryPreference.Cpu,
            });
            var kaynak = kamera.FrameSources.Values.Where(k => k.Info.SourceKind == MediaFrameSourceKind.Color)
                .OrderBy(k => k.Info.MediaStreamType == MediaStreamType.VideoPreview ? 0 : 1).FirstOrDefault()
                ?? throw new InvalidOperationException();
            // Ayna küçük; büyük görüntü boşuna işlemci harcar.
            var bicim = kaynak.SupportedFormats.Where(b => b.VideoFormat.Width >= 480).OrderBy(b => b.VideoFormat.Width).ThenBy(b => b.VideoFormat.Height).FirstOrDefault();
            if (bicim is not null) await kaynak.SetFormatAsync(bicim);
            okuyucu = await kamera.CreateFrameReaderAsync(kaynak, MediaEncodingSubtypes.Bgra8);
            okuyucu.AcquisitionMode = MediaFrameReaderAcquisitionMode.Realtime;
            // Açılırken ada kapandıysa kamera açık kalmasın.
            if (sira != _sira || !IsVisible) return;
            okuyucu.FrameArrived += KareGeldi;
            if (await okuyucu.StartAsync() != MediaFrameReaderStartStatus.Success) throw new InvalidOperationException();
            if (sira != _sira || !IsVisible) return;
            (_kamera, _okuyucu) = (kamera, okuyucu);
            Kapali.Visibility = Visibility.Collapsed;
            Acik.Visibility = Visibility.Visible;
        }
        finally
        {
            if (_kamera != kamera)
            {
                if (okuyucu is not null) { okuyucu.FrameArrived -= KareGeldi; okuyucu.Dispose(); }
                kamera.Dispose();
            }
        }
    }

    private void KareGeldi(MediaFrameReader o, MediaFrameArrivedEventArgs e)
    {
        // Önceki kare çizilmediyse bu kare atlanır.
        if (Interlocked.Exchange(ref _ciziliyor, 1) == 1) return;
        var verildi = false;
        try
        {
            using var kare = o.TryAcquireLatestFrame();
            using var b = kare?.VideoMediaFrame?.SoftwareBitmap;
            if (b is null || b.BitmapPixelFormat != BitmapPixelFormat.Bgra8) return;
            var (en, boy) = (b.PixelWidth, b.PixelHeight);
            if (_tampon.Length != en * boy * 4) _tampon = new byte[en * boy * 4];
            b.CopyToBuffer(_tampon.AsBuffer());
            Dispatcher.BeginInvoke(DispatcherPriority.Render, () => Ciz(en, boy));
            verildi = true;
        }
        // Kamera kapanırken gelen son kare.
        catch (Exception h) when (h is ObjectDisposedException or COMException or InvalidOperationException) { }
        finally { if (!verildi) Volatile.Write(ref _ciziliyor, 0); }
    }

    private void Ciz(int en, int boy)
    {
        try
        {
            if (_okuyucu is null) return;
            if (_resim is null || _resim.PixelWidth != en || _resim.PixelHeight != boy)
            {
                Goruntu.ImageSource = _resim = new WriteableBitmap(en, boy, 96, 96, PixelFormats.Bgr32, null);
                Cerceve.Width = Math.Min(400, Cerceve.Height * en / boy);
            }
            _resim.WritePixels(new Int32Rect(0, 0, en, boy), _tampon, en * 4, 0);
        }
        finally { Volatile.Write(ref _ciziliyor, 0); }
    }

    private async Task Kapat(string durum)
    {
        _sira++;
        var (kamera, okuyucu) = (_kamera, _okuyucu);
        (_kamera, _okuyucu, _resim) = (null, null, null);
        Goruntu.ImageSource = null;
        Acik.Visibility = Visibility.Collapsed;
        Kapali.Visibility = Visibility.Visible;
        Durum.Text = durum;
        if (okuyucu is not null)
        {
            okuyucu.FrameArrived -= KareGeldi;
            try { await okuyucu.StopAsync(); }
            catch (Exception h) when (h is COMException or ObjectDisposedException) { }
            okuyucu.Dispose();
        }
        kamera?.Dispose();
    }
}
