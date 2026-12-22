using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;
using Tidebar.App.DockAlani;
using Tidebar.App.Gorsel;
using Tidebar.Core;
using Tidebar.Core.Modul;
using Tidebar.Native;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Masaustu;

/// <summary>Masaüstündeki öğeleri türüne göre kutularda gösterir. Yalnızca okur; dosyalar ve ikon yerleri değişmez.</summary>
internal sealed class KutuModulu : IModul
{
    private readonly List<FileSystemWatcher> _izleyiciler = [];
    private readonly DispatcherTimer _bekle = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(600) };
    private Window? _pencere;
    private StackPanel? _liste;

    private static IEnumerable<string> Klasorler => new[] { Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.CommonDesktopDirectory }.Select(Environment.GetFolderPath).Where(Directory.Exists);

    public void Baslat()
    {
        var e = Ekran.Hepsi().First(x => x.Ana);
        _liste = new StackPanel();
        _pencere = new Window
        {
            WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, AllowsTransparency = true, Background = System.Windows.Media.Brushes.Transparent, ShowInTaskbar = false, ShowActivated = false, Title = "Tidebar masaüstü kutuları",
            WindowStartupLocation = WindowStartupLocation.Manual, Width = 336, Left = e.CalismaAlani.Sag / e.Olcek - 352, Top = e.CalismaAlani.Ust / e.Olcek + 60, MaxHeight = e.CalismaAlani.Yukseklik / e.Olcek - 190, SizeToContent = SizeToContent.Height, Content = Kaydir(_liste),
        };
        _pencere.SetResourceReference(System.Windows.Controls.Control.ForegroundProperty, "Metin");
        _pencere.SourceInitialized += (_, _) => { var p = new WindowInteropHelper(_pencere).Handle; Pencere.KatmanYap(p); Native.Masaustu.EnAltaKoy(p); };
        _bekle.Tick += Yenile;
        foreach (var k in Klasorler)
        {
            var i = new FileSystemWatcher(k) { NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName, EnableRaisingEvents = true };
            FileSystemEventHandler degisti = (_, _) => _bekle.Dispatcher.InvokeAsync(() => { _bekle.Stop(); _bekle.Start(); });
            i.Created += degisti;
            i.Deleted += degisti;
            i.Renamed += (o, a) => degisti(o, a);
            _izleyiciler.Add(i);
        }
        Yenile(null, EventArgs.Empty);
        _pencere.Show();
    }

    public void Durdur()
    {
        _bekle.Stop();
        _bekle.Tick -= Yenile;
        foreach (var i in _izleyiciler) i.Dispose();
        _izleyiciler.Clear();
        _pencere?.Close();
        _pencere = null;
    }

    private void Yenile(object? s, EventArgs e)
    {
        _bekle.Stop();
        _liste!.Children.Clear();
        var secenek = new EnumerationOptions { AttributesToSkip = FileAttributes.Hidden | FileAttributes.System, IgnoreInaccessible = true };
        var ogeler = Klasorler.SelectMany(k => new DirectoryInfo(k).EnumerateFileSystemInfos("*", secenek)).Select(o => (o.Name, o.FullName, Tur: DosyaTuru.Bul(o.Name, o is DirectoryInfo)));
        foreach (var g in ogeler.GroupBy(o => o.Tur).OrderBy(g => g.Key))
        {
            var kap = new WrapPanel();
            foreach (var o in g.OrderBy(o => o.Name, StringComparer.CurrentCultureIgnoreCase))
            {
                var ad = Yazi(o.Tur == Tur.Uygulama ? Path.GetFileNameWithoutExtension(o.Name) : o.Name, 11);
                ad.TextAlignment = TextAlignment.Center;
                var d = new Button { Style = Kaynak<Style>("SatirDugmesi"), Width = 72, ToolTip = o.Name, Content = Dikey(new Image { Source = IkonDeposu.Al(o.FullName), Width = 32, Height = 32, Margin = new Thickness(0, 2, 0, 4) }, ad) };
                System.Windows.Automation.AutomationProperties.SetName(d, o.Name);
                d.Click += (_, _) => DockEkleri.Ac(o.FullName);
                kap.Children.Add(d);
            }
            _liste.Children.Add(Cam(Dikey(Yazi($"{DosyaTuru.Ad(g.Key)} ({g.Count()})", 12, soluk: true, kalin: true), kap)));
        }
        static Border Cam(UIElement ic)
        {
            var z = new System.Windows.Media.SolidColorBrush { Opacity = 0.82 };
            System.Windows.Data.BindingOperations.SetBinding(z, System.Windows.Media.SolidColorBrush.ColorProperty, new System.Windows.Data.Binding(nameof(Palet.Zemin)) { Source = Palet.Tek });
            return new Border { Child = ic, Background = z, CornerRadius = new CornerRadius(14), Padding = new Thickness(12, 10, 6, 8), Margin = new Thickness(0, 0, 0, 10) };
        }
    }
}
