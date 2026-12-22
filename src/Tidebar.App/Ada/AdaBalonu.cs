using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Native;
using Tidebar.Render;

namespace Tidebar.App.Ada;

/// <summary>Aynı anda iki iş varsa adanın yanında kopup duran ikinci küçük hap. Ada büyüyünce geri çekilir.</summary>
internal sealed class AdaBalonu : KatmanPenceresi
{
    private const double UstBosluk = 8, Yukseklik = 34, EnGenis = 190, AdaYarisi = 66, Ara = 8, Pay = 6;
    private readonly Baglam _baglam;
    private readonly TextBlock _yazi = new() { FontSize = 13, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly Yay _acik = new(0, sertlik: 240, sonum: 22, esik: 0.002);
    private readonly Yay _en = new(Yukseklik);
    private readonly Func<double, bool> _kare;
    private Action? _eylem;

    public AdaBalonu(Ekran ekran, Baglam baglam) : base(ekran, baglam.Gorunum)
    {
        _baglam = baglam;
        _kare = Kare;
        Title = "Tidebar adası, ikinci iş";
        AutomationProperties.SetName(Govde, "Süren ikinci iş");
        Govde.ClipToBounds = true;
        Govde.Child = _yazi;
        Govde.MouseLeftButtonUp += (_, _) => _eylem?.Invoke();
        baglam.HapDegisti += Yenile;
        baglam.Ayarlar.Degisti += Tasi;
        Yerles();
        Yenile();
    }

    protected override Dikdortgen Yer
    {
        get
        {
            var o = Ekran.Olcek;
            var (orta, ust) = AdaPenceresi.Konum(Ekran, _baglam.Ayarlar.Simdiki);
            var sol = orta + (int)((AdaYarisi - Yukseklik) * o);
            return new Dikdortgen(sol, ust, sol + (int)Math.Ceiling((EnGenis + Yukseklik + Ara + Pay) * o), ust + (int)Math.Ceiling((Yukseklik + UstBosluk + Pay) * o));
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _baglam.HapDegisti -= Yenile;
        _baglam.Ayarlar.Degisti -= Tasi;
        base.OnClosed(e);
    }

    private void Yenile()
    {
        var i = _baglam.AdaSade ? _baglam.IkinciHap : null;
        if (i is not null)
        {
            _yazi.Text = i.Yazi;
            _eylem = i.Eylem;
            Govde.Cursor = i.Eylem is null ? null : Cursors.Hand;
            _yazi.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            _en.Hedef = Math.Min(EnGenis, Math.Ceiling(_yazi.DesiredSize.Width / 6) * 6 + 28);
        }
        _acik.Hedef = i is null ? 0 : 1;
        if (AnimasyonMotoru.HareketAzalt) { _acik.Atla(_acik.Hedef); _en.Atla(_en.Hedef); Yerles(); }
        else AnimasyonMotoru.Baslat(_kare, "ada");
    }

    private bool Kare(double saniye)
    {
        _acik.Ilerle(saniye);
        _en.Ilerle(saniye);
        Yerles();
        return !(_acik.Durdu && _en.Durdu);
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
        SekilAyarla((Yukseklik + Ara) * Math.Min(1.1, a), UstBosluk + (Yukseklik - boy) / 2, en, boy, boy / 2);
    }
}
