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
    private int _calma;

    public SayacHizmeti(Baglam baglam)
    {
        _baglam = baglam;
        _tik.Tick += (_, _) => Yenile();
        _alarm.Tick += (_, _) => AlarmaBak();
        _zil.Tick += (_, _) => { SystemSounds.Exclamation.Play(); if (++_calma >= 8) _zil.Stop(); };
        Yenile();
        AlarmaBak();
    }

    public Sayac Sayac { get; } = new(Yollar.Varsayilan.SayacDurumu);

    public event Action? Degisti;

    public static string AsamaAdi(PomodoroAsamasi a) => a switch
    {
        PomodoroAsamasi.Odak => "Odak",
        PomodoroAsamasi.KisaMola => "Mola",
        _ => "Uzun mola",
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
        _baglam.HapYaz("sayac", null);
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
        if (Sayac.Denetle() is { } bitti)
        {
            if (odak && Sayac.Asama != PomodoroAsamasi.Odak) _baglam.OlayBildir("pomodoro");
            SystemSounds.Asterisk.Play();
            _baglam.AdadaGoster(bitti);
        }
        _baglam.GeriSayimVar = Sayac.Calisiyor && Sayac.Tur != SayacTuru.Kronometre;
        _baglam.HapYaz("sayac", !Sayac.Calisiyor ? null
            : Sayac.Tur == SayacTuru.Pomodoro ? $"{(Sayac.Asama == PomodoroAsamasi.Odak ? "Odak" : "Mola")} {Sayac.Yazi}" : Sayac.Yazi);
        Degisti?.Invoke();
        if (!Sayac.Calisiyor) return;
        _tik.Interval = Sayac.SonrakiDegisim;
        _tik.Start();
    }
}
