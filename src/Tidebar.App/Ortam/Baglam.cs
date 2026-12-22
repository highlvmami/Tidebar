using System.Windows.Threading;
using Tidebar.App.Ada;
using Tidebar.App.YapayZeka;
using Tidebar.Core;
using Tidebar.Core.Ayar;
using Tidebar.Core.YapayZeka;
using Tidebar.Native;

namespace Tidebar.App.Ortam;

/// <summary>Modüllerin ortak kullandığı hizmetler.</summary>
public sealed class Baglam : IDisposable
{
    private readonly DispatcherTimer _tik;

    public Baglam(AyarDeposu ayarlar, BekciBaglantisi bekci, Action ayarlariAc)
    {
        Ayarlar = ayarlar;
        Bekci = bekci;
        AyarlariAc = ayarlariAc;
        Gorunum = new Gorunum(ayarlar);
        Izleyici = new OrtamIzleyici(() => Oyunlar.Liste(ayarlar.Simdiki.EkOyunlar));
        _tik = new DispatcherTimer(TimeSpan.FromSeconds(2), DispatcherPriority.Background, (_, _) => Izleyici.Tik(), Dispatcher.CurrentDispatcher);
    }

    public AyarDeposu Ayarlar { get; }
    public BekciBaglantisi Bekci { get; }
    public Action AyarlariAc { get; }
    public Gorunum Gorunum { get; }
    public OrtamIzleyici Izleyici { get; }
    public GeminiHizmeti Gemini { get; } = new(Yollar.Varsayilan.GeminiAnahtari, new IsGunlugu(Yollar.Varsayilan.YapayZekaGunlugu));

    /// <summary>Notlar ve takvim sekmeleri aynı notları kullanır.</summary>
    public Notlar Notlar => _notlar ??= new Notlar(Yollar.Varsayilan.Notlar);
    private Notlar? _notlar;

    /// <summary>Tidebar'ın başlat menüsünü açar veya kapatır. Modül kapalıysa null.</summary>
    public Action<Ekran>? BaslatMenusu { get; set; }

    /// <summary>Tidebar'ın hızlı ayarlarını açar veya kapatır. Modül kapalıysa null.</summary>
    public Action<Ekran>? HizliAyarlar { get; set; }

    private readonly List<AdaSekmesi> _sekmeler = [];
    private string? _hapYazisi;

    /// <summary>Modüllerin adaya eklediği sekmeler.</summary>
    public IReadOnlyList<AdaSekmesi> Sekmeler => _sekmeler;
    public event Action? SekmelerDegisti;
    public void SekmeEkle(AdaSekmesi s) { _sekmeler.Add(s); SekmelerDegisti?.Invoke(); }
    public void SekmeCikar(AdaSekmesi s) { if (_sekmeler.Remove(s)) SekmelerDegisti?.Invoke(); }

    /// <summary>Kapalı adada saatin yerine geçen yazı, örneğin kalan süre. Yoksa null.</summary>
    public string? HapYazisi
    {
        get => _hapYazisi;
        set { if (_hapYazisi == value) return; _hapYazisi = value; HapDegisti?.Invoke(); }
    }
    public event Action? HapDegisti;

    /// <summary>Çalışan pomodoro veya geri sayım varken güncelleme kurulmaz.</summary>
    public bool GeriSayimVar { get; set; }

    /// <summary>Adada gösterilecek kısa ileti. Ada kapalıysa kimse dinlemez.</summary>
    public event Action<AdaIletisi>? AdaIletisi;

    /// <returns>İleti gösterildiyse true.</returns>
    public bool AdadaGoster(string metin) => AdadaGoster(new AdaIletisi(metin));

    public bool AdadaGoster(AdaIletisi ileti)
    {
        AdaIletisi?.Invoke(ileti);
        return AdaIletisi is not null;
    }

    public void Dispose()
    {
        _tik.Stop();
        Gemini.Dispose();
        Izleyici.Dispose();
        Gorunum.Dispose();
    }
}
