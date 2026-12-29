using System.Windows.Interop;
using Tidebar.Core;
using Tidebar.Native;

namespace Tidebar.App.Ortam;

/// <summary>Ayardaki tuşlarla kayıtlı genel kısayol. Tuşlar değişince kendini yeniden kaydeder.</summary>
internal sealed class GenelKisayol : IDisposable
{
    private static readonly List<GenelKisayol> Hepsi = [];
    private static bool _durdu;
    private readonly Baglam _baglam;
    private readonly string _kimlik;
    private readonly int _sayi;
    private readonly Action _yap;
    private Kisayol _tuslar;
    private KisayolTusu? _kayit;

    public GenelKisayol(Baglam baglam, string kimlik, Action yap)
    {
        (_baglam, _kimlik, _yap) = (baglam, kimlik, yap);
        _sayi = 0x7B01 + Kisayol.Varsayilanlar.Keys.ToList().IndexOf(kimlik);
        _tuslar = Kisayol.Al(baglam.Ayarlar.Simdiki.Kisayollar, kimlik);
        Hepsi.Add(this);
        ComponentDispatcher.ThreadFilterMessage += Geldi;
        baglam.Ayarlar.Degisti += Yenile;
        if (!_durdu) Kaydet();
    }

    public static string Ad(string kimlik) => kimlik switch
    {
        "baslat" => Dil.C("Başlat menüsü"), "arama" => Dil.C("Arama ve komutlar"), "harfler" => Dil.C("Düğmelere harf koy"), "pencereler" => Dil.C("Canlı pencere seçici"), "hizli-not" => Dil.C("Hızlı not yaz"), "cember" => Dil.C("Çember menü"), _ => Dil.C("Panik tuşu"),
    };

    /// <summary>Yeni tuşlar seçilirken eski kısayollar çalışmasın.</summary>
    public static void Duraklat(bool dur)
    {
        if (_durdu == dur) return;
        _durdu = dur;
        foreach (var k in Hepsi) if (dur) k.Birak(); else k.Kaydet();
    }

    /// <summary>Bu tuşlar şu an başka bir uygulamada değilse true.</summary>
    public static bool Bos(Kisayol k)
    {
        using var t = KisayolTusu.Al(0x7AFF, k.Degistirici, k.Tus);
        return t is not null;
    }

    public void Dispose()
    {
        Hepsi.Remove(this);
        ComponentDispatcher.ThreadFilterMessage -= Geldi;
        _baglam.Ayarlar.Degisti -= Yenile;
        Birak();
    }

    private void Yenile()
    {
        var yeni = Kisayol.Al(_baglam.Ayarlar.Simdiki.Kisayollar, _kimlik);
        if (yeni == _tuslar) return;
        _tuslar = yeni;
        if (_durdu) return;
        // Yedekten dönünce iki kısayol yer değiştirebilir; önce hepsi bırakılır.
        foreach (var k in Hepsi) { k._tuslar = Kisayol.Al(_baglam.Ayarlar.Simdiki.Kisayollar, k._kimlik); k.Birak(); }
        foreach (var k in Hepsi) k.Kaydet();
    }

    private void Kaydet()
    {
        Birak();
        _kayit = KisayolTusu.Al(_sayi, _tuslar.Degistirici, _tuslar.Tus);
        if (_kayit is null) _baglam.AdadaGoster(Dil.B($"{_tuslar.Gorunen} başka bir uygulamada. {Ad(_kimlik)} için başka tuş seçebilirsin."));
    }

    private void Birak() { _kayit?.Dispose(); _kayit = null; }

    private void Geldi(ref MSG i, ref bool islendi)
    {
        if (i.message != KisayolTusu.Ileti || i.wParam != _sayi) return;
        islendi = true;
        _yap();
    }
}
