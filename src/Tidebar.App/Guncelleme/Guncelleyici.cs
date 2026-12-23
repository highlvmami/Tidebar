using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Windows.Threading;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Core.Guncelleme;
using Tidebar.Native;
using Velopack;
using Velopack.Sources;

namespace Tidebar.App.Guncelleme;

/// <summary>Güncellemeyi arka planda indirir, kullanıcıyı bölmeyecek bir anda kurar.</summary>
public sealed class Guncelleyici : IDisposable
{
    private const string Depo = "https://github.com/highlvmami/Tidebar";
    private static readonly TimeSpan IlkBekleme = TimeSpan.FromSeconds(45), KontrolAraligi = TimeSpan.FromHours(6),
        BostaSuresi = TimeSpan.FromMinutes(5), OnayGecikmesi = TimeSpan.FromSeconds(10);

    private readonly Baglam _baglam;
    private readonly Gunluk _gunluk;
    private readonly Action _kapat;
    private readonly Yollar _yollar = Yollar.Varsayilan;
    private readonly DispatcherTimer _tik;
    private DateTime _sonrakiKontrol = DateTime.UtcNow + IlkBekleme;
    private VelopackAsset? _hazir;
    private bool _mesgul;

    /// <param name="kapat">Uygulamayı düzgün kapatır.</param>
    public Guncelleyici(Baglam baglam, Gunluk gunluk, Action kapat)
    {
        _baglam = baglam;
        _gunluk = gunluk;
        _kapat = kapat;
        _tik = new DispatcherTimer(TimeSpan.FromSeconds(30), DispatcherPriority.Background, (_, _) => Tik(), Dispatcher.CurrentDispatcher);
        Kurulu = Yonetici().IsInstalled;
        if (!Kurulu) { _tik.Stop(); Durum = Dil.C("Kaynaktan çalışıyor, güncelleme yalnızca kurulu sürümde var."); }
    }

    public bool Kurulu { get; }
    public string Durum { get; private set; } = Dil.C("Henüz denetlenmedi.");
    public string? HazirSurum => _hazir?.Version.ToString();

    /// <summary>Kurulum sırasında açık bir pencere varsa otomatik kurulum beklesin.</summary>
    public Func<bool> PencereAcik { get; set; } = () => false;

    public event Action? Degisti;

    public void Dispose() => _tik.Stop();

    /// <summary>Açılışta çağrılır. Bekleyen güncelleme varsa kurar.</summary>
    /// <returns>Güncelleme başladı, uygulama kapanıyor.</returns>
    public bool Acilis()
    {
        if (!Kurulu) return false;
        var kayit = GuncellemeKaydi.Oku(_yollar.GuncellemeDurumu);
        if (kayit.Suruyor && kayit.Yeni == UygulamaBilgisi.Surum)
        {
            var onay = new DispatcherTimer { Interval = OnayGecikmesi };
            onay.Tick += (_, _) => { onay.Stop(); Onayla(); };
            onay.Start();
            return false;
        }
        if (kayit.Suruyor)
        {
            kayit.Engelle(kayit.Yeni, Dil.B($"{kayit.Yeni} sürümü kurulamadı, {UygulamaBilgisi.Surum} ile devam ediliyor."));
            kayit.Kaydet(_yollar.GuncellemeDurumu);
        }

        if (Yonetici().UpdatePendingRestart is not { } bekleyen || !Istenir(bekleyen.Version.ToString(), elle: false)) return false;
        _hazir = bekleyen;
        Durum = Dil.B($"{HazirSurum} indirildi.");
        return _baglam.Ayarlar.Simdiki.OtomatikGuncelleme && !Bolunur() && Kur();
    }

    /// <summary>Yeni sürüm sağlam açıldı; nöbetçi süreç buna bakıp çekilir.</summary>
    public void Onayla()
    {
        var kayit = GuncellemeKaydi.Oku(_yollar.GuncellemeDurumu);
        if (!kayit.Suruyor || kayit.Yeni != UygulamaBilgisi.Surum) return;
        kayit.Suruyor = false;
        kayit.Kaydet(_yollar.GuncellemeDurumu);
    }

    /// <summary>Geri dönüş gibi bir kez gösterilecek ileti.</summary>
    public string? BildirimiAl()
    {
        var kayit = GuncellemeKaydi.Oku(_yollar.GuncellemeDurumu);
        if (kayit.Bildirim is not { } b) return null;
        kayit.Bildirim = null;
        kayit.Kaydet(_yollar.GuncellemeDurumu);
        return b;
    }

    public async Task KontrolEt(bool elle)
    {
        if (!Kurulu || _mesgul) return;
        _mesgul = true;
        _sonrakiKontrol = DateTime.UtcNow + KontrolAraligi;
        try
        {
            if (elle) Yaz(Dil.C("Denetleniyor..."));
            var yonetici = Yonetici();
            var bulunan = await yonetici.CheckForUpdatesAsync();
            if (bulunan is null) { Yaz(Dil.C("Güncel sürümü kullanıyorsun.")); return; }
            var surum = bulunan.TargetFullRelease.Version.ToString();
            if (!Istenir(surum, elle)) { Yaz(Dil.B($"{surum} var ama atlandı.")); return; }

            PaketiYedekle();
            var son = -10;
            await yonetici.DownloadUpdatesAsync(bulunan, yuzde => _tik.Dispatcher.InvokeAsync(() =>
            {
                if (yuzde < son + 10) return;
                son = yuzde;
                Yaz(Dil.B($"{surum} iniyor: %{yuzde}"));
                _baglam.AdadaGoster(Dil.B($"Tidebar {surum} iniyor: %{yuzde}"));
            }));
            _hazir = bulunan.TargetFullRelease;
            Yaz(Dil.B($"{surum} indirildi. Bilgisayar boştayken veya sonraki açılışta kurulacak."));
            _baglam.AdadaGoster(Dil.B($"Tidebar {surum} hazır"));
        }
        catch (Exception h) when (h is HttpRequestException or IOException or TaskCanceledException)
        {
            // İnternet yoksa sessizce geç; elle istendiyse söyle.
            Yaz(elle ? Dil.C("Bağlanılamadı. İnternetini denetleyip yeniden dene.") : Durum);
            _gunluk.Yaz($"Güncelleme denetimi: {h.Message}");
        }
        catch (Exception h)
        {
            // Bozuk paket dahil: Velopack özeti tutmayan paketi kurmaz.
            Yaz(Dil.C("Güncelleme indirilemedi, sonra yeniden denenecek."));
            _gunluk.Yaz($"Güncelleme hatası: {h}");
        }
        finally { _mesgul = false; }
    }

    public void SimdiKur()
    {
        if (_hazir is null) return;
        if (_baglam.Izleyici.OyunVar) Yaz(Dil.C("Oyun açıkken kurulmaz."));
        else if (_baglam.GeriSayimVar) Yaz(Dil.C("Sayaç çalışırken kurulmaz. Sayaç bitince yeniden dene."));
        else Kur();
    }

    public void Atla()
    {
        if (HazirSurum is not { } surum) return;
        _hazir = null;
        _baglam.Ayarlar.Degistir(a => a.AtlananSurum = surum);
        Yaz(Dil.B($"{surum} atlandı."));
    }

    private void Tik()
    {
        if (!_baglam.Ayarlar.Simdiki.OtomatikGuncelleme) return;
        if (_hazir is null && DateTime.UtcNow >= _sonrakiKontrol) _ = KontrolEt(elle: false);
        else if (_hazir is not null && !_mesgul && KullanimDurumu.Bosta >= BostaSuresi && !PencereAcik() && !Bolunur()) Kur();
    }

    /// <summary>Yeniden başlatmak kullanıcının işini böler mi.</summary>
    private bool Bolunur() => _baglam.GeriSayimVar || _baglam.Izleyici.OyunVar || _baglam.Izleyici.TamEkran != 0 || KullanimDurumu.KayitVeyaGorusme;

    private bool Istenir(string surum, bool elle) =>
        !GuncellemeKaydi.Oku(_yollar.GuncellemeDurumu).Engellenen.Contains(surum)
        && (elle || _baglam.Ayarlar.Simdiki.AtlananSurum != surum);

    private bool Kur()
    {
        try
        {
            GeriDonusuHazirla();
            new GuncellemeKaydi
            {
                Suruyor = true,
                Eski = UygulamaBilgisi.Surum,
                Yeni = HazirSurum!,
                Engellenen = GuncellemeKaydi.Oku(_yollar.GuncellemeDurumu).Engellenen,
            }.Kaydet(_yollar.GuncellemeDurumu);
            Process.Start(new ProcessStartInfo(Path.Combine(_yollar.Nobetci, "Tidebar.Bekci.exe"), ["--nobet", KurulumKoku])
                { UseShellExecute = false, WorkingDirectory = _yollar.Nobetci })?.Dispose();
            Yonetici().WaitExitThenApplyUpdates(_hazir, silent: true, restart: true, ["--baslangic"]);
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            _gunluk.Yaz($"Güncelleme başlatılamadı: {h}");
            new GuncellemeKaydi { Engellenen = GuncellemeKaydi.Oku(_yollar.GuncellemeDurumu).Engellenen }.Kaydet(_yollar.GuncellemeDurumu);
            Yaz(Dil.C("Güncelleme kurulamadı, sonra yeniden denenecek."));
            _hazir = null;
            return false;
        }
        _kapat();
        return true;
    }

    /// <summary>Çalışan sürümün paketini saklar. Velopack yeni paketi indirince eskisini sildiği için indirmeden önce yapılır.</summary>
    private void PaketiYedekle()
    {
        var yedek = _yollar.OncekiPaket(UygulamaBilgisi.Surum);
        if (File.Exists(yedek)) return;
        var paket = Directory.EnumerateFiles(Path.Combine(KurulumKoku, "packages"), $"*-{UygulamaBilgisi.Surum}-full.nupkg").FirstOrDefault()
            ?? throw new FileNotFoundException(Dil.C("Çalışan sürümün paketi bulunamadı, geri dönüş hazırlanamıyor."));
        var klasor = Directory.CreateDirectory(Path.GetDirectoryName(yedek)!);
        foreach (var eski in klasor.EnumerateFiles("*.nupkg")) eski.Delete();
        File.Copy(paket, yedek);
    }

    private static string KurulumKoku => Directory.GetParent(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar))!.FullName;

    /// <summary>Ayarları ve nöbetçi sürecin bir kopyasını kurulum klasörünün dışına koyar.</summary>
    private void GeriDonusuHazirla()
    {
        if (!File.Exists(_yollar.OncekiPaket(UygulamaBilgisi.Surum))) throw new FileNotFoundException(Dil.C("Geri dönüş paketi yok."));
        if (File.Exists(_yollar.AyarDosyasi)) File.Copy(_yollar.AyarDosyasi, _yollar.OncekiAyarlar, overwrite: true);

        Directory.CreateDirectory(_yollar.Nobetci);
        foreach (var ad in (string[])["Tidebar.Bekci.exe", "Tidebar.Bekci.dll", "Tidebar.Bekci.deps.json", "Tidebar.Bekci.runtimeconfig.json", "Tidebar.Core.dll", "Tidebar.Native.dll"])
            File.Copy(Path.Combine(AppContext.BaseDirectory, ad), Path.Combine(_yollar.Nobetci, ad), overwrite: true);
    }

    private void Yaz(string durum)
    {
        Durum = durum;
        Degisti?.Invoke();
    }

    private UpdateManager Yonetici()
    {
#if YEREL_GUNCELLEME
        // Yalnızca güncelleme denemesi için derlenen kopyada; yayımlanan pakette bu kod yoktur.
        return new UpdateManager(new SimpleFileSource(new DirectoryInfo(Environment.GetEnvironmentVariable("TIDEBAR_DENEME_KAYNAGI")!)));
#else
        return new UpdateManager(new GithubSource(Depo, accessToken: null, prerelease: _baglam.Ayarlar.Simdiki.BetaKanali));
#endif
    }
}
