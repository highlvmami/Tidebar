using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Tidebar.App.BaslatMenusu;
using Tidebar.App.DockAlani;
using Tidebar.App.Gorsel;
using Tidebar.Core;
using Tidebar.Native;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Komut;

/// <summary>Seçili dosyanın küçük önizlemesi. Dosya yalnızca seçilince ve arka planda okunur, buluttaki dosya indirilmez.</summary>
internal sealed class AramaOnizleme : StackPanel
{
    private const int EnCokOku = 6000;
    private static readonly HashSet<string> Metinler = new(StringComparer.OrdinalIgnoreCase) { ".txt", ".md", ".cs", ".js", ".ts", ".tsx", ".jsx", ".json", ".xml", ".html", ".css", ".py", ".java", ".c", ".cpp", ".h", ".csv", ".log", ".yml", ".yaml", ".ini", ".bat", ".ps1", ".sh", ".sql", ".xaml", ".php", ".go", ".rs", ".kt", ".toml" };
    private readonly UygulamaDeposu _depo;
    private readonly Action _kapat;
    private readonly DispatcherTimer _bekle = new() { Interval = TimeSpan.FromMilliseconds(130) };
    private string? _yol;

    public AramaOnizleme(UygulamaDeposu depo, Action kapat)
    {
        (_depo, _kapat) = (depo, kapat);
        Margin = new Thickness(6, 14, 16, 12);
        _bekle.Tick += (_, _) => { _bekle.Stop(); if (_yol is { } y) _ = Oku(y); };
        Unloaded += (_, _) => { _bekle.Stop(); _yol = null; };
    }

    public void Goster(string? yol)
    {
        if (_yol == yol) return;
        _yol = yol;
        _bekle.Stop();
        Children.Clear();
        if (yol is not null) _bekle.Start();
    }

    private sealed record Bilgi(string Alt, string? Metin, bool Resim);

    private async Task Oku(string yol)
    {
        var b = await Task.Run(() => Bak(yol));
        if (_yol != yol) return;
        Children.Clear();
        if (b is null) { Children.Add(Uzun(Dil.C("Bu dosya açılamıyor"), soluk: true)); return; }
        if (b.Metin is { } m)
        {
            var y = new TextBlock { Text = m, FontFamily = new FontFamily("Cascadia Mono, Consolas"), Boy = 11.5, TextWrapping = TextWrapping.Wrap };
            Children.Add(new Border { Kose = 10, Padding = new Thickness(10, 8, 10, 8), Height = 250, ClipToBounds = true, Background = Kaynak<Brush>("Ortu1A"), Child = y });
        }
        else
        {
            var r = new Image { Height = 180, Margin = new Thickness(0, 6, 0, 10), Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly };
            RenderOptions.SetBitmapScalingMode(r, BitmapScalingMode.HighQuality);
            Children.Add(r);
            // Kabuk küçük resmi ağır olabilir; başlat menüsünün ikon işçisi hazırlar.
            _depo.Iste(() =>
            {
                var bmp = Kabuk.Ikon(yol, b.Resim ? 512 : 128);
                if (bmp == 0) return;
                try
                {
                    var k = Imaging.CreateBitmapSourceFromHBitmap(bmp, 0, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                    k.Freeze();
                    Dispatcher.InvokeAsync(() => r.Source = k);
                }
                finally { Kabuk.DeleteObject(bmp); }
            });
        }
        var ad = Yazi(Path.GetFileName(yol), 14, kalin: true);
        ad.Margin = new Thickness(0, 10, 0, 2);
        Children.Add(ad);
        Children.Add(Uzun(b.Alt, 12, soluk: true));
        var dugmeler = Sarmal(
            Dugme(Dil.C("Klasörde göster"), () => { _kapat(); DockEkleri.Ac("explorer.exe", $"/select,\"{yol}\""); }),
            Dugme(Dil.C("Yolu kopyala"), () => { try { Clipboard.SetText(yol); } catch (System.Runtime.InteropServices.COMException) { } }));
        dugmeler.Margin = new Thickness(0, 10, 0, 0);
        Children.Add(dugmeler);
    }

    private static Bilgi? Bak(string yol)
    {
        try
        {
            var o = File.GetAttributes(yol);
            if (o.HasFlag(FileAttributes.Directory))
            {
                var l = new DirectoryInfo(yol).EnumerateFileSystemInfos("*", new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = FileAttributes.Hidden | FileAttributes.System }).Take(200).ToList();
                return new(l.Count == 200 ? Dil.C("200 öğeden fazla") : Dil.B($"{l.Count} öğe"), l.Count == 0 ? Dil.C("Klasör boş") : string.Join('\n', l.OrderBy(x => x is FileInfo).ThenBy(x => x.Name).Take(15).Select(x => x is DirectoryInfo ? x.Name + "\\" : x.Name)), false);
            }
            var f = new FileInfo(yol);
            var alt = $"{Boy(f.Length)}, {f.LastWriteTime:d MMM yyyy HH:mm}";
            // Yalnızca bulutta duran dosyayı okumak indirirdi.
            if (((int)o & (0x1000 | 0x400000)) != 0) return new(alt + Dil.C("\nDosya bulutta, önizlemek için indirilmedi"), null, false);
            var uzanti = f.Extension;
            if (!Metinler.Contains(uzanti)) return new(alt, null, true);
            using var s = new StreamReader(new FileStream(yol, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete), Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            var t = new char[EnCokOku];
            var n = s.ReadBlock(t, 0, t.Length);
            var metin = new string(t, 0, n);
            return metin.Contains('\0') ? new(alt, null, false) : new(alt, metin.Trim().Length == 0 ? Dil.C("Dosya boş") : string.Join('\n', metin.Split('\n').Take(24)), false);
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException or NotSupportedException) { return null; }
    }

    private static string Boy(long b) => b < 1024 ? Dil.B($"{b} bayt") : b < 1 << 20 ? $"{b / 1024.0:0.#} KB" : b < 1L << 30 ? $"{b / 1048576.0:0.#} MB" : $"{b / 1073741824.0:0.##} GB";
}
