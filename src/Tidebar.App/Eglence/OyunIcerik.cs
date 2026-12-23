using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.Core;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Eglence;

/// <summary>Adadaki oyun sekmesi. Tıklayınca klavyeyi alır, sekme kapanınca oyun durur.</summary>
internal sealed class OyunIcerik : UserControl
{
    private readonly Baglam _b;
    private readonly DispatcherTimer _tik = new(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(115) };
    private readonly Tahta _tahta;
    private readonly TextBlock _yazi = Yazi("", 12.5, soluk: true);
    private YilanOyunu _yilan = new(28, 12);
    private Oyun2048 _kare = new();
    private bool _yilanMi = true, _kazandi;

    public OyunIcerik(Baglam b)
    {
        _b = b;
        // Ada bu etikete tıklanınca klavyeyi bize verir.
        (Focusable, Tag, FocusVisualStyle) = (true, "klavye", null);
        AutomationProperties.SetName(this, Dil.C("Mini oyunlar"));
        _tahta = new Tahta(this);
        var ust = new DockPanel { Margin = new Thickness(18, 4, 14, 2) };
        var dugmeler = Yatay(Dugme(Dil.C("Yılan"), () => Sec(true)), Dugme("2048", () => Sec(false)), Dugme(Dil.C("Yeni oyun"), Yeni));
        foreach (Button d in dugmeler.Children) d.Focusable = false;
        DockPanel.SetDock(dugmeler, Dock.Left);
        _yazi.HorizontalAlignment = HorizontalAlignment.Right;
        ust.Children.Add(dugmeler);
        ust.Children.Add(_yazi);
        DockPanel.SetDock(ust, Dock.Top);
        Content = new DockPanel { Background = Brushes.Transparent, Children = { ust, _tahta } };
        _tik.Tick += (_, _) => { _yilan.Adim(); Bak(); };
        IsVisibleChanged += (_, _) => { if (!IsVisible) _tik.Stop(); };
        LostKeyboardFocus += (_, _) => { _tik.Stop(); Bak(); };
        MouseLeftButtonDown += (_, _) => Focus();
        PreviewKeyDown += Bas;
        Bak();
    }

    private void Sec(bool yilan) { _tik.Stop(); _yilanMi = yilan; Bak(); }

    private void Yeni()
    {
        _tik.Stop();
        if (_yilanMi) _yilan = new(28, 12); else (_kare, _kazandi) = (new(), false);
        Bak();
    }

    private void Bas(object s, KeyEventArgs e)
    {
        Yon? y = e.Key switch { Key.Up or Key.W => Yon.Yukari, Key.Down or Key.S => Yon.Asagi, Key.Left or Key.A => Yon.Sol, Key.Right or Key.D => Yon.Sag, _ => null };
        if (y is null && e.Key is not (Key.Space or Key.Enter)) return;
        e.Handled = true;
        var bitti = _yilanMi ? _yilan.Bitti : _kare.Bitti;
        if (y is null) { if (bitti) Yeni(); if (_yilanMi && !_tik.IsEnabled) _tik.Start(); else _tik.Stop(); }
        else if (bitti) return;
        else if (_yilanMi) { _yilan.Don(y.Value); _tik.Start(); }
        else if (_kare.Kaydir(y.Value) && _kare.EnBuyuk >= 2048 && !_kazandi) { _kazandi = true; _b.OlayBildir("kare2048"); }
        Bak();
    }

    private void Bak()
    {
        var v = _b.EglenceDeposu.Veri;
        var bitti = _yilanMi ? _yilan.Bitti : _kare.Bitti;
        if (bitti)
        {
            _tik.Stop();
            if (_yilanMi && _yilan.Puan > v.YilanRekoru) _b.EglenceDeposu.Degistir(x => x.YilanRekoru = _yilan.Puan);
            if (!_yilanMi && _kare.Puan > v.Rekor2048) _b.EglenceDeposu.Degistir(x => x.Rekor2048 = _kare.Puan);
            if (_yilanMi && _yilan.Puan >= 20) _b.OlayBildir("yilan20");
        }
        var (puan, rekor) = _yilanMi ? (_yilan.Puan, v.YilanRekoru) : (_kare.Puan, v.Rekor2048);
        _yazi.Text = bitti ? Dil.B($"Bitti: {puan}. Boşlukla yeniden") : Dil.B($"{puan} puan, rekor {Math.Max(rekor, puan)}");
        _tahta.InvalidateVisual();
    }

    private sealed class Tahta(OyunIcerik o) : FrameworkElement
    {
        protected override void OnRender(DrawingContext c)
        {
            var (en, boy) = (ActualWidth, ActualHeight - 6);
            if (en < 40 || boy < 40) return;
            if (o._yilanMi) Yilan(c, en, boy); else Kareler(c, en, boy);
            if (o.IsKeyboardFocused || (o._yilanMi ? o._yilan.Bitti : o._kare.Bitti)) return;
            var y = Metin(Dil.C("Oynamak için tıkla, sonra ok tuşları"), 13);
            var r = new Rect((en - y.Width) / 2 - 12, (boy - y.Height) / 2 - 6, y.Width + 24, y.Height + 12);
            c.DrawRoundedRectangle(Kaynak<Brush>("Zemin"), null, r, 10, 10);
            c.DrawText(y, new Point(r.X + 12, r.Y + 6));
        }

        private FormattedText Metin(string s, double boyut, Brush? f = null) =>
            new(s, System.Globalization.CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(Palet.Tek.Yazi, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal), boyut, f ?? Kaynak<Brush>("Metin"), VisualTreeHelper.GetDpi(this).PixelsPerDip);

        private void Yilan(DrawingContext c, double en, double boy)
        {
            var y = o._yilan;
            var b = Math.Floor(Math.Min((en - 28) / y.En, boy / y.Boy));
            var (sol, ust) = ((en - b * y.En) / 2, (boy - b * y.Boy) / 2);
            c.DrawRoundedRectangle(Palet.OrtuFircasi(20), null, new Rect(sol - 3, ust - 3, b * y.En + 6, b * y.Boy + 6), 8, 8);
            var renk = Kaynak<Brush>("Vurgu");
            foreach (var (x, k) in y.Govde) c.DrawRoundedRectangle(renk, null, new Rect(sol + x * b + 0.5, ust + k * b + 0.5, b - 1, b - 1), 3, 3);
            c.DrawEllipse(Kaynak<Brush>("Uyari"), null, new Point(sol + (y.Yem.X + 0.5) * b, ust + (y.Yem.Y + 0.5) * b), b * 0.4, b * 0.4);
        }

        private void Kareler(DrawingContext c, double en, double boy)
        {
            const double Bosluk = 4;
            var b = Math.Floor((boy - 3 * Bosluk) / 4);
            var (kEn, renk) = (Math.Min(b * 1.8, (en - 40) / 4), Palet.Tek.Vurgu);
            var sol = (en - 4 * kEn - 3 * Bosluk) / 2;
            for (var i = 0; i < 16; i++)
            {
                var k = o._kare.Kareler[i];
                var r = new Rect(sol + i % 4 * (kEn + Bosluk), i / 4 * (b + Bosluk), kEn, b);
                // Sayı büyüdükçe kare vurgu rengine yaklaşır.
                var a = k == 0 ? 0 : Math.Min(1, Math.Log2(k) / 11);
                c.DrawRoundedRectangle(k == 0 ? Palet.OrtuFircasi(20) : new SolidColorBrush(Color.FromArgb((byte)(40 + 215 * a), renk.R, renk.G, renk.B)), null, r, 6, 6);
                if (k == 0) continue;
                var koyu = a > 0.55 && 0.299 * renk.R + 0.587 * renk.G + 0.114 * renk.B > 140;
                var m = Metin(k.ToString(), Math.Min(20, b * 0.6), koyu ? Brushes.Black : null);
                c.DrawText(m, new Point(r.X + (r.Width - m.Width) / 2, r.Y + (r.Height - m.Height) / 2));
            }
        }
    }
}
