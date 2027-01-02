using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Native;
using Tidebar.Render;
using Tidebar.App.Gorsel;

namespace Tidebar.App.Ada;

/// <summary>Aynı anda iki iş varsa adanın yanında kopup duran ikinci küçük hap. Ada büyüyünce geri çekilir.</summary>
internal sealed class AdaBalonu : KatmanPenceresi
{
    protected override string Parca => "ada";

    private const double UstBosluk = 8, IlkBoy = 34, EnGenis = 190, Ara = 8, Pay = 6;
    private readonly Baglam _baglam;
    /// <summary>Adanın kapalı boyuyla aynıdır.</summary>
    private double Yukseklik => AdaPenceresi.OlcuAl(_baglam.Ayarlar.Simdiki).HapBoyu;
    private readonly TextBlock _yazi = new() { Boy = 13, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly Yay _acik = new(0, sertlik: 240, sonum: 22, esik: 0.002);
    private readonly Yay _en = new(IlkBoy);
    /// <summary>Adayla arasındaki boyun: 1 kalın, 0 kopmuş.</summary>
    private readonly Yay _boyun = new(0, sertlik: 50, sonum: 14, esik: 0.01);
    private readonly Func<double, bool> _kare;
    private Action? _eylem;

    public AdaBalonu(Ekran ekran, Baglam baglam) : base(ekran, baglam.Gorunum)
    {
        _baglam = baglam;
        _kare = Kare;
        Title = Dil.C("Tidebar adası, ikinci iş");
        AutomationProperties.SetName(Govde, Dil.C("Süren ikinci iş"));
        Govde.ClipToBounds = true;
        Govde.Child = _yazi;
        Govde.MouseLeftButtonUp += (_, _) => _eylem?.Invoke();
        baglam.HapDegisti += Yenile;
        baglam.Ayarlar.Degisti += Tasi;
        baglam.Ayarlar.Degisti += Yenile;
        baglam.HapEniDegisti += Tasi;
        Yerles();
        Yenile();
    }

    protected override Dikdortgen Yer
    {
        get
        {
            var o = Ekran.Olcek;
            var (orta, ust) = AdaPenceresi.Konum(Ekran, _baglam.Ayarlar.Simdiki);
            var sol = orta + (int)((_baglam.HapEni / 2 - Yukseklik) * o);
            return new Dikdortgen(sol, ust, sol + (int)Math.Ceiling((EnGenis + Yukseklik + Ara + Pay) * o), ust + (int)Math.Ceiling((Yukseklik + UstBosluk + Pay) * o));
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _baglam.HapDegisti -= Yenile;
        _baglam.Ayarlar.Degisti -= Tasi;
        _baglam.Ayarlar.Degisti -= Yenile;
        _baglam.HapEniDegisti -= Tasi;
        base.OnClosed(e);
    }

    private void Yenile()
    {
        var i = _baglam.AdaSade && _baglam.Ayarlar.Simdiki.AdaBicimi == KutuBicimi.Serbest ? _baglam.IkinciHap : null;
        if (i is not null)
        {
            _yazi.Text = i.Yazi;
            _eylem = i.Eylem;
            Govde.Cursor = i.Eylem is null ? null : Cursors.Hand;
            _yazi.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            _en.Hedef = Math.Min(EnGenis, Math.Ceiling(_yazi.DesiredSize.Width / 6) * 6 + 28);
        }
        if (i is null) _boyun.Atla(0);
        else if (_acik.Hedef == 0) { _boyun.Atla(1); _boyun.Hedef = 0; }
        _acik.Hedef = i is null ? 0 : 1;
        if (AnimasyonMotoru.HareketAzalt) { _acik.Atla(_acik.Hedef); _en.Atla(_en.Hedef); _boyun.Atla(0); Yerles(); }
        else AnimasyonMotoru.Baslat(_kare, "ada");
    }

    private bool Kare(double saniye)
    {
        _acik.Ilerle(saniye);
        _en.Ilerle(saniye);
        _boyun.Ilerle(saniye);
        Yerles();
        return !(_acik.Durdu && _en.Durdu && _boyun.Durdu);
    }

    private void Yerles()
    {
        // Adanın sağ ucunun altından çıkar: önce yuvarlak bir damla, sonra yerine otururken hap olur.
        var a = Math.Max(0, _acik.Deger);
        var acik = a > 0.02;
        Govde.Visibility = acik ? Visibility.Visible : Visibility.Hidden;
        var boy = acik ? Yukseklik * Math.Min(1, 0.5 + a / 2) : 0;
        var en = acik ? Math.Max(boy, boy + (_en.Deger - boy) * Math.Min(1.05, a)) : 0;
        _yazi.Opacity = Math.Clamp(a * 2 - 1, 0, 1);
        var x = (Yukseklik + Ara) * Math.Min(1.1, a);
        // Damla uzaklaşınca incelen boyun, iyice incelince birden kopar.
        var aralik = x - Yukseklik;
        var kalin = acik && aralik > 0 ? Yukseklik * 0.7 * _boyun.Deger : 0;
        BagAyarla(kalin > 2.5 ? new Rect(Yukseklik - 8, UstBosluk + (Yukseklik - kalin) / 2, Math.Max(1, aralik + 14), kalin) : Rect.Empty);
        SekilAyarla(x, UstBosluk + (Yukseklik - boy) / 2, en, boy, boy / 2 * AdaPenceresi.OlcuAl(_baglam.Ayarlar.Simdiki).Kose / 100);
    }
}
