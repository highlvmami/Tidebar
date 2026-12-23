using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Tidebar.App.Ortam;
using Tidebar.Core.Modul;
using Tidebar.Native;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Masaustu;

/// <summary>Canlı küçük kutu ve kenar istifi. Pencerenin kendisi yerinde durur, yalnızca arkaya gönderilir; Tidebar çökse de kaybolmaz.</summary>
internal sealed class CanliPencereler(Baglam baglam) : IModul
{
    private readonly List<CanliKutu> _kutular = [];
    private CanliKutu? _istif;
    private AcikPencereler? _izleyici;
    private DispatcherTimer? _yenile;
    private Func<IEnumerable<Komut.Komut>>? _komutlar;

    public void Baslat() => baglam.KomutKaynaklari.Add(_komutlar = () =>
    [
        new("pencere-kucult", Dil.C("Öndeki pencereyi canlı kutuya çevir"), "\uE8A7", Kutula),
        new("istif", _istif is null ? Dil.C("Pencereleri kenara diz") : Dil.C("Kenar istifini kapat"), "\uE7C4", IstifCevir),
    ]);

    public void Durdur()
    {
        baglam.KomutKaynaklari.Remove(_komutlar!);
        foreach (var k in _kutular.ToList()) k.Close();
        IstifKapat();
    }

    private void Kutula()
    {
        var l = IzgaraModulu.Pencereler(baglam);
        var p = l.Find(x => x.Tutamac == AcikPencereler.Ondeki()) ?? l.Find(x => PencereDuzeni.Al(x.Tutamac) is { Kucuk: false });
        if (p is null || _kutular.Any(k => k.Var(p.Tutamac))) return;
        var kutu = new CanliKutu(IzgaraModulu.EkranBul(p.Tutamac), [p], _kutular.Count, sagda: true);
        kutu.Closed += (_, _) => _kutular.Remove(kutu);
        _kutular.Add(kutu);
        kutu.Show();
        Native.Masaustu.EnAltaKoy(p.Tutamac);
    }

    private void IstifCevir()
    {
        if (_istif is not null) { IstifKapat(); return; }
        _izleyici = new AcikPencereler(() => Core.Oyunlar.Liste(baglam.Ayarlar.Simdiki.EkOyunlar));
        // Pencere olayları art arda gelir, liste bir kez yenilenir.
        _yenile = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(350) };
        _yenile.Tick += (_, _) => { _yenile.Stop(); IstifYenile(); };
        _izleyici.Degisti += IstifBekle;
        baglam.Izleyici.Tiklandi += IstifBekle;
        IstifYenile();
    }

    private void IstifBekle() { _yenile?.Stop(); _yenile?.Start(); }

    private void IstifYenile()
    {
        var onde = AcikPencereler.Ondeki();
        var l = _izleyici!.Listele().Where(p => p.Tutamac != onde && PencereDuzeni.Al(p.Tutamac) is { Kucuk: false }).Take(CanliKutu.EnFazla).ToList();
        if (_istif?.Ayni(l) == true) return;
        var eski = _istif;
        _istif = new CanliKutu(Ekran.Hepsi().First(e => e.Ana), l, 0, sagda: false);
        _istif.Closed += (s, _) => { if (_istif == s) IstifKapat(); };
        _istif.Show();
        eski?.Close();
    }

    private void IstifKapat()
    {
        _yenile?.Stop();
        baglam.Izleyici.Tiklandi -= IstifBekle;
        _izleyici?.Dispose();
        var i = _istif;
        (_istif, _yenile, _izleyici) = (null, null, null);
        i?.Close();
    }
}

/// <summary>Bir veya daha çok pencerenin canlı görüntüsünü alt alta gösterir. DWM saydam pencereye çizmediği için cam değildir.</summary>
internal sealed class CanliKutu : Window
{
    public const int EnFazla = 5;
    private const double En = 224, Boy = 132, Ust = 26, Ara = 8;
    private readonly Ekran _ekran;
    private readonly IReadOnlyList<AcikPencere> _pencereler;
    private readonly List<Onizleme> _onizlemeler = [];
    private readonly DispatcherTimer _denetle = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(2) };
    private readonly (int Sira, bool Sagda) _yer;

    public CanliKutu(Ekran ekran, IReadOnlyList<AcikPencere> pencereler, int sira, bool sagda)
    {
        (_ekran, _pencereler, _yer) = (ekran, pencereler, (sira, sagda));
        (WindowStyle, ResizeMode, ShowInTaskbar, ShowActivated, Topmost, WindowStartupLocation) = (WindowStyle.None, ResizeMode.NoResize, false, false, true, WindowStartupLocation.Manual);
        SetResourceReference(BackgroundProperty, "Zemin");
        SetResourceReference(ForegroundProperty, "Metin");
        Title = Dil.C("Tidebar canlı pencereler");
        var liste = new StackPanel { Margin = new Thickness(Ara, 0, Ara, 0) };
        if (pencereler.Count == 0) liste.Children.Add(new Gorsel.Bos("\uE78A", Dil.C("Arkada pencere yok")));
        foreach (var p in pencereler)
        {
            var kapat = Simge("\uE711", sagda ? Dil.C("Kutuyu kapat") : Dil.C("İstifi kapat"), sagda ? () => Ac(p) : Close, 22);
            DockPanel.SetDock(kapat, Dock.Right);
            var d = new Button { Style = Kaynak<Style>("SatirDugmesi"), Height = Boy, Width = En };
            AutomationProperties.SetName(d, p.Baslik);
            d.Click += (_, _) => Ac(p);
            var baslik = new DockPanel { Height = Ust, Background = System.Windows.Media.Brushes.Transparent, Children = { kapat, Yazi(p.Baslik, 12) } };
            baslik.MouseLeftButtonDown += (_, e) => { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); };
            liste.Children.Add(baslik);
            liste.Children.Add(d);
        }
        Content = liste;
        // Kaynak pencere kapanınca kutu da kapansın.
        _denetle.Tick += (_, _) => { if (_pencereler.Any(p => PencereDuzeni.Al(p.Tutamac) is null)) Close(); };
        if (sagda) _denetle.Start();
    }

    public bool Var(nint p) => _pencereler.Any(x => x.Tutamac == p);
    public bool Ayni(IReadOnlyList<AcikPencere> l) => _pencereler.SequenceEqual(l);

    private void Ac(AcikPencere p)
    {
        AcikPencereler.OneGetir(p.Tutamac);
        if (_yer.Sagda) Close();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var p = new WindowInteropHelper(this).Handle;
        Pencere.KatmanYap(p);
        Pencere.YuvarlakKose(p);
        var (o, a) = (_ekran.Olcek, _ekran.CalismaAlani);
        var (en, boy) = ((int)((En + 2 * Ara) * o), (int)((Math.Max(1, _pencereler.Count) * (Ust + Boy) + Ara) * o));
        if (_pencereler.Count == 0) boy = (int)(40 * o);
        var x = _yer.Sagda ? a.Sag - en - (int)(16 * o) : a.Sol + (int)(12 * o);
        var y = _yer.Sagda ? a.Alt - (int)(110 * o) - boy - _yer.Sira % 4 * (boy + 10) : a.Ust + Math.Max(8, (a.Yukseklik - boy) / 2);
        Pencere.EnUsteYerlestir(p, x, y, en, boy);
        Pencere.EnUsteYerlestir(p, x, y, en, boy);
        for (var i = 0; i < _pencereler.Count; i++)
        {
            if (Onizleme.Ac(p, _pencereler[i].Tutamac) is not { } g) continue;
            var ust = (int)((i * (Ust + Boy) + Ust) * o);
            g.Yerlestir(new Dikdortgen((int)(Ara * o), ust, (int)((Ara + En) * o), ust + (int)(Boy * o)));
            _onizlemeler.Add(g);
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _denetle.Stop();
        foreach (var g in _onizlemeler) g.Dispose();
        base.OnClosed(e);
    }
}
