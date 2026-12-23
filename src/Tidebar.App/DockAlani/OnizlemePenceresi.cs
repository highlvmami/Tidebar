using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Tidebar.Core;
using Tidebar.Native;
using Tidebar.App.Gorsel;

namespace Tidebar.App.DockAlani;

/// <summary>Dock ikonunun üstünde, açık pencerelerin canlı küçük görüntüleri. DWM saydam pencereye çizemediği için ayrı bir penceredir.</summary>
internal sealed class OnizlemePenceresi : Window
{
    private const double En = 212, Boy = 132, Ust = 30, Ara = 10;
    private const int EnFazla = 5;
    private readonly List<Onizleme> _onizlemeler = [];
    private readonly IReadOnlyList<AcikPencere> _pencereler;
    private readonly Ekran _ekran;
    private readonly DockKenar _kenar;
    private readonly (int Orta, int Alt) _yer;

    /// <param name="yer">Fiziksel piksel. Dock alttaysa yatay orta ve alt kenar, yandaysa dock'a bakan kenar ve dikey orta.</param>
    public OnizlemePenceresi(Ekran ekran, IReadOnlyList<AcikPencere> pencereler, (int Orta, int Alt) yer, DockKenar kenar, Action kapan)
    {
        (_ekran, _yer, _kenar, _pencereler) = (ekran, yer, kenar, [.. pencereler.Take(EnFazla)]);
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = ShowActivated = false;
        Topmost = true;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Title = Dil.C("Tidebar pencere önizlemesi");
        Background = (Brush)FindResource("Zemin");
        Foreground = (Brush)FindResource("Metin");
        var satir = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(Ara, 0, 0, 0) };
        foreach (var p in _pencereler)
        {
            var kapat = new Button { Content = new TextBlock { Text = "\uE711", Style = (Style)FindResource("Simge"), FontSize = 11 }, Style = (Style)FindResource("SimgeDugmesi"), Width = 24, Height = 24 };
            AutomationProperties.SetName(kapat, Dil.B($"Kapat: {p.Baslik}"));
            kapat.Click += (_, _) => { AcikPencereler.Kapat(p.Tutamac); kapan(); };
            DockPanel.SetDock(kapat, Dock.Right);
            var d = new Button { Style = (Style)FindResource("SatirDugmesi"), Height = Boy + Ara / 2, Width = En };
            AutomationProperties.SetName(d, p.Baslik);
            d.Click += (_, _) => { AcikPencereler.OneGetir(p.Tutamac); kapan(); };
            satir.Children.Add(new StackPanel
            {
                Width = En, Margin = new Thickness(0, 0, Ara, 0),
                Children = { new DockPanel { Height = Ust, Children = { kapat, new TextBlock { Text = p.Baslik, Boy = 12, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center } } }, d },
            });
        }
        Content = satir;
    }

    public Dikdortgen Alan
    {
        get
        {
            var o = _ekran.Olcek;
            var en = (int)((_pencereler.Count * (En + Ara) + Ara) * o);
            if (_kenar != DockKenar.Alt)
            {
                var (boy, c) = ((int)((Ust + Boy + Ara) * o), _ekran.CalismaAlani);
                var (x, y) = (_kenar == DockKenar.Sol ? _yer.Orta : _yer.Orta - en, Math.Clamp(_yer.Alt - boy / 2, c.Ust + 8, Math.Max(c.Ust + 8, c.Alt - boy - 8)));
                return new Dikdortgen(x, y, x + en, y + boy);
            }
            var sol = Math.Clamp(_yer.Orta - en / 2, _ekran.Alan.Sol + 8, Math.Max(_ekran.Alan.Sol + 8, _ekran.Alan.Sag - en - 8));
            return new Dikdortgen(sol, _yer.Alt - (int)((Ust + Boy + Ara) * o), sol + en, _yer.Alt);
        }
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var p = new WindowInteropHelper(this).Handle;
        Pencere.KatmanYap(p);
        Pencere.YuvarlakKose(p);
        var (a, o) = (Alan, _ekran.Olcek);
        Pencere.EnUsteYerlestir(p, a.Sol, a.Ust, a.Genislik, a.Yukseklik);
        Pencere.EnUsteYerlestir(p, a.Sol, a.Ust, a.Genislik, a.Yukseklik);
        for (var i = 0; i < _pencereler.Count; i++)
        {
            if (Onizleme.Ac(p, _pencereler[i].Tutamac) is not { } g) continue;
            var sol = (int)((Ara + i * (En + Ara)) * o);
            g.Yerlestir(new Dikdortgen(sol, (int)(Ust * o), sol + (int)(En * o), (int)((Ust + Boy) * o)));
            _onizlemeler.Add(g);
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        foreach (var g in _onizlemeler) g.Dispose();
        base.OnClosed(e);
    }
}
