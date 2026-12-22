using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Tidebar.App.DockAlani;
using Tidebar.Native;

namespace Tidebar.App.Yan;

/// <summary>Dosyayı açmadan gösterir: resim, metin, video ve ses. Diğerlerinde ikon ve bilgi. Boşluk veya Esc kapatır.</summary>
internal sealed class DosyaOnizleme : Window
{
    private const int EnFazlaMetin = 60_000;
    private static readonly string[] Resim = [".png", ".jpg", ".jpeg", ".gif", ".bmp", ".webp", ".ico", ".tif", ".tiff"];
    private static readonly string[] Medya = [".mp4", ".wmv", ".avi", ".mov", ".mp3", ".wav", ".m4a", ".flac"];
    private static readonly string[] Metin = [".txt", ".md", ".cs", ".js", ".ts", ".tsx", ".jsx", ".json", ".xml", ".xaml", ".html", ".css", ".py", ".java", ".c", ".cpp", ".h", ".rs", ".go", ".sql", ".yml", ".yaml", ".toml", ".ini", ".log", ".csv", ".sh", ".ps1", ".bat", ".php", ".kt", ".swift", ".tex"];

    public DosyaOnizleme(string dosya)
    {
        Title = Path.GetFileName(dosya);
        (Width, Height, WindowStartupLocation, ShowInTaskbar, Topmost) = (820, 600, WindowStartupLocation.CenterScreen, false, true);
        Background = Arayuz.Kaynak<Brush>("Zemin");
        Foreground = Arayuz.Kaynak<Brush>("Metin");
        Content = Icerik(dosya);
        SourceInitialized += (_, _) => Pencere.KoyuBaslik(new WindowInteropHelper(this).Handle);
        PreviewKeyDown += (_, e) => { if (e.Key is Key.Space or Key.Escape) { e.Handled = true; Close(); } };
        Loaded += (_, _) => Activate();
    }

    private UIElement Icerik(string dosya)
    {
        var u = Path.GetExtension(dosya).ToLowerInvariant();
        try
        {
            if (Resim.Contains(u))
            {
                var r = new BitmapImage();
                r.BeginInit();
                (r.CacheOption, r.CreateOptions, r.DecodePixelWidth, r.UriSource) = (BitmapCacheOption.OnLoad, BitmapCreateOptions.IgnoreColorProfile, 1600, new Uri(dosya));
                r.EndInit();
                return new Image { Source = r, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly, Margin = new Thickness(12) };
            }
            if (Medya.Contains(u))
            {
                var m = new MediaElement { Source = new Uri(dosya), LoadedBehavior = System.Windows.Controls.MediaState.Play, Stretch = Stretch.Uniform };
                Closed += (_, _) => m.Close();
                return m;
            }
            if (Metin.Contains(u))
            {
                using var o = new StreamReader(dosya, detectEncodingFromByteOrderMarks: true);
                var t = new char[EnFazlaMetin];
                var n = o.ReadBlock(t, 0, t.Length);
                return new TextBox { Text = new string(t, 0, n) + (n == t.Length ? "\n..." : ""), IsReadOnly = true, Background = Brushes.Transparent, Foreground = Foreground, BorderThickness = new Thickness(0), Padding = new Thickness(14), FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 13, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto };
            }
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException or NotSupportedException or FileFormatException or System.Runtime.InteropServices.COMException) { }
        var b = new FileInfo(dosya);
        return new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center,
            Children = { new Image { Source = IkonDeposu.Al(dosya), Width = 96, Height = 96, Margin = new Thickness(0, 0, 0, 14) }, Arayuz.Yazi(b.Name, 16, kalin: true), Arayuz.Yazi(b.Exists ? $"{b.Length / 1024.0 / 1024:0.##} MB, {b.LastWriteTime:d MMMM yyyy HH:mm}" : "Dosya bulunamadı", 13, soluk: true) },
        };
    }
}
