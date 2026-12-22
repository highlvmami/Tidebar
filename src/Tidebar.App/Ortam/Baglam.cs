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
    private readonly SortedDictionary<string, string> _hap = new(Comparer<string>.Create((a, b) => HapSirasi(a) != HapSirasi(b) ? HapSirasi(a) - HapSirasi(b) : string.CompareOrdinal(a, b)));
    private static int HapSirasi(string kimlik) => Array.IndexOf(HapOnceligi, kimlik) is >= 0 and var i ? i : HapOnceligi.Length;
    private static readonly string[] HapOnceligi = ["sayac", "baglanti", "indirme"];

    /// <summary>Modüllerin adaya eklediği sekmeler.</summary>
    public IReadOnlyList<AdaSekmesi> Sekmeler => _sekmeler;
    public event Action? SekmelerDegisti;
    public void SekmeEkle(AdaSekmesi s) { _sekmeler.Add(s); SekmelerDegisti?.Invoke(); }
    public void SekmeCikar(AdaSekmesi s) { if (_sekmeler.Remove(s)) SekmelerDegisti?.Invoke(); }

    /// <summary>Kapalı adada saatin yerine geçen yazı, örneğin kalan süre. Yoksa null.</summary>
    public string? HapYazisi => _hap.Count == 0 ? null : _hap.First().Value;

    /// <summary>Süren bir işin yazısını koyar veya null ile kaldırır. Birden çok iş varsa öncelikli olan görünür.</summary>
    public void HapYaz(string kimlik, string? yazi)
    {
        if (_hap.GetValueOrDefault(kimlik) == yazi) return;
        if (yazi is null) _hap.Remove(kimlik); else _hap[kimlik] = yazi;
        HapDegisti?.Invoke();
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
