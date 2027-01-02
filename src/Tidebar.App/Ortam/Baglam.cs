using System.Windows.Threading;
using Tidebar.App.Ada;
using Tidebar.App.YapayZeka;
using Tidebar.Core;
using Tidebar.Core.Ayar;
using Tidebar.Core.YapayZeka;
using Tidebar.Native;

namespace Tidebar.App.Ortam;

/// <summary>Adada süren iş. Eylem verilirse tıklanabilir.</summary>
public sealed record HapIsi(string Kimlik, string Yazi, Action? Eylem);

/// <summary>Adadan geçmiş ileti.</summary>
/// <param name="Kacti">Bilgisayarın başında değilken veya tam ekran bir uygulama varken geldi ve henüz görülmedi.</param>
public sealed record GecenIleti(AdaIletisi Ileti, DateTime An, bool Kacti);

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
        Gorunum.Bayrak = Bayrak;
        BayrakDegisti += Gorunum.BayraklarDegisti;
        Izleyici = new OrtamIzleyici(() => Oyunlar.Liste(ayarlar.Simdiki.EkOyunlar));
        Izleyici.Tiklandi += Gorunum.OrtamBildir;
        KomutKaynaklari.Add(() => Komut.TemelKomutlar.Liste(this));
        KomutKaynaklari.Add(() => Komut.OzelKomutlar.Liste(this));
        Tema = new Gorsel.TemaHizmeti(this);
        _tik = new DispatcherTimer(TimeSpan.FromSeconds(2), DispatcherPriority.Background, (_, _) => Izleyici.Tik(), Dispatcher.CurrentDispatcher);
    }

    public AyarDeposu Ayarlar { get; }
    public BekciBaglantisi Bekci { get; }
    public Action AyarlariAc { get; }
    public Gorunum Gorunum { get; }
    internal Gorsel.TemaHizmeti Tema { get; }
    public OrtamIzleyici Izleyici { get; }
    public GeminiHizmeti Gemini { get; } = new(Yollar.Varsayilan.GeminiAnahtari, new IsGunlugu(Yollar.Varsayilan.YapayZekaGunlugu));

    /// <summary>Notlar ve takvim sekmeleri aynı notları kullanır.</summary>
    public Notlar Notlar => _notlar ??= new Notlar(Yollar.Varsayilan.Notlar);
    private Notlar? _notlar;

    /// <summary>Bağlanan takvim. Modül kapalıysa null.</summary>
    internal Moduller.TakvimHizmeti? Takvim { get; set; }

    /// <summary>Komut satırı aracını eşleştirip yerel API'yi açar.</summary>
    public Action? KomutuEslestir { get; set; }

    /// <summary>Ada imlece eğilsin ve ara sıra nefes alsın mı.</summary>
    public bool AdaCanli { get; private set; }
    public event Action? AdaCanliDegisti;
    public void AdaCanliYaz(bool acik)
    {
        AdaCanli = acik;
        AdaCanliDegisti?.Invoke();
    }

    /// <summary>Yan panellerde kullanıcının girdikleri.</summary>
    public Depo<YanVeri> Yan => _yan ??= new Depo<YanVeri>(Yollar.Varsayilan.YanVeri);
    private Depo<YanVeri>? _yan;

    public Depo<DefterVerisi> Defter => _defter ??= new Depo<DefterVerisi>(Yollar.Varsayilan.NotDefteri);
    private Depo<DefterVerisi>? _defter;

    /// <summary>Notlar ve görevler dışarıdan değişti: eşitleme veya GitHub. Açık pencereler yenilensin.</summary>
    public event Action? VerilerYenilendi;
    public void VerilerYenilendiBildir() => VerilerYenilendi?.Invoke();

    /// <summary>İki bilgisayar arası eşitleme. Modül kapalıysa null.</summary>
    internal Tidebar.App.Moduller.EsitlemeModulu? Esitleme { get; set; }

    /// <summary>Ekran süresi kayıtları. Yalnızca bu bilgisayarda durur.</summary>
    public Depo<SureVerisi> Sure => _sure ??= new Depo<SureVerisi>(Yollar.Varsayilan.EkranSuresi);
    private Depo<SureVerisi>? _sure;
    public Depo<OdakVerisi> Odak => _odak ??= new Depo<OdakVerisi>(Yollar.Varsayilan.OdakKaydi);
    private Depo<OdakVerisi>? _odak;

    /// <summary>Rozetler, rekorlar ve izin verilen eklentiler.</summary>
    public Depo<EglenceVerisi> EglenceDeposu => _eglence ??= new Depo<EglenceVerisi>(Yollar.Varsayilan.Eglence);
    private Depo<EglenceVerisi>? _eglence;

    /// <summary>Adanın yüzü.</summary>
    public Ruh Ruh { get; private set; }
    public event Action? RuhDegisti;
    public void RuhYaz(Ruh r) { if (Ruh == r) return; Ruh = r; RuhDegisti?.Invoke(); }

    /// <summary>Küsen ada kaç sekmeyi daha nazlanarak açacak.</summary>
    public int KusmeKalan { get; set; }
    public event Action? AdaAcildi;
    public void AdaAcildiBildir() => AdaAcildi?.Invoke();

    public EkranArac.EkranAraclari EkranAraclari => _ekranAraclari ??= new EkranArac.EkranAraclari(this);
    private EkranArac.EkranAraclari? _ekranAraclari;

    /// <summary>Komut paletinde, köşelerde ve kurallarda kullanılan komutlar. Modüller açılınca kendi komutlarını ekler.</summary>
    internal List<Func<IEnumerable<Komut.Komut>>> KomutKaynaklari { get; } = [];
    internal IEnumerable<Komut.Komut> Komutlar => KomutKaynaklari.ToList().SelectMany(k => k());
    public bool KomutCalistir(string kimlik)
    {
        if (Komutlar.FirstOrDefault(k => k.Kimlik == kimlik) is not { } k) return Komut.OzelKomutlar.Calistir(this, kimlik);
        k.Yap();
        return true;
    }

    /// <summary>Başlat menüsü ve arama aynı uygulama listesini kullanır.</summary>
    internal BaslatMenusu.UygulamaDeposu Uygulamalar => _uygulamalar ??= new BaslatMenusu.UygulamaDeposu();
    private BaslatMenusu.UygulamaDeposu? _uygulamalar;

    public bool Kapaniyor { get; set; }
    public Core.Modul.ModulYoneticisi? Moduller { get; set; }

    /// <summary>Yan paneli verilen sekmede açar. Modül kapalıysa null.</summary>
    public Action<string?>? SolPanel { get; set; }
    public Action<string?>? SagPanel { get; set; }
    /// <summary>Yan panel sekmesini, hangi paneldeyse orada açar.</summary>
    /// <param name="bolum">Sekmenin içinde açılacak bölüm.</param>
    public void PanelSekmesiAc(string sekme, string? bolum = null)
    {
        _bolum = (sekme, bolum);
        Paneli(sekme)?.Invoke(sekme);
    }
    /// <summary>Sekmenin durduğu yan panel. O panel kapalıysa null.</summary>
    internal Action<string?>? Paneli(string sekme) => Yerlesim.Paneller(Ayarlar.Simdiki).Sol.Contains(sekme) ? SolPanel : SagPanel;

    /// <summary>Notlar yan panelde mi. Panel veya sekmesi kapalıysa notlar adada durur.</summary>
    public bool NotlarPanelde => Bayrak("sag-not") && Paneli("sag-not") is not null;

    private (string Sekme, string? Bolum) _bolum;
    /// <summary>Verilen sekme için istenen bölümü bir kez verir.</summary>
    public string? BolumAl(string sekme)
    {
        if (_bolum.Sekme != sekme) return null;
        var b = _bolum.Bolum;
        _bolum = default;
        return b;
    }

    /// <summary>Gemini ile süren konuşma. Diske yazılmaz.</summary>
    public List<(bool Ben, string Metin)> Konusma { get; } = [];
    /// <summary>Yapay zekâ panelini sohbet sayfasında açar. Modül kapalıysa null.</summary>
    public Action? SohbetAc { get; set; }

    /// <summary>Ayar penceresini verilen bölümde açar.</summary>
    public Action<string> AyarBolumuAc { get; set; } = _ => { };

    /// <summary>Masaüstüne kutu ekler. Modül kapalıysa null.</summary>
    public Action<string, WidgetBoyu>? WidgetEkle { get; set; }
    public Action? YapiskanEkle { get; set; }
    /// <summary>Metni yeni yapışkan not yapar.</summary>
    public Func<string, bool>? YapiskanMetin { get; set; }
    public Action<YapiskanNot>? YapiskanGoster { get; set; }

    /// <summary>Rozet ve sayaçlar için küçük olay adı: pomodoro, aliskanlik, oyun gibi.</summary>
    public event Action<string>? Olay;
    public void OlayBildir(string ad) => Olay?.Invoke(ad);

    private readonly HashSet<string> _bayraklar = [];
    /// <summary>Basit aç/kapat seçenekleri. Kimliği modülün kimliğidir.</summary>
    public bool Bayrak(string kimlik) => _bayraklar.Contains(kimlik);
    public event Action? BayrakDegisti;
    public void BayrakYaz(string kimlik, bool acik)
    {
        if (acik ? _bayraklar.Add(kimlik) : _bayraklar.Remove(kimlik)) BayrakDegisti?.Invoke();
    }

    /// <summary>İş yokken ada noktaya küçülsün mü.</summary>
    public bool AdaNokta { get; private set; }
    public void AdaNoktaYaz(bool acik)
    {
        AdaNokta = acik;
        AdaCanliDegisti?.Invoke();
    }

    /// <summary>Uygulama, dosya ve komut araması. Modül kapalıysa null.</summary>
    internal Komut.AramaMotoru? Arama { get; set; }

    /// <summary>Tidebar'ın başlat menüsünü açar veya kapatır. Modül kapalıysa null.</summary>
    public Action<Ekran>? BaslatMenusu { get; set; }

    /// <summary>Tidebar'ın hızlı ayarlarını açar veya kapatır. Modül kapalıysa null.</summary>
    public Action<Ekran>? HizliAyarlar { get; set; }

    private readonly List<AdaSekmesi> _sekmeler = [];
    // Birden çok iş sürüyorsa bu sıradaki ilk iş adanın kendisinde görünür.
    private static readonly string[] HapOnceligi = ["sayac", "sayac-ad", "baglanti", "kopya", "indirme", "github"];
    private readonly List<HapIsi> _hap = [];
    private bool _adaSade = true;

    /// <summary>Modüllerin adaya eklediği sekmeler.</summary>
    public IReadOnlyList<AdaSekmesi> Sekmeler => _sekmeler;
    public event Action? SekmelerDegisti;
    public void SekmeEkle(AdaSekmesi s) { _sekmeler.Add(s); SekmelerDegisti?.Invoke(); }
    /// <summary>Sekmelerin sırası veya gizliliği değişti, ada yeniden kurulsun.</summary>
    public void SekmeleriYenile() => SekmelerDegisti?.Invoke();
    public void SekmeCikar(AdaSekmesi s) { if (_sekmeler.Remove(s)) SekmelerDegisti?.Invoke(); }

    /// <summary>Kapalı adada saatin yerine geçen yazı, örneğin kalan süre. Yoksa null.</summary>
    public string? HapYazisi => BirinciHap?.Yazi;

    /// <summary>Süren işlerin en önemlisi, adada nerede durduğundan bağımsız.</summary>
    public HapIsi? SurenIs => _hap.FirstOrDefault(i => i.Kimlik != "mikrofon");

    /// <summary>Tıklanabilen iş hep ikinci hapta durur, çünkü adanın kendisi üstüne gelince büyür.</summary>
    public HapIsi? IkinciHap => AdaIsleri.FirstOrDefault(i => i.Eylem is not null) ?? AdaIsleri.FirstOrDefault(i => i != BirinciHap && i != YandakiHap);
    /// <summary>Adanın kendisinde, ilk işin yanında duran ikinci iş.</summary>
    public HapIsi? YandakiHap => !Bayrak("ada-ikili") || BirinciHap is not { } b ? null : AdaIsleri.FirstOrDefault(i => i.Eylem is null && i != b);
    /// <summary>Adanın kendisinde duran ilk iş.</summary>
    public HapIsi? BirinciHap => AdaIsleri.FirstOrDefault(i => i.Eylem is null);

    /// <summary>Ada boştaki boyunda mı. Büyükken veya ileti gösterirken ikinci hapın yeri yoktur.</summary>
    public bool AdaSade
    {
        get => _adaSade;
        set { if (_adaSade == value) return; _adaSade = value; HapDegisti?.Invoke(); }
    }

    /// <summary>Ada kartı açık mı. Altında duranlar o sırada geri çekilir.</summary>
    public bool AdaAcik
    {
        get => _adaAcik;
        set { if (_adaAcik == value) return; _adaAcik = value; AdaAcikDegisti?.Invoke(); }
    }
    private bool _adaAcik;
    public event Action? AdaAcikDegisti;
    public event Action? AdaKapanmali;
    public void AdayiKapat() => AdaKapanmali?.Invoke();

    /// <summary>Müzik küçük oynatıcıda sabit mi; öyleyse ada şarkıyı bir daha yazmaz.</summary>
    public bool MuzikSabit { get; set; }

    /// <summary>Ekranda yüzen küçük kutular.</summary>
    internal Kutular.KutuMasasi KutuMasa => _kutuMasa ??= new(this);
    private Kutular.KutuMasasi? _kutuMasa;

    /// <summary>Çalışan sayaçlar. Sayaç modülü kapalıysa null.</summary>
    internal Sekmeler.SayacHizmeti? SayacHizmeti { get => _sayacHizmeti; set { _sayacHizmeti = value; SayacHizmetiDegisti?.Invoke(); } }
    private Sekmeler.SayacHizmeti? _sayacHizmeti;
    public event Action? SayacHizmetiDegisti;

    /// <summary>Yapay zekâ araçlarının kalan limitleri. Panel modülü kapalıysa null.</summary>
    internal YapayZeka.PanelModeli? YapayZeka { get => _yapayZeka; set { _yapayZeka = value; YapayZekaDegisti?.Invoke(); } }
    private YapayZeka.PanelModeli? _yapayZeka;
    public event Action? YapayZekaDegisti;
    public Action<Native.Ekran>? YapayZekaAc { get; set; }

    /// <summary>Çalan müziği küçük oynatıcıda sabitler veya sabitlemeyi kaldırır.</summary>
    public void MuzikSabitle() => KutuCevir("muzik-sabit");

    /// <summary>Bir kutuyu ekrana sabitler veya kaldırır. Kutu adanın altında kalmasın diye ada kapanır.</summary>
    public void KutuCevir(string modul)
    {
        if (!ModulCevir(modul)) return;
        AdayiKapat();
        // Not seçilmediyse ilki küçülür; hangisi olduğu kutunun menüsünden değişir.
        if (modul == "kutu-not" && Ayarlar.Simdiki.KutuNotu is null && Yan.Veri.YapiskanNotlar.FirstOrDefault() is { } n) Ayarlar.Degistir(a => a.KutuNotu = n.Kimlik);
        System.Windows.Application.Current.Dispatcher.InvokeAsync(() => { if (!KutuMasa.Gorunen(modul)) AdadaGoster(Dil.C("Açıldı. Gösterecek bir şey olunca ekranda belirir.")); }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
    }

    /// <summary>Küçük kutuda duran iş adada bir daha yazılmaz.</summary>
    private bool Kutuda(HapIsi i) => i.Kimlik is "sayac" or "sayac-ad" ? ModulAcik("kutu-sayac") : i.Kimlik is "indirme" or "kopya" && ModulAcik("kutu-indirme");
    private IEnumerable<HapIsi> AdaIsleri => _hap.Where(i => !Kutuda(i));
    /// <summary>Süren işin yazısı, nerede gösterildiğinden bağımsız.</summary>
    public string? HapAl(string kimlik) => _hap.Find(i => i.Kimlik == kimlik)?.Yazi;

    /// <returns>Modül açıldıysa true.</returns>
    public bool ModulCevir(string kimlik)
    {
        if (Moduller is not { } m || m.Tanimlar.FirstOrDefault(t => t.Kimlik == kimlik) is not { } t) return false;
        var ac = !m.AcikMi(t);
        m.AcKapat(t, ac);
        HapDegisti?.Invoke();
        return ac;
    }

    /// <summary>Süren bir işin yazısını koyar veya null ile kaldırır.</summary>
    public void HapYaz(string kimlik, string? yazi, Action? eylem = null)
    {
        var n = _hap.FindIndex(i => i.Kimlik == kimlik);
        if ((n < 0 ? null : _hap[n].Yazi) == yazi) return;
        if (n >= 0) _hap.RemoveAt(n);
        if (yazi is not null)
        {
            var sira = Sira(kimlik);
            var yer = _hap.FindIndex(i => Sira(i.Kimlik) > sira);
            _hap.Insert(yer < 0 ? _hap.Count : yer, new HapIsi(kimlik, yazi, eylem));
        }
        HapDegisti?.Invoke();
        static int Sira(string k) => Array.IndexOf(HapOnceligi, k) is >= 0 and var i ? i : HapOnceligi.Length;
    }
    public event Action? HapDegisti;

    /// <summary>Adanın kenarındaki pil çizgisi. Oran null ise çizilmez.</summary>
    public (double? Oran, bool Sarjda) Pil { get; private set; }
    public event Action? PilDegisti;
    public void PilYaz(double? oran, bool sarjda) { Pil = (oran, sarjda); PilDegisti?.Invoke(); }

    /// <summary>Çalan müziğin o anki yüksekliği ve rengi. Müzik yoksa null.</summary>
    public event Action<double?, System.Windows.Media.Brush?>? Dalga;
    /// <summary>Çalan şarkının kapağı. Oynatıcı vermiyorsa null.</summary>
    public System.Windows.Media.ImageSource? CalanKapak { get; set; }
    public string CalanAd { get; set; } = "";
    public void DalgaYaz(double? tepe, System.Windows.Media.Brush? renk) => Dalga?.Invoke(tepe, renk);

    /// <summary>Kapalı adanın genişliği. Saatin yanına bilgi eklenince büyür, ikinci hap ona göre yer değiştirir.</summary>
    public double HapEni { get; private set; } = 132;
    public event Action? HapEniDegisti;
    public void HapEniYaz(double en) { if (Math.Abs(HapEni - en) < 0.5) return; HapEni = en; HapEniDegisti?.Invoke(); }

    /// <summary>Süren dersin geçen kısmı, adanın altındaki ince çizgi. Ders yoksa null.</summary>
    public double? Cizgi => _odakCizgisi ?? _dersCizgisi;
    private double? _odakCizgisi, _dersCizgisi;
    /// <summary>Odak süresinde aynı çizgi kalan süreyi gösterir, dersin çizgisi bekler.</summary>
    public double? OdakCizgisi { set { if (_odakCizgisi == value) return; _odakCizgisi = value; CizgiDegisti?.Invoke(); } }
    public event Action? CizgiDegisti;
    public void CizgiYaz(double? oran) { if (_dersCizgisi == oran) return; _dersCizgisi = oran; CizgiDegisti?.Invoke(); }

    /// <summary>Adayı istenen sekmede açar.</summary>
    /// <summary>Süren indirme sayısı. İndirme takibi kapalıysa sıfırdır.</summary>
    public int IndirmeSayisi { get; set; }

    /// <summary>Dosyaları telefonun indirebileceği listeye koyar. Modül kapalıysa null.</summary>
    public Action<IEnumerable<string>>? TelefonaYolla { get; set; }
    /// <summary>Dosyaları rafa koyar, asıllarını oynatmaz. Modül kapalıysa null.</summary>
    public Action<IEnumerable<string>>? RafaKoy { get; set; }

    public event Action<string>? SekmeIstendi;
    /// <param name="bolum">Sekmenin içinde açılacak bölüm.</param>
    public void SekmeIste(string kimlik, string? bolum = null)
    {
        // Köşelerde, kurallarda ve dock'ta birleşen sekmelerin eski adları kalmış olabilir.
        if (kimlik == "notlar" && NotlarPanelde) { PanelSekmesiAc("sag-not", bolum); return; }
        if (kimlik is "ses" or "pil") { HizliAyarlar?.Invoke(Ekran.Hepsi().First(e => e.Ana)); return; }
        if (kimlik == "dunya") (kimlik, bolum) = ("saat", "dunya");
        _bolum = (kimlik, bolum);
        SekmeIstendi?.Invoke(kimlik);
    }

    private const int EnCokIleti = 30;
    private readonly List<GecenIleti> _iletiler = [];
    /// <summary>Son iletiler, eskiden yeniye. Diske yazılmaz.</summary>
    public IReadOnlyList<GecenIleti> Iletiler => _iletiler;
    public event Action? IletilerDegisti;
    public void IletileriTemizle() { _iletiler.Clear(); IletilerDegisti?.Invoke(); }
    public void IletileriGordu() { for (var i = 0; i < _iletiler.Count; i++) _iletiler[i] = _iletiler[i] with { Kacti = false }; IletilerDegisti?.Invoke(); }

    // Düzey göstergeleri ve kopyalanan metinden çıkan öneriler tutulmaz; öneride kullanıcının metni yazar.
    private void IletiyiTut(AdaIletisi i)
    {
        if (i.Oran is not null || i.Eylem is not null && !i.Kalici) return;
        if (_iletiler.Count >= EnCokIleti) _iletiler.RemoveAt(0);
        _iletiler.Add(new GecenIleti(i, DateTime.Now, Izleyici.TamEkran != 0 || KullanimDurumu.Bosta > TimeSpan.FromMinutes(1)));
        IletilerDegisti?.Invoke();
    }

    /// <summary>Çalışan pomodoro veya geri sayım varken güncelleme kurulmaz.</summary>
    public bool GeriSayimVar { get; set; }
    public Core.Modul.ModulOlcer? Olcer { get; set; }
    public bool BekciVar => Bekci.KisayolVar;
    public bool ModulAcik(string kimlik) => Moduller is { } m && m.Tanimlar.FirstOrDefault(t => t.Kimlik == kimlik) is { } t && m.AcikMi(t);

    public void HafifModCevir()
    {
        Ayarlar.Degistir(a => { if (HafifMod.Acik(a)) HafifMod.Kapat(a); else HafifMod.Ac(a, ModulAcik); });
        AdadaGoster(HafifMod.Acik(Ayarlar.Simdiki) ? Dil.C("Hafif mod açık, süsler durdu") : Dil.C("Hafif mod kapandı, süsler geri geldi"));
    }

    /// <summary>Pomodoronun odak bölümü şu an çalışıyor mu.</summary>
    public bool OdakVar { get; private set; }
    /// <summary>Odak başladı veya bitti. Bittiyse süre dolduğu için mi (true) yoksa durdurulduğu için mi.</summary>
    public event Action<bool>? OdakDegisti;
    public void OdakYaz(bool var, bool tamam = false)
    {
        if (OdakVar == var) return;
        OdakVar = var;
        OdakDegisti?.Invoke(tamam);
    }

    /// <summary>Süren odak bölümünün geçen kısmı, 0-1. Sayaç kapalıysa null.</summary>
    public Func<double>? OdakOrani { get; set; }

    /// <summary>Kaydedilmiş pencere çiftini açar. Modül kapalıysa null.</summary>
    public Action<PencereCifti>? CiftAc { get; set; }

    /// <summary>Açık sanal masaüstüne verilen renk.</summary>
    public string? MasaustuRengi { get; private set; }
    public event Action? MasaustuRengiDegisti;
    public void MasaustuRengiYaz(string? r) { if (MasaustuRengi == r) return; MasaustuRengi = r; MasaustuRengiDegisti?.Invoke(); }

    /// <summary>Çalan şarkının kapağından çıkan renk. Müzik durunca veya kapak yoksa null.</summary>
    public string? SarkiRengi { get; private set; }
    public event Action? SarkiRengiDegisti;
    public void SarkiRengiYaz(string? r) { if (SarkiRengi == r) return; SarkiRengi = r; SarkiRengiDegisti?.Invoke(); }

    /// <summary>Dock menüsüne pencere seçenekleri ekler. Modül kapalıysa null.</summary>
    public Action<System.Windows.Controls.ItemsControl, IReadOnlyList<Native.AcikPencere>>? PencereMenusu { get; set; }

    /// <summary>Sayacı başlatır veya duraklatır. Modül kapalıysa null.</summary>
    public Action? SayacCevir { get; set; }

    /// <summary>Adada gösterilecek kısa ileti. Ada kapalıysa kimse dinlemez.</summary>
    public event Action<AdaIletisi>? AdaIletisi;

    /// <returns>İleti gösterildiyse true.</returns>
    public bool AdadaGoster(string metin) => AdadaGoster(new AdaIletisi(metin));

    public bool AdadaGoster(AdaIletisi ileti)
    {
        AdaIletisi?.Invoke(ileti);
        IletiyiTut(ileti);
        if (ileti.Oran is null) Gorunum.SesCal(ileti.Basarili switch { true => SesTuru.Basari, false => SesTuru.Hata, _ => SesTuru.Tik });
        return AdaIletisi is not null;
    }

    public void Dispose()
    {
        _tik.Stop();
        _uygulamalar?.Dispose();
        Tema.Dispose();
        Gemini.Dispose();
        Izleyici.Dispose();
        Gorunum.Dispose();
    }
}
