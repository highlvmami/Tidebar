using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Tidebar.App.BaslatMenusu;
using Tidebar.App.Ortam;
using Tidebar.Core;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Komut;

/// <summary>Arama sonuçları ve seçili dosyanın önizlemesi. Yazı kutusu dışarıdadır; ok ve Enter tuşları <see cref="Tus"/> ile iletilir.</summary>
internal sealed class SonucListesi : DockPanel
{
    public const double SatirBoy = 46;
    private readonly Baglam _baglam;
    private readonly AramaMotoru _motor;
    private readonly Action _kapat;
    private readonly bool _dar;
    private readonly AramaOnizleme _onizleme;
    private readonly ListBox _liste = new() { Background = Brushes.Transparent, BorderThickness = new Thickness(0), Focusable = false };
    private readonly List<TextBlock> _altlar = [];
    private string? _metin;
    private bool _birakildi;

    /// <param name="onizlemeEni">Dosya seçilince sağda açılan alanın eni.</param>
    /// <param name="dar">Önizleme açılınca satırlar daralıyorsa ikinci yazı gizlenir.</param>
    public SonucListesi(Baglam baglam, AramaMotoru motor, Action kapat, double onizlemeEni, bool dar)
    {
        (_baglam, _motor, _kapat, _dar) = (baglam, motor, kapat, dar);
        _onizleme = new AramaOnizleme(baglam.Uygulamalar, kapat) { Width = onizlemeEni - 22, Visibility = Visibility.Collapsed };
        AutomationProperties.SetName(_liste, Dil.C("Sonuçlar"));
        _liste.SetResourceReference(Control.ForegroundProperty, "Metin");
        ScrollViewer.SetHorizontalScrollBarVisibility(_liste, ScrollBarVisibility.Disabled);
        _liste.SelectionChanged += (_, _) => Secildi();
        SetDock(_onizleme, Dock.Right);
        Children.Add(_onizleme);
        Children.Add(_liste);
        Unloaded += (_, _) => _birakildi = true;
        Loaded += (_, _) => _birakildi = false;
    }

    /// <summary>Uygulama satırına sağ tıklanınca.</summary>
    public Action<Uygulama, UIElement>? SagTik { get; set; }
    /// <summary>Sonuç sayısı veya önizleme değişti.</summary>
    public event Action? Degisti;
    public int Sayi => _liste.Items.Count;
    public bool OnizlemeVar => _onizleme.Visibility == Visibility.Visible;

    public void Ara(string metin)
    {
        if (_metin is null) _motor.Hazirla(() => { if (!_birakildi && _metin?.Length > 1) Doldur(); });
        _metin = metin.Trim();
        Doldur();
    }

    private void Doldur()
    {
        var m = _metin!;
        _liste.Items.Clear();
        _altlar.Clear();
        foreach (var x in _motor.Ara(m, () => { if (!_birakildi && _metin == m) Doldur(); })) _liste.Items.Add(Oge(x));
        _liste.SelectedIndex = 0;
        Secildi();
    }

    private void Secildi()
    {
        var yol = _baglam.Bayrak("arama-onizleme") && _liste.SelectedItem is ListBoxItem { Tag: AramaSonucu { Yol: { } y } } ? y : null;
        _onizleme.Goster(yol);
        _onizleme.Visibility = yol is null ? Visibility.Collapsed : Visibility.Visible;
        if (_dar) foreach (var a in _altlar) a.Visibility = yol is null ? Visibility.Visible : Visibility.Collapsed;
        Degisti?.Invoke();
    }

    private ListBoxItem Oge(AramaSonucu s)
    {
        FrameworkElement ikon = s.Im is not null ? new TextBlock { Text = s.Im, FontFamily = new FontFamily(s.Im.Length == 1 ? "Segoe UI, Segoe UI Symbol" : "Segoe UI Emoji, Segoe UI Symbol"), FontSize = 20, Width = 30, TextAlignment = TextAlignment.Center } : s.Ikon is not null ? new Image { Source = s.Ikon, Width = 26, Height = 26 } : new TextBlock { Text = s.Simge ?? "\uE8A5", Style = Kaynak<Style>("Simge"), FontSize = 17, Width = 26, TextAlignment = TextAlignment.Center };
        ikon.Margin = new Thickness(6, 0, 12, 0);
        ikon.VerticalAlignment = VerticalAlignment.Center;
        DockPanel.SetDock(ikon, Dock.Left);
        var alt = Yazi(s.Alt ?? "", 11.5, soluk: true);
        (alt.MaxWidth, alt.Margin) = (240, new Thickness(12, 0, 4, 0));
        DockPanel.SetDock(alt, Dock.Right);
        _altlar.Add(alt);
        var i = new ListBoxItem { Content = new DockPanel { Children = { ikon, alt, Yazi(s.Ad, 14) } }, Tag = s, Height = SatirBoy, Style = Kaynak<Style>("AramaSatiri") };
        AutomationProperties.SetName(i, s.Ad);
        i.PreviewMouseLeftButtonUp += (_, _) => Calistir(s);
        if (s.Program is { } u) i.MouseRightButtonUp += (_, e) => { if (SagTik is null) return; e.Handled = true; SagTik(u, i); };
        return i;
    }

    /// <returns>Tuş listenin işiyse true.</returns>
    public bool Tus(Key tus)
    {
        switch (tus)
        {
            case Key.Down or Key.Up when _liste.Items.Count > 0:
                _liste.SelectedIndex = (_liste.SelectedIndex + (tus == Key.Down ? 1 : -1) + _liste.Items.Count) % _liste.Items.Count;
                _liste.ScrollIntoView(_liste.SelectedItem);
                return true;
            case Key.Enter when _liste.SelectedItem is ListBoxItem { Tag: AramaSonucu s }: Calistir(s); return true;
            default: return false;
        }
    }

    private void Calistir(AramaSonucu s)
    {
        if (_birakildi) return;
        _kapat();
        _motor.Calistir(s);
    }
}
