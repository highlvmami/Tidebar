using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Tidebar.Core.Api;

/// <summary>Eşleştirme kodu üretir ve verilen anahtarların yalnızca özetini saklar.</summary>
public sealed class EslesmeDefteri
{
    public static readonly TimeSpan KodOmru = TimeSpan.FromMinutes(5);
    private const int EnFazlaYanlis = 5;

    private readonly string _yol;
    private readonly Func<DateTime> _simdi;
    private readonly List<string> _ozetler;
    private readonly Lock _kilit = new();
    private string? _kod;
    private DateTime _kodSonu;
    private int _yanlis;

    public EslesmeDefteri(string yol, Func<DateTime>? simdi = null)
    {
        _yol = yol;
        _simdi = simdi ?? (() => DateTime.UtcNow);
        _ozetler = Oku(yol);
    }

    public int Sayi { get { lock (_kilit) return _ozetler.Count; } }

    /// <summary>Beş dakika geçerli, tek kullanımlık altı haneli kod.</summary>
    public string KodUret()
    {
        lock (_kilit)
        {
            _kod = RandomNumberGenerator.GetInt32(1_000_000).ToString("D6");
            _kodSonu = _simdi() + KodOmru;
            _yanlis = 0;
            return _kod;
        }
    }

    /// <returns>Kod doğruysa yeni anahtar, değilse null.</returns>
    public string? Eslestir(string kod)
    {
        lock (_kilit)
        {
            if (_kod is null || _simdi() > _kodSonu) { _kod = null; return null; }
            if (!Esit(kod.Trim(), _kod))
            {
                if (++_yanlis >= EnFazlaYanlis) _kod = null;
                return null;
            }
            _kod = null;
            var anahtar = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            _ozetler.Add(ApiProtokolu.Ozet(anahtar));
            Kaydet();
            return anahtar;
        }
    }

    public bool Gecerli(string anahtar)
    {
        var ozet = ApiProtokolu.Ozet(anahtar);
        lock (_kilit) return _ozetler.Exists(o => Esit(o, ozet));
    }

    public void HepsiniKaldir()
    {
        lock (_kilit) { _ozetler.Clear(); _kod = null; Kaydet(); }
    }

    private void Kaydet() => Dosya.AtomikYaz(_yol, JsonSerializer.Serialize(_ozetler));

    private static bool Esit(string a, string b) =>
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(a), Encoding.UTF8.GetBytes(b));

    private static List<string> Oku(string yol)
    {
        try { return File.Exists(yol) ? JsonSerializer.Deserialize<List<string>>(File.ReadAllText(yol)) ?? [] : []; }
        catch (Exception h) when (h is JsonException or IOException) { return []; }
    }
}
