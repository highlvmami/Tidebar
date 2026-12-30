using System.IO;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Tidebar.App.Ada;
using Tidebar.App.Ortam;
using Tidebar.App.Sekmeler;
using Tidebar.Native;
using Windows.Graphics.Imaging;
using Windows.Media.Core;
using Windows.Media.MediaProperties;
using Windows.Media.Ocr;
using Windows.Media.Transcoding;
using Tidebar.App.Gorsel;

namespace Tidebar.App.EkranArac;

/// <summary>Ekran görüntüsü, kayıt, renk ve metin alma. Her biri kendi modülüyle açılır ve yalnızca düğmeye basınca ekranı okur.</summary>
public sealed class EkranAraclari(Baglam baglam)
{
    private const int KareHizi = 15;
    /// <summary>MF_MT_DEFAULT_STRIDE</summary>
    private static readonly Guid SatirAdimi = new("644b4e48-1e02-4516-b0eb-c01ca9d49ac6");
    private CancellationTokenSource? _kayit;

    public bool Kaydediyor => _kayit is not null;

    /// <summary>Oyun açılınca veya modül kapanınca süren kayıt biter.</summary>
    public void Dur() => _kayit?.Cancel();

    public async Task Goruntu()
    {
        if (await Sec() is not { } s) return;
        var klasor = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Tidebar");
        var dosya = Path.Combine(klasor, $"Ekran {DateTime.Now:yyyy-MM-dd HH.mm.ss}.png");
        Pano.Yaz(s.Resim);
        try
        {
            Directory.CreateDirectory(klasor);
            using var a = File.Create(dosya);
            var k = new PngBitmapEncoder { Frames = { System.Windows.Media.Imaging.BitmapFrame.Create(s.Resim) } };
            k.Save(a);
            baglam.AdadaGoster(new AdaIletisi(Dil.C("Ekran görüntüsü kopyalandı ve kaydedildi"), "\uE722", Eylem: () => DockAlani.DockEkleri.Ac("explorer.exe", $"/select,\"{dosya}\"")));
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { baglam.AdadaGoster(Dil.C("Kopyalandı ama dosyaya yazılamadı")); }
    }

    public Task Renk()
    {
        if (new AlanSecici(renk: true) is var p && p.ShowDialog() == true && p.Renk is { } r && Pano.Yaz(r)) baglam.AdadaGoster(Dil.B($"{r} kopyalandı"));
        return Task.CompletedTask;
    }

    public async Task Oku()
    {
        if (await Metin() is { } m && Pano.Yaz(m)) baglam.AdadaGoster(Dil.B($"{m.Length} karakter kopyalandı"));
    }

    /// <returns>Seçilen alandaki yazı. Vazgeçilirse veya yazı yoksa null.</returns>
    public async Task<string?> Metin()
    {
        if (await Sec() is not { } s) return null;
        if (OcrEngine.TryCreateFromUserProfileLanguages() is not { } motor) { baglam.AdadaGoster(Dil.C("Windows'ta metin tanıma dili kurulu değil")); return null; }
        // Küçük yazılar büyütülünce daha iyi tanınır.
        var o = Math.Min(2.0, OcrEngine.MaxImageDimension / (double)Math.Max(s.Resim.PixelWidth, s.Resim.PixelHeight));
        var buyuk = new FormatConvertedBitmap(new TransformedBitmap(s.Resim, new ScaleTransform(o, o)), PixelFormats.Bgra32, null, 0);
        var veri = new byte[buyuk.PixelWidth * buyuk.PixelHeight * 4];
        buyuk.CopyPixels(veri, buyuk.PixelWidth * 4, 0);
        using var bmp = SoftwareBitmap.CreateCopyFromBuffer(veri.AsBuffer(), BitmapPixelFormat.Bgra8, buyuk.PixelWidth, buyuk.PixelHeight, BitmapAlphaMode.Ignore);
        var sonuc = await motor.RecognizeAsync(bmp);
        var m = string.Join(Environment.NewLine, sonuc.Lines.Select(l => l.Text));
        if (m.Length > 0) return m;
        baglam.AdadaGoster(Dil.C("Bu alanda yazı bulunamadı"));
        return null;
    }

    public async Task Kayit()
    {
        if (_kayit is not null) { _kayit.Cancel(); return; }
        if (await Sec() is not { } s) return;
        // Kodlayıcı çift sayılı boyut ister.
        var alan = s.Alan with { Sag = s.Alan.Sol + s.Alan.Genislik / 2 * 2, Alt = s.Alan.Ust + s.Alan.Yukseklik / 2 * 2 };
        if (alan.Genislik < 64 || alan.Yukseklik < 64) { baglam.AdadaGoster(Dil.C("Kayıt alanı çok küçük")); return; }
        var klasor = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "Tidebar");
        var dosya = Path.Combine(klasor, Dil.B($"Kayıt {DateTime.Now:yyyy-MM-dd HH.mm.ss}.mp4"));
        _kayit = new CancellationTokenSource();
        var gosterge = new KayitGostergesi(alan, _kayit.Cancel);
        gosterge.Show();
        try
        {
            Directory.CreateDirectory(klasor);
            await Kodla(alan, dosya, _kayit.Token);
            baglam.AdadaGoster(new AdaIletisi(Dil.C("Ekran kaydı kaydedildi"), "\uE714", Eylem: () => DockAlani.DockEkleri.Ac("explorer.exe", $"/select,\"{dosya}\"")));
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException or InvalidOperationException) { baglam.AdadaGoster(Dil.C("Ekran kaydı yapılamadı")); }
        finally
        {
            gosterge.Close();
            _kayit.Dispose();
            _kayit = null;
        }
    }

    private static async Task Kodla(Dikdortgen alan, string dosya, CancellationToken dur)
    {
        var ozellik = VideoEncodingProperties.CreateUncompressed(MediaEncodingSubtypes.Bgra8, (uint)alan.Genislik, (uint)alan.Yukseklik);
        (ozellik.FrameRate.Numerator, ozellik.FrameRate.Denominator) = (KareHizi, 1);
        // Satır adımı yazılmazsa Windows ham RGB görüntüyü alttan yukarı sayar ve video baş aşağı çıkar.
        ozellik.Properties[SatirAdimi] = (uint)(alan.Genislik * 4);
        var kaynak = new MediaStreamSource(new VideoStreamDescriptor(ozellik)) { BufferTime = TimeSpan.Zero };
        using var ekran = new EkranYakala(alan);
        var saat = System.Diagnostics.Stopwatch.StartNew();
        var n = 0L;
        kaynak.SampleRequested += async (_, e) =>
        {
            var bekleme = e.Request.GetDeferral();
            try
            {
                var an = TimeSpan.FromSeconds((double)n / KareHizi);
                // İşlemci yetişemezse kareler atlanır, video gerçek süreyle eşit kalır.
                if (saat.Elapsed - an > TimeSpan.FromMilliseconds(300)) { n = (long)(saat.Elapsed.TotalSeconds * KareHizi); an = TimeSpan.FromSeconds((double)n / KareHizi); }
                if (an > saat.Elapsed) try { await Task.Delay(an - saat.Elapsed, dur); } catch (OperationCanceledException) { }
                if (dur.IsCancellationRequested) return; // Boş istek akışı bitirir.
                var ornek = MediaStreamSample.CreateFromBuffer(ekran.Al(imlec: true).AsBuffer(), an);
                ornek.Duration = TimeSpan.FromSeconds(1.0 / KareHizi);
                e.Request.Sample = ornek;
                n++;
            }
            finally { bekleme.Complete(); }
        };
        var profil = MediaEncodingProfile.CreateMp4(VideoEncodingQuality.HD1080p);
        profil.Audio = null;
        (profil.Video.Width, profil.Video.Height, profil.Video.Bitrate) = ((uint)alan.Genislik, (uint)alan.Yukseklik, (uint)Math.Clamp(alan.Genislik * alan.Yukseklik * 4L, 1_500_000, 8_000_000));
        (profil.Video.FrameRate.Numerator, profil.Video.FrameRate.Denominator) = (KareHizi, 1);
        await using var a = new FileStream(dosya, FileMode.CreateNew, FileAccess.ReadWrite);
        var hazir = await new MediaTranscoder { HardwareAccelerationEnabled = true }.PrepareMediaStreamSourceTranscodeAsync(kaynak, a.AsRandomAccessStream(), profil);
        if (!hazir.CanTranscode) throw new InvalidOperationException(hazir.FailureReason.ToString());
        await hazir.TranscodeAsync();
    }

    private static Task<(BitmapSource Resim, Dikdortgen Alan)?> Sec()
    {
        var p = new AlanSecici(renk: false);
        return Task.FromResult(p.ShowDialog() == true && p.Sonuc is { } s ? s : ((BitmapSource, Dikdortgen)?)null);
    }
}

/// <summary>Kaydedilen alanın çevresinde kırmızı çerçeve ve durdurma düğmesi. Kayıt sürdükçe görünür.</summary>
internal sealed class KayitGostergesi : Window
{
    private readonly Dikdortgen _alan;

    public KayitGostergesi(Dikdortgen alan, Action dur)
    {
        _alan = alan;
        (WindowStyle, ResizeMode, AllowsTransparency, Background, ShowInTaskbar, ShowActivated, Topmost) = (WindowStyle.None, ResizeMode.NoResize, true, null, false, false, true);
        WindowStartupLocation = WindowStartupLocation.Manual;
        Title = Dil.C("Tidebar ekran kaydı");
        var yazi = new TextBlock { Foreground = Brushes.White, Boy = 13, FontWeight = FontWeights.SemiBold, Text = Dil.C("● Kaydı durdur 0:00") };
        var d = new Button { Content = yazi, Style = Yan.Arayuz.Kaynak<Style>("KucukDugme"), Background = new SolidColorBrush(Color.FromRgb(190, 30, 45)), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        System.Windows.Automation.AutomationProperties.SetName(d, Dil.C("Kaydı durdur"));
        d.Click += (_, _) => dur();
        Content = new Grid { Children = { new Border { BorderBrush = Brushes.Red, BorderThickness = new Thickness(3), Margin = new Thickness(0, 34, 0, 0) }, d } };
        var bas = DateTime.UtcNow;
        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        t.Tick += (_, _) => { var g = DateTime.UtcNow - bas; yazi.Text = Dil.B($"● Kaydı durdur {(int)g.TotalMinutes}:{g.Seconds:00}"); };
        t.Start();
        Closed += (_, _) => t.Stop();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var p = new WindowInteropHelper(this).Handle;
        Pencere.KatmanYap(p);
        var o = VisualTreeHelper.GetDpi(this).DpiScaleX;
        Pencere.EnUsteYerlestir(p, _alan.Sol - (int)(4 * o), Math.Max(0, _alan.Ust - (int)(38 * o)), _alan.Genislik + (int)(8 * o), _alan.Yukseklik + (int)(42 * o));
    }
}
