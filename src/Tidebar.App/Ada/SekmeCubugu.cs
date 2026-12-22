using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Tidebar.App.Ada;

/// <summary>Adanın altındaki sekme düğmeleri. Yana sürükleyince sıra değişir.</summary>
internal sealed class SekmeCubugu : StackPanel
{
    private const double DugmeEni = 46;
    private const double SurukleEsigi = 8;
    private readonly List<(AdaSekmesi Sekme, RadioButton Dugme)> _dugmeler = [];
    private RadioButton? _tutulan;
    private double _basladigiX;
    private bool _surukleniyor;

    public SekmeCubugu(IReadOnlyList<AdaSekmesi> sekmeler)
    {
        Orientation = Orientation.Horizontal;
        HorizontalAlignment = HorizontalAlignment.Center;
        foreach (var s in sekmeler)
        {
            var d = new RadioButton
            {
                Content = s.Simge,
                Width = DugmeEni,
                ToolTip = s.Ad,
                GroupName = null,
                Style = (Style)Application.Current.FindResource("SekmeDugmesi"),
            };
            AutomationProperties.SetName(d, s.Ad);
            d.Checked += (_, _) => Secildi?.Invoke(s);
            d.PreviewMouseLeftButtonDown += Basildi;
            d.PreviewMouseMove += Oynadi;
            d.PreviewMouseLeftButtonUp += Birakildi;
            d.LostMouseCapture += (_, _) => Bitir();
            _dugmeler.Add((s, d));
            Children.Add(d);
        }
    }

    public event Action<AdaSekmesi>? Secildi;
    public event Action<IReadOnlyList<string>>? SiraDegisti;

    /// <summary>Görünen sıradaki komşu sekmeye geçer.</summary>
    public void Kaydir(int yon)
    {
        var liste = Children.Cast<RadioButton>().ToList();
        var n = liste.FindIndex(d => d.IsChecked == true) + yon;
        if (n < 0 || n >= liste.Count) return;
        liste[n].IsChecked = true;
        // Komşusu da görünsün ki devamı olduğu anlaşılsın.
        liste[Math.Clamp(n + yon, 0, liste.Count - 1)].BringIntoView();
    }

    /// <summary>Sekmenin çubuktaki yeri.</summary>
    public int Yeri(AdaSekmesi s) => Children.IndexOf(_dugmeler.First(d => d.Sekme == s).Dugme);

    public void Sec(int dizin) => _dugmeler[dizin].Dugme.IsChecked = true;
    public void Sec(AdaSekmesi s) => _dugmeler.First(d => d.Sekme == s).Dugme.IsChecked = true;

    private void Basildi(object s, MouseButtonEventArgs e)
    {
        _tutulan = (RadioButton)s;
        _basladigiX = e.GetPosition(this).X;
        _surukleniyor = false;
    }

    private void Oynadi(object s, MouseEventArgs e)
    {
        if (_tutulan is null || e.LeftButton != MouseButtonState.Pressed) return;
        var x = e.GetPosition(this).X;
        if (!_surukleniyor)
        {
            if (Math.Abs(x - _basladigiX) < SurukleEsigi) return;
            _surukleniyor = true;
            Mouse.Capture(_tutulan);
        }

        var eski = Children.IndexOf(_tutulan);
        var yeni = Math.Clamp((int)(x / DugmeEni), 0, Children.Count - 1);
        if (yeni != eski)
        {
            Children.RemoveAt(eski);
            Children.Insert(yeni, _tutulan);
            Mouse.Capture(_tutulan);
            _basladigiX += (yeni - eski) * DugmeEni;
        }
        _tutulan.RenderTransform = new TranslateTransform(x - _basladigiX, 0);
    }

    private void Birakildi(object s, MouseButtonEventArgs e)
    {
        if (!_surukleniyor) { _tutulan = null; return; }
        e.Handled = true; // Sürükleme tıklama sayılmasın.
        var sira = Children.Cast<RadioButton>().Select(c => _dugmeler.First(d => d.Dugme == c).Sekme.Kimlik).ToList();
        Bitir();
        Mouse.Capture(null);
        SiraDegisti?.Invoke(sira);
    }

    private void Bitir()
    {
        // Sıra değişirken düğme ağaçtan bir an çıkar ve yakalamayı kaybeder; o sırada sürükleme sürüyor.
        if (_tutulan is { Parent: null }) return;
        if (_tutulan is not null) _tutulan.RenderTransform = Transform.Identity;
        _tutulan = null;
        _surukleniyor = false;
    }
}
