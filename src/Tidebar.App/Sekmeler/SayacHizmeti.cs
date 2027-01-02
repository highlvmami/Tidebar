using System.Media;
using System.Windows.Threading;
using Tidebar.App.Ada;
using Tidebar.App.Ortam;
using Tidebar.Core;

namespace Tidebar.App.Sekmeler;

/// <summary>Sayacı yürütür, kalan süreyi adanın hapına yazar, bitince haber verir. Sayaç dururken hiç uyanmaz.</summary>
internal sealed class SayacHizmeti : IDisposable
{
    private readonly Baglam _baglam;
    private readonly DispatcherTimer _tik = new(), _alarm = new();
    private readonly DispatcherTimer _zil = new() { Interval = TimeSpan.FromSeconds(1.5) };
    private readonly DispatcherTimer _adliTik = new();
    private readonly Depo<SayacListesi> _adli = new(Yollar.Varsayilan.AdliSayaclar);
    private int _calma;

    public SayacHizmeti(Baglam baglam)
    {
        _baglam = baglam;
        _tik.Tick += (_, _) => Yenile();
        _alarm.Tick += (_, _) => AlarmaBak();
        _zil.Tick += (_, _) => { SystemSounds.Exclamation.Play(); if (++_calma >= 8) _zil.Stop(); };
        _adliTik.Tick += (_, _) => AdlilaraBak();
        Yenile();
        AlarmaBak();
        AdlilaraBak();
        baglam.OdakOrani = () => Sayac.Sure.TotalSeconds > 0 ? Math.Clamp(1 - Sayac.Deger / Sayac.Sure, 0, 1) : 0;
        baglam.SayacCevir = () => Yap(s => s.BaslatDuraklat());
    }

    /// <summary>Aynı anda çalışan adlı sayaçlar.</summary>
    public IReadOnlyList<AdliSayac> Adlilar => _adli.Veri.Sayaclar;

    /// <returns>Yazı anlaşılmadıysa veya yer kalmadıysa false.</returns>
    public bool AdliEkle(string metin)
    {
        if (Adlilar.Count >= AdliSayaclar.EnCok || AdliSayaclar.Oku(metin, DateTime.UtcNow) is not { } s) return false;
        _adli.Degistir(l => l.Sayaclar.Add(s));
        AdlilaraBak();
        return true;
    }

    public void AdliSil(AdliSayac s) { _adli.Degistir(l => l.Sayaclar.Remove(s)); _zil.Stop(); AdlilaraBak(); }

    /// <summary>Bitenleri bildirir, en yakın sayacı adaya yazar. Sayaç yokken uyanmaz.</summary>
    private void AdlilaraBak()
    {
        _adliTik.Stop();
        var simdi = DateTime.UtcNow;
        if (Adlilar.Any(s => s.Bitis <= simdi))
        {
            IReadOnlyList<AdliSayac> bitenler = [];
            _adli.Degistir(l => bitenler = AdliSayaclar.Bitenler(l, simdi));
            foreach (var b in bitenler)
                _baglam.AdadaGoster(new AdaIletisi(simdi - b.Bitis > TimeSpan.FromMinutes(1) ? Dil.B($"{b.Ad} süresi {b.Bitis.ToLocalTime():HH:mm} saatinde doldu") : Dil.B($"{b.Ad} süresi doldu"), "\uEA8F"));
            _calma = 0;
            if (bitenler.LastOrDefault(b => simdi - b.Bitis < TimeSpan.FromMinutes(1)) is { } son) { _zil.Start(); Bitti?.Invoke(son.Ad); }
        }
        GeriSayimYaz();
        Degisti?.Invoke();
        if (Adlilar.MinBy(s => s.Bitis) is not { } ilk) { _baglam.HapYaz("sayac-ad", null); return; }
        var kalan = ilk.Bitis - simdi;
        _baglam.HapYaz("sayac-ad", $"{(ilk.Ad.Length > 10 ? ilk.Ad[..9] + "…" : ilk.Ad)} {Sayac.Bicim(kalan, yukari: true)}");
        _adliTik.Interval = TimeSpan.FromMilliseconds((kalan.TotalMilliseconds % 1000 is var ms && ms < 5 ? 1000 : ms) + 5);
        _adliTik.Start();
    }

    private void GeriSayimYaz() => _baglam.GeriSayimVar = Sayac.Calisiyor && Sayac.Tur != SayacTuru.Kronometre || Adlilar.Count > 0;

    public Sayac Sayac { get; } = new(Yollar.Varsayilan.SayacDurumu);

    public event Action? Degisti;
    /// <summary>Süresi dolan sayacın adı.</summary>
    public event Action<string>? Bitti;

    public static string AsamaAdi(PomodoroAsamasi a) => a switch
    {
        PomodoroAsamasi.Odak => Dil.C("Odak"),
        PomodoroAsamasi.KisaMola => Dil.C("Mola"),
        _ => Dil.C("Uzun mola"),
    };

    public void Yap(Action<Sayac> i)
    {
        i(Sayac);
        _zil.Stop();
        Yenile();
        AlarmaBak();
    }

    public void Dispose()
    {
        _tik.Stop();
        _alarm.Stop();
        _zil.Stop();
        _adliTik.Stop();
        _baglam.HapYaz("sayac", null);
        _baglam.HapYaz("sayac-ad", null);
        (_baglam.SayacCevir, _baglam.OdakOrani) = (null, null);
        _baglam.OdakYaz(false);
        _baglam.GeriSayimVar = false;
    }

    private void AlarmaBak()
    {
        _alarm.Stop();
        if (Sayac.AlarmDenetle() is { } a)
        {
            _baglam.AdadaGoster(new AdaIletisi(a.Metin, "\uEA8F"));
            _calma = 0;
            if (a.Kacti) SystemSounds.Exclamation.Play(); else _zil.Start();
            Degisti?.Invoke();
        }
        if (Sayac.AlarmaKalan is not { } kalan) return;
        // Uykuda zamanlayıcı durur; en geç dakikada bir bakılır ki uyanınca gecikmesin.
        _alarm.Interval = TimeSpan.FromMilliseconds(Math.Clamp(kalan.TotalMilliseconds, 50, 60_000));
        _alarm.Start();
    }

    private void Yenile()
    {
        _tik.Stop();
        var odak = Sayac.Tur == SayacTuru.Pomodoro && Sayac.Asama == PomodoroAsamasi.Odak;
        var ad = Sayac.Tur == SayacTuru.Pomodoro ? AsamaAdi(Sayac.Asama) : Dil.C("Geri sayım");
        if (Sayac.Denetle() is { } bitti)
        {
            if (odak && Sayac.Asama != PomodoroAsamasi.Odak) _baglam.OlayBildir("pomodoro");
            SystemSounds.Asterisk.Play();
            _baglam.AdadaGoster(bitti);
            _baglam.OdakYaz(false, tamam: true);
            Bitti?.Invoke(ad);
        }
        _baglam.OdakYaz(Sayac.Calisiyor && Sayac.Tur == SayacTuru.Pomodoro && Sayac.Asama == PomodoroAsamasi.Odak);
        GeriSayimYaz();
        _baglam.HapYaz("sayac", !Sayac.Calisiyor ? null
            : Sayac.Tur == SayacTuru.Pomodoro ? $"{(Sayac.Asama == PomodoroAsamasi.Odak ? Dil.C("Odak") : Dil.C("Mola"))} {Sayac.Yazi}" : Sayac.Yazi);
        Degisti?.Invoke();
        if (!Sayac.Calisiyor) return;
        _tik.Interval = Sayac.SonrakiDegisim;
        _tik.Start();
    }
}
