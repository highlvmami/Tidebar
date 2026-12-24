using System.Globalization;
using System.Text.Json;

namespace Tidebar.Core;

public sealed class YapilacakIs
{
    public string Metin { get; set; } = "";
    public bool Bitti { get; set; }
}

public sealed class OnemliGun
{
    public string Ad { get; set; } = "";
    public DateOnly Tarih { get; set; }
}

/// <summary>Hızlı not, yapılacaklar ve ders/sınav günleri. Her değişiklikte diske yazılır.</summary>
public sealed class Notlar
{
    public const int EnFazlaIs = 100, EnUzunIs = 200;

    private sealed class Kayit
    {
        public string Not { get; set; } = "";
        public List<YapilacakIs> Isler { get; set; } = [];
        public List<OnemliGun> Gunler { get; set; } = [];
    }

    private readonly string _dosya;
    private readonly Kayit _k;

    public Notlar(string dosya)
    {
        _dosya = dosya;
        _k = Oku(dosya);
    }

    /// <summary>Not, görev veya gün değişti. Başka yerden eklenince açık sekme de yenilensin.</summary>
    public event Action? Degisti;

    public string Not => _k.Not;
    public IReadOnlyList<YapilacakIs> Isler => _k.Isler;
    public IReadOnlyList<OnemliGun> Gunler => _k.Gunler;

    /// <returns>Diske yazılamadıysa false.</returns>
    public bool NotYaz(string metin)
    {
        if (_k.Not == metin) return true;
        _k.Not = metin;
        return Kaydet();
    }

    /// <summary>Notun sonuna yeni satır olarak ekler.</summary>
    public bool NotaEkle(string metin)
    {
        metin = metin.Trim();
        return metin.Length > 0 && NotYaz(_k.Not.Trim().Length == 0 ? metin : _k.Not.TrimEnd() + "\n" + metin);
    }

    public bool IsEkle(string metin)
    {
        metin = metin.Trim();
        if (metin.Length == 0 || _k.Isler.Count >= EnFazlaIs) return false;
        _k.Isler.Add(new YapilacakIs { Metin = metin.Length > EnUzunIs ? metin[..EnUzunIs] : metin });
        return Kaydet();
    }

    public void IsCevir(YapilacakIs i) { i.Bitti = !i.Bitti; Kaydet(); }
    public void IsSil(YapilacakIs i) { if (_k.Isler.Remove(i)) Kaydet(); }

    public bool GunEkle(string ad, DateOnly tarih)
    {
        ad = ad.Trim();
        if (ad.Length == 0 || _k.Gunler.Count >= EnFazlaIs) return false;
        _k.Gunler.Add(new OnemliGun { Ad = ad.Length > EnUzunIs ? ad[..EnUzunIs] : ad, Tarih = tarih });
        _k.Gunler.Sort((a, b) => a.Tarih.CompareTo(b.Tarih));
        return Kaydet();
    }

    public void GunSil(OnemliGun g) { if (_k.Gunler.Remove(g)) Kaydet(); }

    /// <summary>Listelere dışarıdan işlenen değişiklikleri yazar.</summary>
    public bool Yenile() => Kaydet();

    /// <summary>"15.6", "15.06.2027" veya "15 haziran" yazılabilir. Yılı yazılmayan ve geçmiş kalan gün gelecek yıla sayılır.</summary>
    public static DateOnly? TarihOku(string metin, DateOnly bugun)
    {
        metin = metin.Trim().Replace('/', '.').Replace('-', '.');
        return TarihOku(metin, bugun, CultureInfo.GetCultureInfo("tr-TR")) ?? TarihOku(metin, bugun, CultureInfo.InvariantCulture);
    }

    private static DateOnly? TarihOku(string metin, DateOnly bugun, CultureInfo tr)
    {
        if (DateOnly.TryParseExact(metin, ["d.M.yyyy", "d.M.yy", "d MMMM yyyy", "d MMM yyyy"], tr, DateTimeStyles.None, out var t)) return t;
        // Artık yılın 29 Şubat'ı da tanınsın diye önce bu yıl, sonra gelecek yıl denenir.
        foreach (var yil in (int[])[bugun.Year, bugun.Year + 1])
            if (DateOnly.TryParseExact($"{metin} {yil}", ["d.M yyyy", "d MMMM yyyy", "d MMM yyyy"], tr, DateTimeStyles.None, out t) && t >= bugun) return t;
        return null;
    }

    public static string Kalan(DateOnly tarih, DateOnly bugun) => (tarih.DayNumber - bugun.DayNumber) switch
    {
        0 => Dil.C("Bugün"),
        1 => Dil.C("Yarın"),
        < 0 => Dil.C("Geçti"),
        var g => Dil.B($"{g} gün"),
    };

    private bool Kaydet()
    {
        bool oldu;
        try { Dosya.AtomikYaz(_dosya, JsonSerializer.Serialize(_k)); oldu = true; }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { oldu = false; }
        Degisti?.Invoke();
        return oldu;
    }

    private static Kayit Oku(string dosya)
    {
        try
        {
            if (!File.Exists(dosya)) return new();
            var k = JsonSerializer.Deserialize<Kayit>(File.ReadAllText(dosya));
            if (k is { Not: not null, Isler: not null, Gunler: not null }) return k;
        }
        catch (JsonException) { }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { return new(); }
        // Okunamayan notların üstüne yazılmasın, yanında dursun.
        try { File.Move(dosya, dosya + ".bozuk", overwrite: true); }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { }
        return new();
    }
}
