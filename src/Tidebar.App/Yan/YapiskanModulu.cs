using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Core.Modul;
using Tidebar.Native;
using Tidebar.App.Gorsel;

namespace Tidebar.App.Yan;

/// <summary>Masaüstünde duran küçük notlar. Yazdıkça kaydedilir.</summary>
internal sealed class YapiskanModulu(Baglam baglam) : IModul
{
    private readonly Dictionary<Guid, YapiskanPencere> _acik = [];

    public void Baslat()
    {
        baglam.BayrakYaz("sag-not", true);
        baglam.YapiskanEkle = () => Ekle("");
        baglam.YapiskanMetin = m => { Ekle(m); return true; };
        void Ekle(string metin)
        {
            var n = new YapiskanNot { Metin = metin, X = 160 + _acik.Count * 28, Y = 140 + _acik.Count * 28, Renk = _acik.Count % YapiskanPencere.Renkler.Length };
            baglam.Yan.Degistir(v => v.YapiskanNotlar.Add(n));
            Goster(n);
        }
        baglam.YapiskanGoster = Goster;
        foreach (var n in baglam.Yan.Veri.YapiskanNotlar) Goster(n, odakla: false);
        baglam.BayrakDegisti += Gizle;
        baglam.VerilerYenilendi += Yenile;
        baglam.Ayarlar.Degisti += Gizle;
        Gizle();
    }

    public void Durdur()
    {
        baglam.BayrakDegisti -= Gizle;
        baglam.VerilerYenilendi -= Yenile;
        baglam.Ayarlar.Degisti -= Gizle;
        baglam.BayrakYaz("sag-not", false);
        (baglam.YapiskanEkle, baglam.YapiskanGoster, baglam.YapiskanMetin) = (null, null, null);
        foreach (var p in _acik.Values.ToList()) p.Close();
    }

    /// <summary>Öteki bilgisayarda silinen not kapanır, değişen yenilenir, eklenen açılır.</summary>
    private void Yenile()
    {
        var notlar = baglam.Yan.Veri.YapiskanNotlar;
        foreach (var (k, p) in _acik.ToList()) if (!notlar.Exists(n => n.Kimlik == k)) p.Close(); else p.Yenile();
        foreach (var n in notlar.ToList()) Goster(n, odakla: false);
        Gizle();
    }

    /// <summary>Ekran paylaşılırken notlar görünmesin. Küçük karta dönüşen not da açıkken durmaz.</summary>
    private void Gizle()
    {
        var kucuk = baglam.ModulAcik("kutu-not") ? baglam.Ayarlar.Simdiki.KutuNotu : null;
        foreach (var (k, p) in _acik) p.Visibility = baglam.Bayrak("gizle") || k == kucuk ? Visibility.Hidden : Visibility.Visible;
    }

    /// <summary>Notu ekranın köşesinde duran küçük karta dönüştürür.</summary>
    private void Kucult(YapiskanNot n)
    {
        baglam.Ayarlar.Degistir(a => a.KutuNotu = n.Kimlik);
        if (!baglam.ModulAcik("kutu-not")) baglam.ModulCevir("kutu-not");
        Gizle();
    }

    private void Goster(YapiskanNot n) => Goster(n, true);
    private void Goster(YapiskanNot n, bool odakla)
    {
        if (!_acik.TryGetValue(n.Kimlik, out var p))
        {
            p = new YapiskanPencere(n, () => baglam.Yan.Degistir(_ => { }), () => { baglam.Yan.Degistir(v => v.YapiskanNotlar.Remove(n)); }, () => Kucult(n));
            p.Closed += (_, _) => _acik.Remove(n.Kimlik);
            _acik[n.Kimlik] = p;
            p.Show();
        }
        if (odakla) p.Activate();
    }
}

internal sealed class YapiskanPencere : Window
{
    public static readonly Color[] Renkler = [Color.FromRgb(251, 226, 143), Color.FromRgb(180, 236, 214), Color.FromRgb(250, 190, 178), Color.FromRgb(186, 214, 250)];

    /// <summary>Not dışarıdan değişti; yazılmaktaysa dokunmaz.</summary>
    public Action Yenile { get; }

    public YapiskanPencere(YapiskanNot n, Action kaydet, Action sil, Action kucult)
    {
        (WindowStyle, ResizeMode, AllowsTransparency, Background, ShowInTaskbar, ShowActivated) = (WindowStyle.None, ResizeMode.CanResizeWithGrip, true, Brushes.Transparent, false, false);
        WindowStartupLocation = WindowStartupLocation.Manual;
        Title = Dil.C("Tidebar yapışkan not");
        // Ekran çözünürlüğü küçüldüyse not ekranın dışında kalmasın.
        (Width, Height) = (Math.Max(140, n.En), Math.Max(110, n.Boy));
        Left = Math.Clamp(n.X, SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 80);
        Top = Math.Clamp(n.Y, SystemParameters.VirtualScreenTop, SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 80);
        var koyu = new SolidColorBrush(Color.FromRgb(40, 40, 40));
        var kutu = new TextBox { Text = n.Metin, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Background = Brushes.Transparent, BorderThickness = new Thickness(0), Boy = 14, Foreground = koyu, CaretBrush = koyu, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(8, 2, 8, 8) };
        System.Windows.Automation.AutomationProperties.SetName(kutu, Dil.C("Yapışkan not"));
        var gecikme = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
        gecikme.Tick += (_, _) => { gecikme.Stop(); (n.X, n.Y, n.En, n.Boy, n.Metin) = (Left, Top, Width, Height, kutu.Text); kaydet(); };
        void Planla() { gecikme.Stop(); gecikme.Start(); }
        kutu.TextChanged += (_, _) => Planla();
        LocationChanged += (_, _) => { if (IsLoaded) Planla(); };
        SizeChanged += (_, _) => { if (IsLoaded) Planla(); };
        var govde = new Border { Kose = 10, Background = new SolidColorBrush(Renkler[n.Renk % Renkler.Length]) };
        var silinecek = false;
        Yenile = () =>
        {
            if (gecikme.IsEnabled) return;
            if (kutu.Text != n.Metin) { kutu.Text = n.Metin; gecikme.Stop(); }
            govde.Background = new SolidColorBrush(Renkler[Math.Abs(n.Renk % Renkler.Length)]);
        };
        var kapat = Arayuz.Simge("\uE74D", Dil.C("Notu sil"), () =>
        {
            if (kutu.Text.Trim().Length > 0 && MessageBox.Show(this, Dil.C("Bu not silinsin mi? Metni panoya kopyalanır."), "Tidebar", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            if (kutu.Text.Trim().Length > 0) Sekmeler.Pano.Yaz(kutu.Text);
            silinecek = true;
            gecikme.Stop();
            sil();
            Close();
        }, 26);
        var renk = Arayuz.Simge("\uE790", Dil.C("Rengi değiştir"), () => { n.Renk = (n.Renk + 1) % Renkler.Length; govde.Background = new SolidColorBrush(Renkler[n.Renk]); Planla(); }, 26);
        var kucuk = Arayuz.Simge("\uE73F", Dil.C("Küçük karta dönüştür"), kucult, 26);
        Foreground = koyu;
        DockPanel.SetDock(kapat, Dock.Right);
        DockPanel.SetDock(kucuk, Dock.Right);
        DockPanel.SetDock(renk, Dock.Right);
        var ust = new DockPanel { Background = Brushes.Transparent, Height = 28, Cursor = Cursors.SizeAll, Children = { kapat, renk, kucuk, new TextBlock() } };
        ust.MouseLeftButtonDown += (_, e) => { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); };
        DockPanel.SetDock(ust, Dock.Top);
        govde.Child = new DockPanel { Children = { ust, kutu } };
        Content = govde;
        // Not açılınca doğrudan yazılabilsin.
        FocusManager.SetFocusedElement(this, kutu);
        SourceInitialized += (_, _) => Pencere.KatmanYap(new WindowInteropHelper(this).Handle, odaklanir: true);
        Closing += (_, _) => { if (gecikme.IsEnabled && !silinecek) { gecikme.Stop(); (n.X, n.Y, n.En, n.Boy, n.Metin) = (Left, Top, Width, Height, kutu.Text); kaydet(); } };
        gecikme.Stop();
    }
}
