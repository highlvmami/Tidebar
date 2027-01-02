using System.Windows;
using System.Windows.Controls;
using Tidebar.App.Gorsel;
using Tidebar.App.Kutular;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Core.Ayar;
using Tidebar.Native;
using Tidebar.Render;

namespace Tidebar.App.Ada;

/// <summary>
/// Adanın köşe ve kenar biçimleri. Köşede saat duvara yaslanır, kapsüller ekranın içine dizilir; kenarda saat dikey
/// bir hap olur, şarkı üstüne, iş altına geçer ve kart yana açılır.
/// </summary>
internal sealed partial class AdaPenceresi
{
    private const double DikEn = 46, DikBoy = 74, DikKapsul = 54, KenarPayi = 8;
    private readonly TextBlock _dikSaat = new()
    {
        Boy = 17, FontWeight = FontWeights.SemiBold, TextAlignment = TextAlignment.Center, LineHeight = 21, LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
        TextWrapping = TextWrapping.Wrap, MaxWidth = DikEn - 4, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Visibility = Visibility.Collapsed, IsHitTestVisible = false,
    };
    private (KutuBicimi Bicim, double Dikey) _sonBicim;
    private KutuBicimi _birakilinca;
    private YapismaIzi? _iz;

    /// <summary>Sürüklenirken ada her zaman yataydır.</summary>
    private KutuBicimi Bicim => _suruklenen is null ? _baglam.Ayarlar.Simdiki.AdaBicimi : KutuBicimi.Serbest;
    private bool Kenarda => Kutu.Kenarli(Bicim);

    /// <summary>Yapışık adanın penceresi ve hapın pencere içindeki yeri, ekran ölçeğinden bağımsız.</summary>
    /// <param name="Yan">Hapın yaslandığı duvara uzaklığı.</param>
    /// <param name="Dikey">Üst köşede hapın üstü, alt köşede altı, kenarda ortası.</param>
    private readonly record struct Duzen(Dikdortgen Pencere, double En, double Boy, double Yan, double Dikey);

    private static Duzen Yapisik(Ekran e, Ayarlar a, KutuBicimi b, double orta)
    {
        var (o, c, sol, kenar) = (e.Olcek, e.CalismaAlani, Kutu.Solda(b), Kutu.Kenarli(b));
        var bosluk = KutuPenceresi.Bosluk(a);
        var (en, boy) = (Panel.Width + 2 * Pay + (kenar ? DikEn + ParcaArasi : 0), Panel.Height + UstBosluk + Pay);
        double dikey, ust;
        if (kenar)
        {
            // Şarkı ve iş kapsülleri de sığsın, yan panelin açıldığı yere girmesin.
            var (alan, grup) = (c.Yukseklik / o, DikBoy + 2 * (Ara + DikKapsul));
            var h = Math.Clamp(Kutu.PaneldenKac(orta * alan, grup, alan), Kutu.Ust, Math.Max(Kutu.Ust, alan - grup - Kutu.Ust)) + grup / 2;
            ust = Math.Clamp(h - boy / 2, 0, Math.Max(0, alan - boy));
            dikey = h - ust;
        }
        else if (Kutu.Altta(b)) (ust, dikey) = (c.Yukseklik / o - boy, boy - (sol ? bosluk.SolAlt : bosluk.SagAlt));
        else (ust, dikey) = (0, Kutu.Ust);
        var (w, s) = ((int)Math.Ceiling(en * o), c.Ust + (int)Math.Round(ust * o));
        var x = sol ? c.Sol : c.Sag - w;
        return new(new(x, s, x + w, s + (int)Math.Ceiling(boy * o)), en, boy, sol ? bosluk.Sol : bosluk.Sag, dikey);
    }

    private static Duzen Yapisik(Ekran e, Ayarlar a) => Yapisik(e, a, a.AdaBicimi, a.AdaDikey);

    /// <summary>Verilen boydaki gövdenin pencere içindeki yeri.</summary>
    private static Rect GovdeYeri(Duzen d, KutuBicimi b, double en, double boy) => new(
        Kutu.Solda(b) ? d.Yan : d.En - d.Yan - en,
        Kutu.Kenarli(b) ? Math.Clamp(d.Dikey - boy / 2, KenarPayi, Math.Max(KenarPayi, d.Boy - KenarPayi - boy)) : Kutu.Altta(b) ? d.Dikey - boy : d.Dikey, en, boy);

    private static Dikdortgen Piksel(Duzen d, Rect r, double o) =>
        new(d.Pencere.Sol + (int)Math.Round(r.X * o), d.Pencere.Ust + (int)Math.Round(r.Y * o), d.Pencere.Sol + (int)Math.Round(r.Right * o), d.Pencere.Ust + (int)Math.Round(r.Bottom * o));

    /// <summary>Kapalı adanın ekranda kapladığı yer, fiziksel piksel. Kenarda kapsüllerin yeri de sayılır.</summary>
    internal static Dikdortgen HapYeri(Ekran e, Ayarlar a, double hapEni, bool kapsullerle = false)
    {
        var boy = OlcuAl(a).HapBoyu;
        if (a.AdaBicimi == KutuBicimi.Serbest)
        {
            var (orta, ust) = Konum(e, a);
            var (yarim, u) = ((int)(hapEni / 2 * e.Olcek), ust + (int)(UstBosluk * e.Olcek));
            return new(orta - yarim, u, orta + yarim, u + (int)(boy * e.Olcek));
        }
        var d = Yapisik(e, a);
        var dik = Kutu.Kenarli(a.AdaBicimi);
        return Piksel(d, GovdeYeri(d, a.AdaBicimi, dik ? DikEn : hapEni, !dik ? boy : DikBoy + (kapsullerle ? 2 * (Ara + DikKapsul) : 0)), e.Olcek);
    }

    /// <summary>Açık kartın yeri; sekmeler <paramref name="sekme"/> kadar yer tutar ve kartın hapa uzak yanındadır.</summary>
    private (Rect Kart, double SekmeUst) KartYeri(Duzen d, KutuBicimi b, double en, double boy, double sekme)
    {
        if (Kutu.Kenarli(b))
        {
            var toplam = boy + sekme;
            var y = Math.Clamp(d.Dikey - toplam / 2, KenarPayi, Math.Max(KenarPayi, d.Boy - KenarPayi - toplam));
            var ic = d.Yan + DikEn + ParcaArasi;
            return (new(Kutu.Solda(b) ? ic : d.En - ic - en, y, en, boy), y + boy);
        }
        var x = Kutu.Solda(b) ? d.Yan : d.En - d.Yan - en;
        if (!Kutu.Altta(b)) return (new(x, d.Dikey + Hap.Height + ParcaArasi, en, boy), d.Dikey + Hap.Height + ParcaArasi + boy);
        var alt = d.Dikey - Hap.Height - ParcaArasi;
        return (new(x, alt - boy, en, boy), alt - boy - sekme - ParcaArasi);
    }

    private void DikSaatiYaz()
    {
        _dikSaat.Visibility = Kenarda ? Visibility.Visible : Visibility.Collapsed;
        if (!Kenarda) return;
        // Eski görünümde süren iş saatin yerine yazılır.
        var s = !_adacik && _baglam.HapYazisi is { } i ? i : null;
        _dikSaat.Text = s ?? DateTime.Now.ToString("HH\nmm");
        (_dikSaat.Boy, _dikSaat.LineHeight) = s is null ? (17, 21) : (11, 14);
    }

    /// <summary>Ayar değişince veya sürükleme başlayıp bitince ada yeni biçimine geçer.</summary>
    private void BicimeBak()
    {
        var yeni = (Bicim, _baglam.Ayarlar.Simdiki.AdaDikey);
        if (yeni == _sonBicim) return;
        _sonBicim = yeni;
        KapsulleriBicimle();
        DikSaatiYaz();
        Hedefle();
        Tasi();
        Yerles();
    }

    private void KapsulleriBicimle()
    {
        if (!_adacik) return;
        var dik = Kenarda;
        // Dikeyde şarkının yalnızca pikabı, işin simgesi ve altında kısa yazısı görünür.
        _sarki.Visibility = dik ? Visibility.Collapsed : Visibility.Visible;
        _dalga.MaxWidth = dik ? 0 : double.PositiveInfinity;
        _dalga.Margin = new Thickness(dik ? 0 : 8, 0, 0, 0);
        _pikapKutusu.Margin = new Thickness(0, 0, dik ? 0 : 8, 0);
        (_solEn, _isYazisi) = (0, "");
        SarkiyiYaz();
        IsiYaz();
    }

    /// <summary>Kenar ve köşedeyken kapsüllerin yeri: köşede saatin iç yanına, kenarda üstüne ve altına dizilir.</summary>
    private (Rect Sol, Rect Sag) KapsulYerleri(Rect hap, double sol, double sag)
    {
        if (Kenarda)
        {
            var (ust, alt) = (DikKapsul * Math.Max(0, _solAcik.Deger), DikKapsul * Math.Max(0, _sagAcik.Deger));
            var x = Kutu.Solda(Bicim) ? hap.X : hap.Right - DikEn;
            return (new(x, hap.Y - Ara - ust, DikEn, ust), new(x, hap.Bottom + Ara, DikEn, alt));
        }
        var ilk = sol + (sol > 0 ? Ara : 0);
        return Kutu.Solda(Bicim)
            ? (new(hap.Right + Ara, hap.Y, sol, hap.Height), new(hap.Right + Ara + ilk, hap.Y, sag, hap.Height))
            : (new(hap.X - Ara - sol, hap.Y, sol, hap.Height), new(hap.X - Ara - ilk - sag, hap.Y, sag, hap.Height));
    }

    private void IzGoster((int X, int Y) n)
    {
        var (c, o) = (Ekran.CalismaAlani, Ekran.Olcek);
        _birakilinca = Kutu.AdaSec((n.X - c.Sol) / o, (n.Y - c.Ust) / o, c.Genislik / o, c.Yukseklik / o);
        if (_birakilinca == KutuBicimi.Serbest) { _iz?.Hide(); return; }
        _iz ??= new YapismaIzi();
        var d = Yapisik(Ekran, _baglam.Ayarlar.Simdiki, _birakilinca, BirakmaOrtasi(n));
        var dik = Kutu.Kenarli(_birakilinca);
        _iz.Goster(Piksel(d, GovdeYeri(d, _birakilinca, dik ? DikEn : _hapEni, dik ? DikBoy : Hap.Height), o), (dik ? DikEn / 2 : Hap.Height / 2) * _olcu.Kose / 100);
    }

    private double BirakmaOrtasi((int X, int Y) n) => Math.Clamp((double)(n.Y - Ekran.CalismaAlani.Ust) / Ekran.CalismaAlani.Yukseklik, 0, 1);
}
