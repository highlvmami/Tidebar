using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using Tidebar.App.Ortam;
using Tidebar.App.Yan;
using Tidebar.Core;
using Tidebar.Core.Modul;
using Tidebar.Native;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Komut;

/// <summary>Uygulama, dosya ve komut araması. Başlat menüsünün arama kutusunda çalışır; menü kapalıysa kendi penceresi açılır.</summary>
internal sealed class AramaModulu(Baglam baglam) : IModul
{
    private readonly AramaMotoru _motor = new(baglam);
    private GenelKisayol? _kisayol;
    private AramaPenceresi? _pencere;
    private Func<IEnumerable<Komut>>? _kaynak;

    public void Baslat()
    {
        baglam.Arama = _motor;
        _kisayol = new GenelKisayol(baglam, "arama", AcKapat);
        baglam.KomutKaynaklari.Add(_kaynak = () =>
        [
            new("arama", Dil.C("Arama ve komutlar"), "\uE721", AcKapat, Aramada: true),
            new("komutlarim", Dil.C("Kendi komutların"), "\uE756", () => AracPenceresi.Goster(() => new KomutPenceresi(baglam)), Aramada: true),
            new("arama-unut", Dil.C("Arama sırasını sıfırla"), "\uE81C", () => { _motor.Unut(); baglam.AdadaGoster(Dil.C("Aramanın öğrendiği sıra silindi")); }, Aramada: true),
        ]);
    }

    public void Durdur()
    {
        baglam.Arama = null;
        _kisayol?.Dispose();
        _pencere?.Kapan();
        baglam.KomutKaynaklari.Remove(_kaynak!);
        _motor.Bosalt();
    }

    private void AcKapat()
    {
        if (_pencere is not null) { _pencere.Kapan(); return; }
        var (x, y) = Pencere.Imlec();
        var ekranlar = Ekran.Hepsi();
        var e = ekranlar.FirstOrDefault(e => x >= e.Alan.Sol && x < e.Alan.Sag && y >= e.Alan.Ust && y < e.Alan.Alt) ?? ekranlar.First(e => e.Ana);
        if (baglam.BaslatMenusu is { } baslat) { baslat(e); return; }
        baglam.Uygulamalar.Yenile();
        _pencere = new AramaPenceresi(e, baglam, _motor);
        _pencere.Closed += (_, _) => _pencere = null;
        _pencere.Show();
        _pencere.Activate();
        baglam.Gorunum.SesCal(SesTuru.Ac);
    }
}

/// <summary>Başlat menüsü kapalıyken açılan arama kutusu.</summary>
internal sealed class AramaPenceresi : KatmanPenceresi
{
    protected override string Parca => "menu";

    private const double En = 640, OnizlemeEni = 300, KutuBoy = 64, EnBoy = KutuBoy + 9 * SonucListesi.SatirBoy + 14;
    private readonly SonucListesi _sonuclar;
    private readonly TextBox _kutu;
    private bool _kapandi;

    public AramaPenceresi(Ekran ekran, Baglam baglam, AramaMotoru motor) : base(ekran, baglam.Gorunum)
    {
        Title = Dil.C("Tidebar arama");
        AutomationProperties.SetName(this, Dil.C("Arama ve komutlar"));
        _sonuclar = new SonucListesi(baglam, motor, Kapan, OnizlemeEni, dar: false) { Margin = new Thickness(8, 0, 0, 8), VerticalAlignment = VerticalAlignment.Top, MaxHeight = EnBoy - KutuBoy - 8 };
        _kutu = Kutu(Dil.C("Uygulama, dosya, komut veya işlem yaz"));
        (_kutu.FontSize, _kutu.Margin, _kutu.VerticalAlignment) = (18, new Thickness(12, 12, 6, 6), VerticalAlignment.Center);
        var ipucu = Ipuclu(_kutu, Dil.C("Uygulama, dosya, komut veya işlem yaz"));
        var mik = Simge("\uE720", Dil.C("Sesle yaz (Windows+H)"), () => { _kutu.Focus(); Kabuk.WindowsTusu('H'); }, 38);
        mik.Margin = new Thickness(0, 6, 12, 0);
        DockPanel.SetDock(mik, Dock.Right);
        var ust = new DockPanel { Height = KutuBoy, Width = En, HorizontalAlignment = HorizontalAlignment.Left, Children = { mik, ipucu } };
        Govde.Child = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { ust, _sonuclar } };
        Govde.ClipToBounds = true;
        _sonuclar.Degisti += Boyla;
        _kutu.TextChanged += (_, _) => _sonuclar.Ara(_kutu.Text);
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) Kapan();
            else if (!_sonuclar.Tus(e.Key)) return;
            e.Handled = true;
        };
        Deactivated += (_, _) => Kapan();
        Loaded += (_, _) => _kutu.Focus();
        _sonuclar.Ara("");
    }

    protected override bool Odaklanir => true;

    protected override Dikdortgen Yer
    {
        get
        {
            var (o, a) = (Ekran.Olcek, Ekran.CalismaAlani);
            // Önizleme sağa açılır; dar ekranda taşmasın.
            var sol = Math.Max(a.Sol, Math.Min((a.Sol + a.Sag) / 2 - (int)(En * o / 2), a.Sag - (int)((En + OnizlemeEni) * o)));
            var ust = a.Ust + a.Yukseklik / 5;
            return new Dikdortgen(sol, ust, sol + (int)((En + OnizlemeEni) * o), ust + (int)(EnBoy * o));
        }
    }

    public void Kapan()
    {
        if (_kapandi) return;
        _kapandi = true;
        Close();
    }

    private void Boyla()
    {
        var boy = Math.Min(EnBoy, KutuBoy + _sonuclar.Sayi * SonucListesi.SatirBoy + 10);
        var en = _sonuclar.OnizlemeVar ? En + OnizlemeEni : En;
        _sonuclar.Width = en - 16;
        SekilAyarla(0, 0, en, _sonuclar.OnizlemeVar ? Math.Max(boy, KutuBoy + 384) : boy, 22);
    }
}
