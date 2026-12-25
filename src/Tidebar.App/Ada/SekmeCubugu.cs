using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Tidebar.App.Gorsel;
using Tidebar.Core;

namespace Tidebar.App.Ada;

/// <summary>
/// Adanın altındaki sekme düğmeleri. Seçili sekme adını da yazar. Gruplar açıkken yalnızca seçili grubun sekmeleri görünür,
/// diğer gruplar tek simge olarak durur. Yana sürükleyince sıra değişir.
/// </summary>
internal sealed class SekmeCubugu : StackPanel
{
    private const double SurukleEsigi = 8;
    private readonly List<(AdaSekmesi Sekme, RadioButton Dugme, string Grup)> _dugmeler = [];
    private readonly Dictionary<string, Button> _gruplar = [];
    private RadioButton? _tutulan;
    private double _basladigiX;
    private bool _surukleniyor;
    private readonly bool _daire;

    public SekmeCubugu(IReadOnlyList<AdaSekmesi> sekmeler, bool gruplu, bool daire = false)
    {
        _daire = daire;
        Orientation = Orientation.Horizontal;
        HorizontalAlignment = HorizontalAlignment.Center;
        // Sığan az sayıda sekmeyi gruplamak yalnızca fazladan tıklama olurdu.
        gruplu &= sekmeler.Count > 8;
        foreach (var grup in gruplu ? SekmeGruplari.Hepsi.Select(g => (SekmeGruplari.Grup?)g) : [null])
        {
            var uyeler = grup is null ? sekmeler : [.. sekmeler.Where(s => SekmeGruplari.Bul(s.Kimlik) == grup)];
            if (uyeler.Count == 0) continue;
            if (grup is not null) Children.Add(_gruplar[grup.Kimlik] = GrupDugmesi(grup));
            foreach (var s in uyeler)
            {
                var d = new RadioButton { Content = s.Simge, ToolTip = s.Ad, GroupName = null, Style = (Style)Application.Current.FindResource(daire ? "DaireSekme" : "SekmeDugmesi") };
                if (!daire) (d.MinWidth, d.Margin) = (32, new Thickness(-1, 0, -1, 0));
                Etiket.SetMetin(d, s.Ad);
                AutomationProperties.SetName(d, s.Ad);
                d.Checked += (_, _) => { GrubuAc(grup?.Kimlik); Secildi?.Invoke(s); d.Dispatcher.InvokeAsync(d.BringIntoView, System.Windows.Threading.DispatcherPriority.Loaded); };
                d.PreviewMouseLeftButtonDown += Basildi;
                d.PreviewMouseMove += Oynadi;
                d.PreviewMouseLeftButtonUp += Birakildi;
                d.LostMouseCapture += (_, _) => Bitir();
                Tasima.Bekleyince(d, () => d.IsChecked = true, Tasima.Ic);
                _dugmeler.Add((s, d, grup?.Kimlik ?? ""));
                Children.Add(d);
            }
        }
    }

    public event Action<AdaSekmesi>? Secildi;
    public event Action<IReadOnlyList<string>>? SiraDegisti;

    private Button GrupDugmesi(SekmeGruplari.Grup g)
    {
        var d = new Button { Content = new TextBlock { Text = g.Simge, Style = (Style)Application.Current.FindResource("Simge"), FontSize = 16 }, Style = (Style)Application.Current.FindResource("SimgeDugmesi"), Width = 30, Height = 32, Margin = new Thickness(1, 0, 1, 0), ToolTip = g.Ad, Opacity = 0.6 };
        if (_daire) (d.Width, d.Height, d.Margin) = (40, 40, new Thickness(0));
        AutomationProperties.SetName(d, Dil.B($"{g.Ad} grubu"));
        d.Click += (_, _) => Sirali.First(b => b.Grup == g.Kimlik).Dugme.IsChecked = true;
        Tasima.Bekleyince(d, () => Sirali.First(b => b.Grup == g.Kimlik).Dugme.IsChecked = true, Tasima.Ic);
        return d;
    }

    private void GrubuAc(string? grup)
    {
        if (grup is null) return;
        foreach (var (k, d) in _gruplar) d.Visibility = k == grup ? Visibility.Collapsed : Visibility.Visible;
        foreach (var (_, d, g) in _dugmeler) d.Visibility = g == grup ? Visibility.Visible : Visibility.Collapsed;
    }

    private IEnumerable<(AdaSekmesi Sekme, RadioButton Dugme, string Grup)> Sirali => Children.OfType<RadioButton>().Select(c => _dugmeler.First(d => d.Dugme == c));

    /// <summary>Sıradaki komşu sekmeye geçer, grubun sonunda yandaki gruba atlar.</summary>
    public void Kaydir(int yon)
    {
        var liste = Sirali.Select(s => s.Dugme).ToList();
        var n = liste.FindIndex(d => d.IsChecked == true) + yon;
        if (n < 0 || n >= liste.Count) return;
        liste[n].IsChecked = true;
        // Komşusu da görünsün ki devamı olduğu anlaşılsın.
        liste[Math.Clamp(n + yon, 0, liste.Count - 1)].BringIntoView();
    }

    /// <summary>Sekmenin çubuktaki yeri.</summary>
    public int Yeri(AdaSekmesi s) => Children.IndexOf(_dugmeler.First(d => d.Sekme == s).Dugme);

    public void IlkiniSec() => Sirali.First().Dugme.IsChecked = true;
    public void Sec(AdaSekmesi s) => _dugmeler.First(d => d.Sekme == s).Dugme.IsChecked = true;
    public void Sec(string kimlik) { if (_dugmeler.FirstOrDefault(d => d.Sekme.Kimlik == kimlik).Dugme is { } d) d.IsChecked = true; }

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

        // Komşunun yarısını geçince yer değiştirir. Sekme kendi grubunun dışına çıkmaz.
        var komsular = Children.OfType<RadioButton>().Where(d => d.Visibility == Visibility.Visible).ToList();
        var i = komsular.IndexOf(_tutulan);
        var kayma = x - _basladigiX;
        var k = kayma > 0 ? i + 1 : i - 1;
        if (k >= 0 && k < komsular.Count && Math.Abs(kayma) > komsular[k].ActualWidth * 0.6)
        {
            var yer = Children.IndexOf(komsular[k]);
            _basladigiX += Math.Sign(kayma) * komsular[k].ActualWidth;
            Children.Remove(_tutulan);
            Children.Insert(yer, _tutulan);
            Mouse.Capture(_tutulan);
        }
        _tutulan.RenderTransform = new TranslateTransform(x - _basladigiX, 0);
    }

    private void Birakildi(object s, MouseButtonEventArgs e)
    {
        if (!_surukleniyor) { _tutulan = null; return; }
        e.Handled = true; // Sürükleme tıklama sayılmasın.
        var sira = Sirali.Select(d => d.Sekme.Kimlik).ToList();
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
