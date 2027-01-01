using System.IO;
using System.Windows;
using System.Windows.Threading;
using Tidebar.App.Guncelleme;
using Tidebar.App.Ortam;
using Tidebar.App.Pencereler;
using Tidebar.Core;
using Tidebar.Core.Api;
using Tidebar.Core.Ayar;
using Tidebar.Core.Bekci;
using Tidebar.Core.Guncelleme;
using Tidebar.Core.Modul;
using Tidebar.Core.YapayZeka;
using Tidebar.Native;
using Tidebar.Render;

namespace Tidebar.App;

public partial class App : Application
{
    private readonly Gunluk _gunluk = new(Yollar.Varsayilan.GunlukDosyasi("uygulama"));
    private Mutex? _kilit;
    private EventWaitHandle? _ayarlariAc;
    private BekciBaglantisi? _bekci;
    private Baglam? _baglam;
    private ModulYoneticisi? _moduller;
    private AyarPenceresi? _ayarPenceresi;
    private static readonly TimeSpan ButceDonemi = TimeSpan.FromSeconds(30);
    private readonly ModulOlcer _olcer = new();
    private DispatcherTimer? _butce;
    private readonly EslesmeDefteri _defter = new(Yollar.Varsayilan.ApiEslesmeleri);
    private ApiSunucusu? _api;
    private EventWaitHandle? _kapan;
    private Guncelleyici? _guncelleyici;
    private PaketTakibi? _paketler;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
#if DENEME_KOPYASI
        DenemeKomutlari.ProfilBaslat(Dispatcher);
#endif
        Gorsel.Hareket.BasmayiKur();
        _ayarlariAc = new EventWaitHandle(false, EventResetMode.AutoReset, BekciProtokolu.AyarlariAcOlayi);
        _kilit = new Mutex(true, BekciProtokolu.UygulamaKilidi, out var ilk);
        if (!ilk)
        {
            // Zaten çalışıyor: ikinci açılış ayarları gösterir.
            _ayarlariAc.Set();
            Shutdown();
            return;
        }

        AppDomain.CurrentDomain.UnhandledException += (_, o) => _gunluk.Yaz($"Çökme: {o.ExceptionObject}");
        ThreadPool.RegisterWaitForSingleObject(_ayarlariAc,
            (_, _) => Dispatcher.InvokeAsync(AyarlariGoster), null, Timeout.Infinite, executeOnlyOnce: false);

        _kapan = new EventWaitHandle(false, EventResetMode.AutoReset, BekciProtokolu.KapanOlayi);
        ThreadPool.RegisterWaitForSingleObject(_kapan,
            (_, _) => Dispatcher.InvokeAsync(() => Shutdown()), null, Timeout.Infinite, executeOnlyOnce: true);

        var guvenliMod = e.Args.Contains("--guvenli-mod");
        _bekci = new BekciBaglantisi(_gunluk);
        var depo = Isinma.Ayarlar;
        if (depo.BozukYedek is { } yedek) _gunluk.Yaz($"Ayar dosyası okunamadı, yedeklendi: {yedek}");
        _baglam = new Baglam(depo, _bekci, AyarlariGoster);
        _moduller = new ModulYoneticisi(ModulListesi.Olustur(_baglam), depo, guvenliMod, _gunluk.Yaz);

        _baglam.Moduller = _moduller;
        _baglam.AyarBolumuAc = bolum => { AyarlariGoster(); _ayarPenceresi!.BolumAc(bolum); };
        _baglam.Olcer = _olcer;
        _baglam.Izleyici.Degisti += () => _moduller.OyunVar = _baglam.Izleyici.OyunVar;
        _baglam.Izleyici.Tik();

        _guncelleyici = new Guncelleyici(_baglam, _gunluk, Shutdown) { PencereAcik = () => _ayarPenceresi is not null };
        if (_guncelleyici.Acilis()) return;

        _baglam.KomutuEslestir = KomutuEslestir;
        _api = new ApiSunucusu(_defter, _gunluk, istek => Dispatcher.InvokeAsync(() => ApiCalistir(istek)).Task.Unwrap()) { Acik = depo.Simdiki.YerelApi };
        depo.Degisti += () => _api.Acik = depo.Simdiki.YerelApi;

        DispatcherUnhandledException += HataYakala;
        AnimasyonMotoru.SureOlculdu += _olcer.Ekle;
        _butce = new DispatcherTimer(ButceDonemi, DispatcherPriority.Background, (_, _) => ButceyiDenetle(), Dispatcher);

        if (!e.Args.Contains("--baslangic") && depo.Simdiki.SonGorulenSurum is not null) AyarlariGoster();
        await _bekci.IlkYanit;
        _moduller.Uygula();
        _paketler = new PaketTakibi(depo, _gunluk);
        if (_guncelleyici.BildirimiAl() is { } bildirim) MessageBox.Show(bildirim, "Tidebar", MessageBoxButton.OK, MessageBoxImage.Warning);
        YenilikleriGoster(depo, _baglam);
#if DENEME_KOPYASI
        DenemeKomutlari.Baslat(_baglam);
#endif
    }

    /// <summary>Güncellemeden sonraki ilk açılışta bir kez.</summary>
    private static void YenilikleriGoster(AyarDeposu depo, Baglam baglam)
    {
        var son = depo.Simdiki.SonGorulenSurum;
        if (son == UygulamaBilgisi.Surum) return;
        depo.Degistir(a => a.SonGorulenSurum = UygulamaBilgisi.Surum);
        // İlk kurulumda yenilikler yerine kurulum sihirbazı açılır.
        if (son is null) { baglam.KomutCalistir("kurulum"); return; }
        var notlar = SurumNotlari.Arasi(NotlarPenceresi.Notlar, son, UygulamaBilgisi.Surum);
        if (notlar.Count > 0) new NotlarPenceresi(Dil.C("Yenilikler"), notlar).Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // Kullanıcı yeni sürümü hemen kapatırsa bu bir çökme değildir.
        if (_baglam is not null) _baglam.Kapaniyor = true;
        _guncelleyici?.Onayla();
        _guncelleyici?.Dispose();
        _paketler?.Dispose();
        _api?.Dispose();
        _moduller?.Dispose();
        _baglam?.Dispose();
        _bekci?.Dispose();
        base.OnExit(e);
    }

    private async Task<ApiYaniti> ApiCalistir(ApiIstegi istek)
    {
        if (istek.Komut != ApiProtokolu.Gemini) return HemenCalistir(istek);
        if (!_baglam!.Ayarlar.Simdiki.KomuttanGemini) return new(false, Dil.C("Komut satırından Gemini kapalı. Tidebar ayarlarında Gelişmiş bölümünden aç."));
        var (tamam, metin) = await _baglam.Gemini.Calistir(GeminiProtokolu.Sor, istek.Metin ?? "", "komut");
        return new(tamam, metin);
    }

    private ApiYaniti HemenCalistir(ApiIstegi istek)
    {
        switch (istek.Komut)
        {
            case ApiProtokolu.Ada:
                var metin = ApiProtokolu.Temizle(istek.Metin ?? "");
                if (metin.Length == 0) return new(false, Dil.C("Gösterilecek metin yok."));
                return _baglam!.AdadaGoster(metin) ? new(true, "") : new(false, Dil.C("Ada kapalı."));
            case ApiProtokolu.Basarili or ApiProtokolu.Basarisiz:
                var iyi = istek.Komut == ApiProtokolu.Basarili;
                return _baglam!.AdadaGoster(new Ada.AdaIletisi(ApiProtokolu.Temizle(istek.Metin ?? ""), iyi ? "\uE73E" : "\uE783", Basarili: iyi)) ? new(true, "") : new(false, Dil.C("Ada kapalı."));
            case ApiProtokolu.Durum:
                var calisan = _moduller!.Tanimlar.Where(t => _moduller.Durum(t) == ModulDurumu.Calisiyor).Select(t => t.Ad);
                return new(true, Dil.B($"Tidebar {UygulamaBilgisi.Surum}, çalışan modüller: {string.Join(", ", calisan)}"));
            case ApiProtokolu.AyarlariAc:
                AyarlariGoster();
                return new(true, "");
            default:
                return new(false, Dil.C("Bilinmeyen komut."));
        }
    }

    /// <summary>Hatanın geldiği modülü bulup yalnızca onu yeniden başlatır. Sahibi belli değilse uygulama çöker, bekçi devralır.</summary>
    /// <summary>Tidebar'ın kendi komut satırı aracını eşleştirir ve yerel API'yi açar. Yalnızca kullanıcı düğmeye basınca çağrılır.</summary>
    private void KomutuEslestir()
    {
        var yol = Yollar.Varsayilan.KomutAnahtari;
        var eski = File.Exists(yol) && Dpapi.Coz(File.ReadAllBytes(yol)) is { } acik ? System.Text.Encoding.UTF8.GetString(acik) : "";
        if (!_defter.Gecerli(eski) && _defter.Eslestir(_defter.KodUret()) is { } anahtar)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(yol)!);
            File.WriteAllBytes(yol, Dpapi.Sifrele(System.Text.Encoding.UTF8.GetBytes(anahtar)));
        }
        _baglam!.Ayarlar.Degistir(a => a.YerelApi = true);
    }

    private readonly HataPayi _yaziPayi = new(6, TimeSpan.FromMinutes(1));

    /// <summary>
    /// Windows yazı tipini bir anlığına veremeyince ekran çizimi hata verir. Ekran yeniden ölçülür, ikinci kez olursa Segoe UI'ye geçilir.
    /// Düzelmezse hata eskisi gibi çökme sayılır.
    /// </summary>
    private bool YaziTipiHatasi(string iz)
    {
        if (!iz.Contains("MS.Internal.Text.TextInterface.") || _yaziPayi.Say(DateTime.Now) is var n && n == 0) return false;
        _gunluk.Yaz($"Yazı tipi okunamadı, ekran yeniden çiziliyor ({n}): {iz.Split('\n')[0].Trim()}");
        if (n > 1) Gorsel.Palet.Tek.YaziyiKurtar();
        Dispatcher.InvokeAsync(() => { foreach (Window p in Windows) p.InvalidateMeasure(); }, DispatcherPriority.Background);
        return true;
    }

    private void HataYakala(object s, DispatcherUnhandledExceptionEventArgs e)
    {
        var iz = e.Exception.ToString();
        if (YaziTipiHatasi(iz)) { e.Handled = true; return; }
        foreach (var (alan, kimlik) in ((string, string)[])[("Tidebar.App.Sekmeler.Muzik", "muzik"), ("Tidebar.App.Sekmeler.Sayac", "sayac"), ("Tidebar.App.Sekmeler.Ses", "hizli-ayarlar"), ("Tidebar.App.Sekmeler.Sistem", "sistem"), ("Tidebar.App.Sekmeler.Not", "sag-not"), ("Tidebar.App.Sekmeler.Pano", "pano"), ("Tidebar.App.Sekmeler.Takvim", "takvim"), ("Tidebar.App.Moduller.TakvimHizmeti", "ajanda"), ("Tidebar.App.Yan.Ajanda", "ajanda"), ("Tidebar.App.Sekmeler.Hava", "hava"), ("Tidebar.App.Sekmeler.Ceviri", "ceviri"), ("Tidebar.App.Sekmeler.Telefon", "telefon"), ("Tidebar.App.Sekmeler.Kamera", "kamera"), ("Tidebar.App.Sekmeler.Raf", "raf"), ("Tidebar.App.Sekmeler.Hesap", "hesap"), ("Tidebar.App.Sekmeler.Qr", "qr"), ("Tidebar.App.Moduller.CanliModulu", "canli"), ("Tidebar.App.Moduller.KullanimUyarisi", "kullanim"), ("Tidebar.App.Moduller.Oneri", "oneri"), ("Tidebar.App.Moduller.Indirme", "indirme"), ("Tidebar.App.Moduller.Baglanti", "baglanti"), ("Tidebar.App.Moduller.Kopya", "kopya"), ("Tidebar.App.Moduller.Kulaklik", "kulaklik"), ("Tidebar.App.Moduller.HizliNot", "hizli-not"), ("Tidebar.App.Masaustu.PencereSecici", "pencere-secici"), ("Tidebar.App.Masaustu.Cift", "pencere-cift"), ("Tidebar.App.Masaustu.Masaustleri", "masaustu-ad"), ("Tidebar.App.Masaustu.MasaustuAdlari", "masaustu-ad"), ("Tidebar.App.Moduller.Mola", "mola"), ("Tidebar.App.Moduller.Dalga", "dalga"), ("Tidebar.App.Moduller.AdaHareket", "ada-hareket"), ("Tidebar.App.Moduller.AdaNokta", "ada-nokta"), ("Tidebar.App.Moduller.Github", "github"), ("Tidebar.App.Moduller.PilHalkasi", "pil-halkasi"), ("Tidebar.App.Moduller.Mikrofon", "mikrofon"), ("Tidebar.App.Moduller.Klavye", "klavye"), ("Tidebar.App.Moduller.Usb", "usb"), ("Tidebar.App.Sekmeler.Usb", "usb"), ("Tidebar.App.Moduller.Bellek", "bellek"), ("Tidebar.App.Ada.", "ada"), ("Tidebar.App.DockAlani.", "dock"), ("Tidebar.App.BaslatMenusu.", "baslat"), ("Tidebar.App.YapayZeka.", "yapay-zeka"), ("Tidebar.App.HizliAyarlar.", "hizli-ayarlar"), ("Tidebar.App.EkranArac.", "sag-ekran"), ("Tidebar.App.Yan.Yapiskan", "sag-not"), ("Tidebar.App.Yan.YanSekmeler.Widget", "sag-widget"), ("SagSekmeler.cs", "sag-panel"), ("Tidebar.App.Yan.YanSekmeler", "sol-panel"), ("Tidebar.App.Eglence.Oyun", "oyunlar"), ("Tidebar.App.Eglence.Rozet", "rozetler"), ("Tidebar.App.Eglence.Ruh", "ruh"), ("Tidebar.App.Eglence.Eklenti", "eklentiler"), ("Tidebar.App.Komut.Harf", "harfler"), ("Tidebar.App.Komut.", "arama"), ("Tidebar.App.Otomasyon.KuralModulu", "kurallar"), ("Tidebar.App.Otomasyon.YerlesimKuralModulu", "yerlesim-kural"), ("Tidebar.App.Istatistik.SureModulu", "ekran-suresi"), ("Tidebar.App.Istatistik.FareYolu", "fare-yolu"), ("Tidebar.App.Gizlilik.Panik", "panik"), ("Tidebar.App.Masaustu.Kutu", "masaustu-kutu"), ("Tidebar.App.Masaustu.Kose", "kose"), ("Tidebar.App.Masaustu.MasaustuDugmesi", "masaustu-dugmesi"), ("Tidebar.App.Istatistik.OdakTakibi", "odak-rapor"), ("Tidebar.App.Masaustu.PencereDurum", "pencere-durum"), ("Tidebar.App.Masaustu.Sahne", "pencere-sahne"), ("Tidebar.App.Masaustu.Izgara", "pencere-izgara"), ("Tidebar.App.Masaustu.Canli", "pencere-kutu"), ("Tidebar.App.Masaustu.Odak", "odak"), ("Tidebar.App.Masaustu.Bekleme", "bekleme"), ("Tidebar.App.Masaustu.Imlec", "imlec-iz")])
            if (iz.Contains(alan) && _moduller!.Coktu(kimlik, e.Exception)) { e.Handled = true; return; }
    }

    private void ButceyiDenetle()
    {
        foreach (var kimlik in _olcer.DonemiKapat(ButceDonemi)) _moduller!.Uyut(kimlik);
        _moduller!.Uygula();
    }

    public void AyarlariGoster()
    {
        if (_ayarPenceresi is null)
        {
            _ayarPenceresi = new AyarPenceresi(new AyarModeli(_moduller!, _baglam!, _defter, _guncelleyici!));
            _ayarPenceresi.Closed += (_, _) => _ayarPenceresi = null;
            _ayarPenceresi.Show();
        }
        if (_ayarPenceresi.WindowState == WindowState.Minimized) _ayarPenceresi.WindowState = WindowState.Normal;
        // Köşe veya kuraldan açılınca Windows öne geçirmeye izin vermez; pencere en azından diğerlerinin üstüne çıksın.
        _ayarPenceresi.Topmost = true;
        _ayarPenceresi.Topmost = false;
        _ayarPenceresi.Activate();
    }
}
