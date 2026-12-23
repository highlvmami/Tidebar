using System.Text.Json;

namespace Tidebar.Core;

public enum SayacTuru { Pomodoro, GeriSayim, Kronometre }

public enum PomodoroAsamasi { Odak, KisaMola, UzunMola }

/// <summary>Pomodoro, geri sayım ve kronometre. Bitiş anını saklar; bilgisayar uyusa veya Tidebar yeniden açılsa da süre doğru kalır.</summary>
public sealed class Sayac
{
    public const int EnFazlaDakika = 180, UzunMolaSikligi = 4;

    private sealed class Kayit
    {
        public SayacTuru Tur { get; set; }
        public PomodoroAsamasi Asama { get; set; }
        public int BitenOdak { get; set; }
        public int GeriSayimDakika { get; set; } = 10;
        public bool Calisiyor { get; set; }
        /// <summary>Çalışırken: kronometrede başlangıç, diğerlerinde bitiş anı (UTC).</summary>
        public DateTime An { get; set; }
        /// <summary>Dururken: kronometrede geçen, diğerlerinde kalan süre. Hiç başlamadıysa null.</summary>
        public TimeSpan? Duran { get; set; }
        /// <summary>Kurulu alarmın anı (UTC). Sayaçtan bağımsızdır, ikisi aynı anda çalışabilir.</summary>
        public DateTime? Alarm { get; set; }
    }

    private readonly string _dosya;
    private readonly Func<DateTime> _simdi;
    private readonly Kayit _k;

    public Sayac(string dosya, Func<DateTime>? simdi = null)
    {
        _dosya = dosya;
        _simdi = simdi ?? (() => DateTime.UtcNow);
        _k = Oku(dosya);
    }

    public SayacTuru Tur => _k.Tur;
    public PomodoroAsamasi Asama => _k.Asama;
    public int BitenOdak => _k.BitenOdak;
    public bool Calisiyor => _k.Calisiyor;
    /// <summary>Duraklatılmış, yani sıfırlanabilir bir süre var.</summary>
    public bool Duraklatildi => !_k.Calisiyor && _k.Duran is not null;

    public TimeSpan Sure => _k.Tur switch
    {
        SayacTuru.Pomodoro => TimeSpan.FromMinutes(_k.Asama switch { PomodoroAsamasi.Odak => 25, PomodoroAsamasi.KisaMola => 5, _ => 15 }),
        SayacTuru.GeriSayim => TimeSpan.FromMinutes(_k.GeriSayimDakika),
        _ => TimeSpan.Zero,
    };

    /// <summary>Kronometrede geçen, diğerlerinde kalan süre.</summary>
    public TimeSpan Deger
    {
        get
        {
            if (!_k.Calisiyor) return _k.Duran ?? Sure;
            var fark = _k.Tur == SayacTuru.Kronometre ? _simdi() - _k.An : _k.An - _simdi();
            return fark > TimeSpan.Zero ? fark : TimeSpan.Zero;
        }
    }

    public string Yazi => Bicim(Deger, yukari: _k.Tur != SayacTuru.Kronometre);

    /// <summary>Yazının bir sonraki değişmesine kalan süre; ekran yalnızca o zaman yenilenir.</summary>
    public TimeSpan SonrakiDegisim
    {
        get
        {
            var ms = Deger.TotalMilliseconds % 1000;
            return TimeSpan.FromMilliseconds((_k.Tur == SayacTuru.Kronometre ? 1000 - ms : ms == 0 ? 1000 : ms) + 5);
        }
    }

    public DateTime? AlarmYerel => _k.Alarm?.ToLocalTime();
    public TimeSpan? AlarmaKalan => _k.Alarm is { } a ? a - _simdi() : null;

    /// <summary>"7:30", "07.30" veya "730" yazılabilir. Saat geçtiyse yarına kurulur.</summary>
    public bool AlarmKur(string saat)
    {
        saat = saat.Trim().Replace('.', ':').Replace(' ', ':');
        if (saat.Length is 3 or 4 && saat.All(char.IsAsciiDigit)) saat = saat.Insert(saat.Length - 2, ":");
        if (!TimeOnly.TryParseExact(saat, ["H:mm", "HH:mm"], out var s)) return false;
        var simdi = _simdi().ToLocalTime();
        var an = simdi.Date + s.ToTimeSpan();
        _k.Alarm = (an > simdi ? an : an.AddDays(1)).ToUniversalTime();
        Kaydet();
        return true;
    }

    public void AlarmIptal() { _k.Alarm = null; Kaydet(); }

    /// <returns>Alarm çaldıysa gösterilecek ileti. Bilgisayar o saatte kapalı veya uykudaysa Kacti true olur.</returns>
    public (string Metin, bool Kacti)? AlarmDenetle()
    {
        if (_k.Alarm is not { } a || _simdi() < a) return null;
        var kacti = _simdi() - a > TimeSpan.FromMinutes(5);
        var saat = a.ToLocalTime().ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture);
        AlarmIptal();
        return (kacti ? Dil.B($"Kaçan alarm: {saat}") : $"Alarm: {saat}", kacti);
    }

    public void TurSec(SayacTuru tur)
    {
        if (_k.Calisiyor || _k.Tur == tur) return;
        _k.Tur = tur;
        _k.Duran = null;
        Kaydet();
    }

    public void BaslatDuraklat()
    {
        if (_k.Calisiyor)
        {
            _k.Duran = Deger;
            _k.Calisiyor = false;
        }
        else
        {
            _k.An = _k.Tur == SayacTuru.Kronometre ? _simdi() - (_k.Duran ?? TimeSpan.Zero) : _simdi() + (_k.Duran ?? Sure);
            _k.Duran = null;
            _k.Calisiyor = true;
        }
        Kaydet();
    }

    public void Sifirla()
    {
        _k.Calisiyor = false;
        _k.Duran = null;
        Kaydet();
    }

    public void DakikaDegistir(int fark)
    {
        if (_k.Calisiyor || _k.Tur != SayacTuru.GeriSayim) return;
        _k.GeriSayimDakika = Math.Clamp(_k.GeriSayimDakika + fark, 1, EnFazlaDakika);
        _k.Duran = null;
        Kaydet();
    }

    /// <summary>Pomodoroda sıradaki bölüme geçer; yarım bırakılan odak bitmiş sayılmaz.</summary>
    public void Atla()
    {
        if (_k.Tur == SayacTuru.Pomodoro) Sonraki(tamamlandi: false);
    }

    /// <returns>Süre dolduysa gösterilecek ileti, dolmadıysa null.</returns>
    public string? Denetle()
    {
        if (!_k.Calisiyor || _k.Tur == SayacTuru.Kronometre || _simdi() < _k.An) return null;
        if (_k.Tur == SayacTuru.GeriSayim) { Sifirla(); return Dil.C("Süre doldu"); }
        var odakti = _k.Asama == PomodoroAsamasi.Odak;
        // Sıradaki bölüm kendiliğinden başlamaz: bilgisayar uyumuş veya kullanıcı kalkmış olabilir.
        Sonraki(tamamlandi: true);
        return !odakti ? Dil.C("Mola bitti, odaklanma zamanı") : _k.Asama == PomodoroAsamasi.UzunMola ? Dil.C("Odak bitti, uzun mola zamanı") : Dil.C("Odak bitti, mola zamanı");
    }

    /// <param name="yukari">Geri sayımda 24:59,3 "25:00" görünür, böylece 00:00 ancak süre bitince yazılır.</param>
    public static string Bicim(TimeSpan t, bool yukari)
    {
        var sn = (long)(yukari ? Math.Ceiling(t.TotalSeconds) : Math.Floor(t.TotalSeconds));
        return sn >= 3600 ? $"{sn / 3600}:{sn / 60 % 60:00}:{sn % 60:00}" : $"{sn / 60:00}:{sn % 60:00}";
    }

    private void Sonraki(bool tamamlandi)
    {
        if (_k.Asama == PomodoroAsamasi.Odak)
        {
            if (tamamlandi) _k.BitenOdak++;
            _k.Asama = tamamlandi && _k.BitenOdak % UzunMolaSikligi == 0 ? PomodoroAsamasi.UzunMola : PomodoroAsamasi.KisaMola;
        }
        else _k.Asama = PomodoroAsamasi.Odak;
        Sifirla();
    }

    private void Kaydet()
    {
        try { Dosya.AtomikYaz(_dosya, JsonSerializer.Serialize(_k)); }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { }
    }

    private static Kayit Oku(string dosya)
    {
        try
        {
            if (!File.Exists(dosya) || JsonSerializer.Deserialize<Kayit>(File.ReadAllText(dosya)) is not { } k) return new();
            k.GeriSayimDakika = Math.Clamp(k.GeriSayimDakika, 1, EnFazlaDakika);
            return Enum.IsDefined(k.Tur) && Enum.IsDefined(k.Asama) ? k : new();
        }
        catch (Exception h) when (h is JsonException or IOException or UnauthorizedAccessException) { return new(); }
    }
}
