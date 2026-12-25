using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Core.Modul;
using Tidebar.Native;
using Tidebar.Render;

namespace Tidebar.App.Masaustu;

/// <summary>İmleç sağ alt köşeye yaklaşınca çıkan masaüstü düğmesi. Uzaktayken penceresi yoktur.</summary>
internal sealed class MasaustuDugmesiModulu(Baglam baglam) : IModul
{
    private const double Yakin = 110, Uzak = 150;
    private const int SolDugme = 1;
    // Yalnızca düğme açıkken: imleç dursa da tam ekrana geçilince kapanmalı.
    private readonly DispatcherTimer _tik = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(250) };
    private MasaustuDugmesi? _pencere;

    public void Baslat() { _tik.Tick += Yokla; ImlecNabzi.Kipirdadi += Bak; }

    public void Durdur()
    {
        _tik.Stop();
        _tik.Tick -= Yokla;
        ImlecNabzi.Kipirdadi -= Bak;
        _pencere?.Close();
    }

    private void Yokla(object? s, EventArgs e) => Bak(Pencere.Imlec());

    private void Bak((int X, int Y) n)
    {
        var (x, y) = n;
        if (_pencere is { } p)
        {
            var kal = baglam.Izleyici.TamEkran != p.Ekran.Tutamac && Uzaklik(p.Ekran, x, y) < Uzak;
            if (kal) p.Ac(); else p.Kapan();
            return;
        }
        // Dosya veya pencere sürüklerken araya girmesin.
        if (Native.Masaustu.TusBasili(SolDugme)) return;
        if (Ekran.Hepsi().FirstOrDefault(k => Uzaklik(k, x, y) < Yakin) is not { } ekran || ekran.Tutamac == baglam.Izleyici.TamEkran) return;
        _pencere = new MasaustuDugmesi(ekran, baglam);
        _pencere.Closed += (_, _) => { _pencere = null; _tik.Stop(); };
        _tik.Start();
        _pencere.Show();
        _pencere.Ac();
    }

    /// <summary>İmlecin sağ alt köşeye uzaklığı. Başka ekrandaysa sonsuz.</summary>
    private static double Uzaklik(Ekran e, int x, int y)
    {
        var a = e.Alan;
        if (x < a.Sol || x >= a.Sag || y < a.Ust || y >= a.Alt) return double.PositiveInfinity;
        return Math.Max(a.Sag - x, a.Alt - y) / e.Olcek;
    }
}

/// <summary>Köşeye oturan düğme. İmleci köşeye dayayıp tıklamak da çalışır.</summary>
internal sealed class MasaustuDugmesi : KatmanPenceresi
{
    private const double Boyut = 54, Tasma = 24, Pay = 10;
    private readonly Yay _acik = new(0, sertlik: 320, sonum: 28, esik: 0.004);
    private readonly Func<double, bool> _kare;
    private readonly DispatcherTimer _bak = new();
    private bool _kapandi, _bakiyor;
    private long _birakildi;

    public MasaustuDugmesi(Ekran ekran, Baglam baglam) : base(ekran, baglam.Gorunum)
    {
        _kare = Kare;
        Title = Dil.C("Tidebar masaüstü düğmesi");
        var ad = Dil.C("Masaüstünü göster, yeniden basınca pencereler geri gelir");
        var simge = new TextBlock { Text = "\uE7F4", FontSize = 20, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, Tasma, Tasma) };
        simge.SetResourceReference(StyleProperty, "Simge");
        // Gövde ekranın dışına taşar; simge görünen parçanın ortasında durur.
        var dugme = new Button { Content = simge, Style = (Style)FindResource("SimgeDugmesi"), Cursor = Cursors.Hand, Focusable = false, Width = double.NaN, Height = double.NaN, ToolTip = ad };
        AutomationProperties.SetName(dugme, ad);
        // Kısa basış masaüstünü açar. Basılı tutunca parmak kalkana kadar bakılır, sonra pencereler döner.
        _bak.Tick += (_, _) =>
        {
            var basili = Native.Masaustu.TusBasili(1);
            if (!_bakiyor)
            {
                _bak.Stop();
                if (!basili) return;
                _bakiyor = true;
                baglam.KomutCalistir("masaustu");
                _bak.Interval = TimeSpan.FromMilliseconds(40);
                _bak.Start();
            }
            else if (!basili) { _bak.Stop(); _bakiyor = false; _birakildi = Environment.TickCount64; baglam.KomutCalistir("masaustu"); }
        };
        dugme.PreviewMouseLeftButtonDown += (_, _) => { if (_bakiyor) return; _bak.Interval = TimeSpan.FromMilliseconds(350); _bak.Start(); };
        dugme.Click += (_, _) =>
        {
            // Basılı tutmanın sonundaki tıklama ikinci kez çalışmasın.
            if (_bakiyor || Environment.TickCount64 - _birakildi < 300) return;
            _bak.Stop();
            baglam.KomutCalistir("masaustu");
        };
        Govde.Child = dugme;
        Yerles();
    }

    protected override string Parca => "dock";
    private protected override (double, double, double) Derinlik => KucukDerinlik;

    protected override Dikdortgen Yer
    {
        get
        {
            // Görev çubuğu görünüyorsa düğme onun üstünde durur.
            var (c, b) = (Ekran.CalismaAlani, (int)Math.Ceiling((Boyut + Pay) * Ekran.Olcek));
            return new Dikdortgen(c.Sag - b, c.Alt - b, c.Sag, c.Alt);
        }
    }

    protected override void OnClosed(EventArgs e) { _kapandi = true; base.OnClosed(e); }

    public void Ac() => Git(1);
    public void Kapan() => Git(0);

    private void Git(double hedef)
    {
        if (_acik.Hedef == hedef) return;
        _acik.Hedef = hedef;
        if (!AnimasyonMotoru.HareketAzalt) { AnimasyonMotoru.Baslat(_kare, "masaustu-dugmesi"); return; }
        _acik.Atla(hedef);
        Yerles();
        if (hedef == 0) Close();
    }

    private bool Kare(double saniye)
    {
        if (_kapandi) return false;
        _acik.Ilerle(saniye);
        Yerles();
        if (_acik.Durdu && _acik.Hedef == 0) Dispatcher.InvokeAsync(() => { if (!_kapandi && _acik is { Durdu: true, Hedef: 0 }) Close(); });
        return !_acik.Durdu;
    }

    private void Yerles()
    {
        var a = Math.Clamp(_acik.Deger, 0, 1.08);
        Govde.Opacity = Math.Clamp(a * 1.6, 0, 1);
        var kayma = Pay + Boyut * (1 - a);
        SekilAyarla(kayma, kayma, Boyut + Tasma, Boyut + Tasma, 22);
    }
}
