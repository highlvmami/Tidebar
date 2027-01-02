using System.Windows.Threading;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Native;

namespace Tidebar.App.Kutular;

/// <summary>
/// Açık yüzen kutuları bir arada tutar: aynı köşede dizilmeleri, birlikte taşınmaları, öndeki uygulamaya göre yer
/// değiştirmeleri ve altlarında çalışılırken çekilmeleri buradan yürür. Açık kutu yokken hiçbir şey dinlemez.
/// </summary>
internal sealed class KutuMasasi(Baglam baglam)
{
    public const string UygulamaBayragi = "kutu-uygulama", CekilBayragi = "kutu-cekil";
    /// <summary>Kutular ve modülleri. Aynı köşede öndeki yerini korur, sonraki onun yanına dizilir.</summary>
    public static readonly IReadOnlyList<(string Kimlik, string Modul, string Ad)> Turler =
    [
        ("muzik", "muzik-sabit", Dil.C("Müzik")), ("sayac", "kutu-sayac", Dil.C("Sayaç")), ("is", "kutu-is", Dil.C("Yapılacaklar")),
        ("not", "kutu-not", Dil.C("Yapışkan not")), ("indirme", "kutu-indirme", Dil.C("İndirme ve kopyalama")), ("limit", "kutu-limit", Dil.C("Claude ve Gemini limiti")),
    ];

    private const double TiklamaPayi = 16, YaziPayi = 12;
    private static readonly TimeSpan DonmeSuresi = TimeSpan.FromSeconds(3);
    private readonly List<KutuPenceresi> _acik = [];
    private readonly DispatcherTimer _hizli = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(60) }, _yazi = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(400) };
    private (int X, int Y)? _sonYazi;
    private bool _basiliydi, _bakiliyor, _kuruldu;

    /// <summary>Öndeki uygulamanın süreç adı. Her uygulamada ayrı yer kapalıysa null.</summary>
    public string? Uygulama { get; private set; }

    public void Ekle(KutuPenceresi p)
    {
        _acik.Add(p);
        if (_acik.Count > 1) return;
        if (!_kuruldu) { _kuruldu = true; _hizli.Tick += (_, _) => TiklamayaBak(); _yazi.Tick += (_, _) => YaziyaBak(); }
        baglam.Izleyici.Tiklandi += OndekineBak;
        baglam.BayrakDegisti += BayrakDegisti;
        ImlecNabzi.Kipirdadi += ImleceBak;
        OndekineBak();
    }

    public void Cikar(KutuPenceresi p)
    {
        _acik.Remove(p);
        Bildir(p);
        if (_acik.Count > 0) return;
        baglam.Izleyici.Tiklandi -= OndekineBak;
        baglam.BayrakDegisti -= BayrakDegisti;
        ImlecNabzi.Kipirdadi -= ImleceBak;
        _hizli.Stop();
        _yazi.Stop();
    }

    /// <summary>Modülün kutusu şu an ekranda mı.</summary>
    public bool Gorunen(string modul) => _acik.Exists(k => k.Masada && Turler.Any(t => t.Kimlik == k.Kimlik && t.Modul == modul));

    private static int Sira(KutuPenceresi p) { for (var i = 0; i < Turler.Count; i++) if (Turler[i].Kimlik == p.Kimlik) return i; return Turler.Count; }
    private IEnumerable<KutuPenceresi> Komsular(KutuPenceresi p) => _acik.Where(k => k != p && k.Masada && k.Ekran.Tutamac == p.Ekran.Tutamac);

    /// <summary>Kutudan önce yerleşen yapışık kutuların yerleri.</summary>
    public IReadOnlyList<Cerceve> Dolu(KutuPenceresi p) => [.. Ada(p.Ekran), .. Komsular(p).Where(k => Sira(k) < Sira(p) && k.YapisikYer is not null).Select(k => k.YapisikYer!.Value)];

    /// <summary>Köşeye veya kenara yapışan ada kutulardan önce gelir.</summary>
    private IEnumerable<Cerceve> Ada(Ekran e)
    {
        var a = baglam.Ayarlar.Simdiki;
        if (a.AdaBicimi == KutuBicimi.Serbest || !a.Moduller.GetValueOrDefault("ada", true)) return [];
        var (y, c, o) = (Tidebar.App.Ada.AdaPenceresi.HapYeri(e, a, baglam.HapEni, kapsullerle: true), e.CalismaAlani, e.Olcek);
        return [new((y.Sol - c.Sol) / o, (y.Ust - c.Ust) / o, y.Genislik / o, y.Yukseklik / o)];
    }

    public IEnumerable<KutuPenceresi> Serbestler(KutuPenceresi p) => Komsular(p).Where(k => k.SerbestMi);
    public IReadOnlyList<KutuPenceresi> Grubu(KutuPenceresi p) => p.Grup.Length == 0 ? [] : [.. Serbestler(p).Where(k => k.Grup == p.Grup)];

    /// <summary>Kutu yer değiştirdi, belirdi veya gizlendi; ondan sonra dizilenler yerine yeniden bakar.</summary>
    public void Bildir(KutuPenceresi p)
    {
        foreach (var k in Komsular(p).Where(k => Sira(k) > Sira(p) || p.Grup.Length > 0 && k.Grup == p.Grup).ToList()) k.YereBak();
        _yazi.IsEnabled = Cekilir && _acik.Exists(k => k.Masada);
    }

    private void OndekineBak()
    {
        // Oyun sürerken öndeki pencereye hiç bakılmaz.
        var ad = !baglam.Bayrak(UygulamaBayragi) ? null : baglam.Izleyici.OyunVar ? Uygulama : Pencere.OndekiUygulama() ?? Uygulama;
        if (ad == Uygulama) return;
        Uygulama = ad;
        foreach (var k in _acik.ToList()) k.YereBak();
    }

    private void BayrakDegisti()
    {
        OndekineBak();
        _yazi.IsEnabled = Cekilir && _acik.Exists(k => k.Masada);
        if (!Cekilir) foreach (var k in _acik) k.GeriDon();
    }

    // Altında çalışılan kutu kenara çekilir. Fare ve klavye dinlenmez: yalnızca imlecin ve yazı imlecinin yeri sorulur.
    private bool Cekilir => baglam.Bayrak(CekilBayragi) && !baglam.Izleyici.OyunVar;

    private void ImleceBak((int X, int Y) n)
    {
        if (_hizli.IsEnabled || !Cekilir || !_acik.Exists(k => k.Masada && k.Yakin(n.X, n.Y, TiklamaPayi))) return;
        _basiliydi = Native.Masaustu.TusBasili(1);
        _hizli.Start();
    }

    private void TiklamayaBak()
    {
        var n = Pencere.Imlec();
        var (basili, yeni) = (Native.Masaustu.TusBasili(1), false);
        (yeni, _basiliydi) = (basili && !_basiliydi, basili);
        var surer = false;
        foreach (var k in _acik.Where(k => k.Masada).ToList())
        {
            var yakin = k.Yakin(n.X, n.Y, TiklamaPayi);
            if (k.Cekik)
            {
                if (yakin) k.Mesgul();
                else if (DateTime.UtcNow - k.SonIs > DonmeSuresi) k.GeriDon();
            }
            // Kutunun kendisine tıklayan onu kullanıyordur.
            else if (yakin && yeni && Cekilir && !Pencere.ImlecBizde()) k.Cekil();
            surer |= yakin || k.Cekik;
        }
        if (!surer) _hizli.Stop();
    }

    private async void YaziyaBak()
    {
        // Klavyeye az önce dokunulmadıysa yazı imleci de yer değiştirmemiştir.
        if (_bakiliyor || !Cekilir || KullanimDurumu.Bosta > TimeSpan.FromMilliseconds(700)) return;
        _bakiliyor = true;
        try
        {
            var n = await Task.Run(Pencere.YaziImleci);
            var once = _sonYazi;
            _sonYazi = n;
            if (n is not { } y || once is null || once == n) return;
            foreach (var k in _acik.Where(k => k.Masada && k.Yakin(y.X, y.Y, YaziPayi)).ToList())
            {
                if (k.Cekik) k.Mesgul(); else k.Cekil();
                _hizli.Start();
            }
        }
        finally { _bakiliyor = false; }
    }
}
