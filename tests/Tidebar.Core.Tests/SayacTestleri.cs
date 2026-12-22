namespace Tidebar.Core.Tests;

public sealed class SayacTestleri : IDisposable
{
    private readonly string _kok = Directory.CreateTempSubdirectory("tidebar-sayac").FullName;
    private DateTime _simdi = new(2026, 12, 22, 9, 0, 0, DateTimeKind.Utc);
    private string Yol => Path.Combine(_kok, "sayac.json");

    public void Dispose() => Directory.Delete(_kok, recursive: true);

    private Sayac Ac() => new(Yol, () => _simdi);
    private void Gec(double saniye) => _simdi = _simdi.AddSeconds(saniye);

    [Fact]
    public void Pomodoro_dort_odakta_bir_uzun_mola_verir()
    {
        var s = Ac();
        for (var i = 1; i <= 4; i++)
        {
            s.BaslatDuraklat();
            Gec(25 * 60 - 1);
            Assert.Null(s.Denetle());
            Gec(1);
            Assert.NotNull(s.Denetle());
            Assert.False(s.Calisiyor);
            Assert.Equal(i == 4 ? PomodoroAsamasi.UzunMola : PomodoroAsamasi.KisaMola, s.Asama);
            s.Atla();
        }
        Assert.Equal(4, s.BitenOdak);
        s.Atla();
        Assert.Equal((4, PomodoroAsamasi.KisaMola), (s.BitenOdak, s.Asama));
    }

    [Fact]
    public void Duraklatinca_sure_korunur()
    {
        var s = Ac();
        s.BaslatDuraklat();
        Gec(60);
        s.BaslatDuraklat();
        Gec(5000);
        Assert.Equal("24:00", s.Yazi);
        s.BaslatDuraklat();
        Gec(0.5);
        Assert.Equal("24:00", s.Yazi);
        Gec(0.5);
        Assert.Equal("23:59", s.Yazi);
        s.Sifirla();
        Assert.Equal("25:00", s.Yazi);
    }

    [Fact]
    public void Yeniden_acilinca_kaldigi_yerden_surer()
    {
        var s = Ac();
        s.TurSec(SayacTuru.GeriSayim);
        s.DakikaDegistir(-500);
        Assert.Equal("01:00", s.Yazi);
        s.BaslatDuraklat();
        s.TurSec(SayacTuru.Kronometre); // Çalışırken tür değişmez.
        Gec(20);
        var yeni = Ac();
        Assert.Equal((SayacTuru.GeriSayim, true, "00:40"), (yeni.Tur, yeni.Calisiyor, yeni.Yazi));
        Gec(4000);
        Assert.Equal("Süre doldu", Ac().Denetle());
        File.WriteAllText(Yol, "bozuk");
        Assert.Equal("25:00", Ac().Yazi);
    }

    [Fact]
    public void Alarm_kurulur_calar_ve_kaciran_belli_olur()
    {
        _simdi = new DateTime(2026, 12, 22, 22, 0, 0, DateTimeKind.Local).ToUniversalTime();
        var s = Ac();
        foreach (var bozuk in new[] { "", "25:00", "7", "abc", "7:3" }) Assert.False(s.AlarmKur(bozuk));
        Assert.True(s.AlarmKur("730"));
        Assert.Equal(new DateTime(2026, 12, 23, 7, 30, 0), Ac().AlarmYerel);
        Assert.True(s.AlarmKur("22.05"));
        Gec(299);
        Assert.Null(s.AlarmDenetle());
        Gec(1);
        Assert.Equal(("Alarm: 22:05", false), s.AlarmDenetle());
        Assert.Null(s.AlarmDenetle());
        s.AlarmKur("23:00");
        Gec(7200);
        Assert.Equal(("Kaçan alarm: 23:00", true), s.AlarmDenetle());
    }

    [Fact]
    public void Kronometre_ileri_sayar()
    {
        var s = Ac();
        s.TurSec(SayacTuru.Kronometre);
        s.BaslatDuraklat();
        Gec(3725.9);
        Assert.Equal("1:02:05", s.Yazi);
        Assert.Null(s.Denetle());
        Assert.InRange(s.SonrakiDegisim.TotalMilliseconds, 100, 110);
    }
}
