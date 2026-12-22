using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Native;

namespace Tidebar.App.DockAlani;

/// <summary>Dock'un uygulama dışındaki düğmeleri: müzik, indirilenler, çöp kutusu.</summary>
internal sealed class DockEkleri : IDisposable
{
    private const string Muzik = "*muzik", Indirilen = "*indirilen", Cop = "*cop";
    private readonly Baglam _baglam;
    private readonly Action _degisti;
    private readonly DispatcherTimer _copTik = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(60) };
    private Medya? _medya;
    private long _copOge;

    public DockEkleri(Baglam baglam, Action degisti)
    {
        (_baglam, _degisti) = (baglam, degisti);
        _copTik.Tick += (_, _) => CopaBak();
        baglam.BayrakDegisti += Bayraklar;
        Bayraklar();
    }

    /// <summary>Uygulamalardan önce gelen düğmeler.</summary>
    public IEnumerable<string> Bas => _medya?.Var == true ? [Muzik] : [];
    public IEnumerable<string> Son
    {
        get
        {
            if (_baglam.Bayrak("dock-indirilen")) yield return Indirilen;
            if (_baglam.Bayrak("dock-cop")) yield return Cop;
        }
    }

    public DockDugmesi Olustur(string kimlik, double boyut, Action<ContextMenu, DockDugmesi> menuAc)
    {
        var d = DockDugmesi.Simgeli(kimlik, "", "", boyut);
        d.MouseRightButtonUp += (_, e) => { e.Handled = true; if (Menu(kimlik) is { } m) menuAc(m, d); };
        d.Click += (_, _) =>
        {
            if (kimlik == Muzik) _medya?.CalDuraklat();
            else if (kimlik == Cop) Ac("explorer.exe", "shell:RecycleBinFolder");
            else menuAc(IndirilenMenusu(), d);
        };
        if (kimlik == Cop) d.MouseEnter += (_, _) => CopaBak();
        Guncelle(d);
        return d;
    }

    public void Guncelle(DockDugmesi d)
    {
        switch (d.Kimlik)
        {
            case Muzik: d.SimgeYaz(_medya?.Caliyor == true ? "\uE769" : "\uE768", _medya?.Sarki is { Length: > 0 } s ? s : "Müzik"); break;
            case Indirilen: d.SimgeYaz("\uE896", "İndirilenler"); break;
            case Cop: d.SimgeYaz("\uE74D", _copOge == 0 ? "Çöp kutusu boş" : $"Çöp kutusu, {_copOge} öğe", 1 + Math.Min(0.35, _copOge / 150.0)); break;
        }
    }

    public void Dispose()
    {
        _baglam.BayrakDegisti -= Bayraklar;
        _copTik.Stop();
        _medya?.Dispose();
    }

    private void Bayraklar()
    {
        if (_baglam.Bayrak("dock-muzik") && _medya is null)
        {
            _medya = new Medya();
            _medya.Degisti += _degisti;
            _medya.Baslat();
        }
        else if (!_baglam.Bayrak("dock-muzik")) { _medya?.Dispose(); _medya = null; }
        _copTik.IsEnabled = _baglam.Bayrak("dock-cop");
        if (_copTik.IsEnabled) CopaBak();
        _degisti();
    }

    private void CopaBak()
    {
        if (CopKutusu.Bak() is not { } b || b.Oge == _copOge) return;
        _copOge = b.Oge;
        _degisti();
    }

    private ContextMenu? Menu(string kimlik)
    {
        var m = new ContextMenu();
        if (kimlik == Muzik)
        {
            Ekle(m, "Sonraki şarkı", () => _medya?.Sonraki());
            Ekle(m, "Önceki şarkı", () => _medya?.Onceki());
        }
        else if (kimlik == Cop)
        {
            Ekle(m, "Çöp kutusunu boşalt", () =>
            {
                if (CopKutusu.Bak() is not { Oge: > 0 } || !CopKutusu.Bosalt()) return;
                if (CopKutusu.Bak() is { Oge: 0 }) Sesler.Cal(SesTuru.Kagit);
                CopaBak();
            }).IsEnabled = _copOge > 0;
        }
        else return null;
        return m;
    }

    private static ContextMenu IndirilenMenusu()
    {
        var m = new ContextMenu();
        var klasor = Windows.Storage.UserDataPaths.GetDefault().Downloads;
        try
        {
            foreach (var f in new DirectoryInfo(klasor).EnumerateFiles().Where(f => (f.Attributes & FileAttributes.Hidden) == 0 && !Indirme.Gecici(f.FullName)).OrderByDescending(f => f.LastWriteTimeUtc).Take(10))
                Ekle(m, f.Name.Length > 60 ? f.Name[..57] + "..." : f.Name, () => Ac(f.FullName), f.FullName);
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { }
        if (m.Items.Count > 0) m.Items.Add(new Separator());
        Ekle(m, "Klasörü aç", () => Ac("explorer.exe", klasor));
        return m;
    }

    internal static MenuItem Ekle(ItemsControl menu, string ad, Action yap, string? ikonYolu = null)
    {
        var m = new MenuItem { Header = new TextBlock { Text = ad } };
        if (ikonYolu is not null && IkonDeposu.Kucuk(ikonYolu) is { } i) m.Icon = new Image { Source = i, Width = 16, Height = 16 };
        m.Click += (_, _) => yap();
        menu.Items.Add(m);
        return m;
    }

    internal static void Ac(string yol, string arguman = "")
    {
        try { Process.Start(new ProcessStartInfo(yol, arguman) { UseShellExecute = true })?.Dispose(); }
        catch (Exception h) when (h is System.ComponentModel.Win32Exception or FileNotFoundException) { }
    }

    /// <summary>Dock'tan kaldırılan ikonun yerinde dağılan duman.</summary>
    public static void Duman(Canvas tuval, Point orta)
    {
        for (var i = 0; i < 16; i++)
        {
            var (aci, uzak, boy) = (Random.Shared.NextDouble() * Math.PI * 2, 14 + Random.Shared.NextDouble() * 34, 10 + Random.Shared.NextDouble() * 18);
            var kay = new TranslateTransform();
            var e = new Ellipse { Width = boy, Height = boy, IsHitTestVisible = false, RenderTransform = kay, Fill = new RadialGradientBrush(Color.FromArgb(190, 215, 225, 230), Color.FromArgb(0, 215, 225, 230)) };
            Canvas.SetLeft(e, orta.X - boy / 2);
            Canvas.SetTop(e, orta.Y - boy / 2);
            tuval.Children.Add(e);
            var sure = TimeSpan.FromMilliseconds(450 + Random.Shared.Next(250));
            var yumusak = new CubicEase { EasingMode = EasingMode.EaseOut };
            kay.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(Math.Cos(aci) * uzak, sure) { EasingFunction = yumusak });
            kay.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(Math.Sin(aci) * uzak - 16, sure) { EasingFunction = yumusak });
            var sol = new DoubleAnimation(0, sure);
            sol.Completed += (_, _) => tuval.Children.Remove(e);
            e.BeginAnimation(UIElement.OpacityProperty, sol);
        }
    }
}
