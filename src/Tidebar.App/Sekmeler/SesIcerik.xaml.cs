using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Tidebar.App.Pencereler;
using Tidebar.Native;

namespace Tidebar.App.Sekmeler;

/// <summary>Kaydırıcılı bir satır: genel ses, parlaklık veya bir uygulama.</summary>
internal sealed class SesSatiri(string ad, Action<double> yaz, Action<bool>? sustur) : Bildiren
{
    private double _duzey;
    private bool _sessiz;

    public string Ad => ad;
    public bool Susar => sustur is not null;
    public string Simge => !Susar ? "\uE706" : _sessiz ? "\uE74F" : "\uE767";
    public string Ipucu => !Susar ? ad : _sessiz ? Dil.B($"{ad}: sesi aç") : Dil.B($"{ad}: sesi kapat");
    public string Yazi => Dil.B($"%{_duzey:0}");

    public double Duzey
    {
        get => _duzey;
        set
        {
            if (value == _duzey) return;
            _duzey = value;
            yaz(value / 100);
            if (_sessiz && value > 0) Cevir();
            Bildir("");
        }
    }

    public void Oku(double duzey, bool sessiz)
    {
        (_duzey, _sessiz) = (Math.Round(duzey * 100), sessiz);
        Bildir("");
    }

    public void Cevir()
    {
        _sessiz = !_sessiz;
        sustur?.Invoke(_sessiz);
        Bildir("");
    }
}

/// <summary>Genel ses, ekran parlaklığı ve ses çalan uygulamalar.</summary>
internal sealed partial class SesIcerik : UserControl
{
    private static readonly Dictionary<string, string> Adlar = new(StringComparer.OrdinalIgnoreCase)
    {
        [""] = "Sistem sesleri", ["msedge"] = "Edge", ["msedgewebview2"] = Dil.C("Web içeriği"), ["vlc"] = "VLC", ["obs64"] = "OBS", ["ms-teams"] = "Teams",
    };

    private readonly ObservableCollection<SesSatiri> _satirlar = [];
    private readonly Dictionary<string, SesSatiri> _uygulamalar = [];
    private readonly SesSatiri _genel = new(Dil.C("Genel ses"), Ses.DuzeyYaz, Ses.SessizYaz);
    private readonly SesSatiri _parlaklik = new(Dil.C("Parlaklık"), d => Parlaklik.Yaz((int)Math.Round(d * 100)), null);
    private readonly DispatcherTimer _tik = new() { Interval = TimeSpan.FromSeconds(2) };

    public SesIcerik()
    {
        InitializeComponent();
        Satirlar.ItemsSource = _satirlar;
        _tik.Tick += (_, _) => Yenile();
        IsVisibleChanged += (_, _) =>
        {
            _tik.IsEnabled = IsVisible;
            if (IsVisible) Yenile();
        };
        Unloaded += (_, _) => _tik.Stop();
    }

    private void Yenile()
    {
        if (Satirlar.IsMouseCaptureWithin) return; // Kullanıcı kaydırırken düzey ezilmesin.
        var yeni = new List<SesSatiri>();
        if (Ses.Oku() is { } g) { _genel.Oku(g.Duzey, g.Sessiz); yeni.Add(_genel); }
        if (Parlaklik.Oku() is { } p) { _parlaklik.Oku(p / 100.0, false); yeni.Add(_parlaklik); }
        foreach (var o in Ses.Uygulamalar().OrderBy(o => o.Surec.Length == 0).ThenBy(o => o.Surec, StringComparer.OrdinalIgnoreCase))
        {
            if (!_uygulamalar.TryGetValue(o.Surec, out var s))
                _uygulamalar[o.Surec] = s = new SesSatiri(Ad(o.Surec), d => Ses.UygulamaDuzeyi(o.Surec, d), k => Ses.UygulamaSessiz(o.Surec, k));
            s.Oku(o.Duzey, o.Sessiz);
            yeni.Add(s);
        }
        // Liste aynıysa dokunulmaz; klavye odağı ve kaydırma yeri korunur.
        if (!yeni.SequenceEqual(_satirlar))
        {
            _satirlar.Clear();
            foreach (var s in yeni) _satirlar.Add(s);
        }
        Bos.Visibility = yeni.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private static string Ad(string surec) => Adlar.TryGetValue(surec, out var ad) ? ad : char.ToUpperInvariant(surec[0]) + surec[1..];

    private void SimgeTikla(object s, RoutedEventArgs e) => ((SesSatiri)((Button)s).DataContext).Cevir();
}
