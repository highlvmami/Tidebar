using System.Media;
using System.Windows.Threading;
using Tidebar.App.Ortam;
using Tidebar.Core;

namespace Tidebar.App.Sekmeler;

/// <summary>Sayacı yürütür, kalan süreyi adanın hapına yazar, bitince haber verir. Sayaç dururken hiç uyanmaz.</summary>
internal sealed class SayacHizmeti : IDisposable
{
    private readonly Baglam _baglam;
    private readonly DispatcherTimer _tik = new();

    public SayacHizmeti(Baglam baglam)
    {
        _baglam = baglam;
        _tik.Tick += (_, _) => Yenile();
        Yenile();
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
        Yenile();
    }

    public void Dispose()
    {
        _tik.Stop();
        _baglam.HapYazisi = null;
        _baglam.GeriSayimVar = false;
    }

    private void Yenile()
    {
        _tik.Stop();
        if (Sayac.Denetle() is { } bitti)
        {
            SystemSounds.Asterisk.Play();
            _baglam.AdadaGoster(bitti);
        }
        _baglam.GeriSayimVar = Sayac.Calisiyor && Sayac.Tur != SayacTuru.Kronometre;
        _baglam.HapYazisi = !Sayac.Calisiyor ? null
            : Sayac.Tur == SayacTuru.Pomodoro ? $"{(Sayac.Asama == PomodoroAsamasi.Odak ? "Odak" : "Mola")} {Sayac.Yazi}" : Sayac.Yazi;
        Degisti?.Invoke();
        if (!Sayac.Calisiyor) return;
        _tik.Interval = Sayac.SonrakiDegisim;
        _tik.Start();
    }
}
