namespace Tidebar.Core;

public enum AcilisDuzeyi { Olculmedi, Dusuk, Orta, Yuksek }

public sealed record AcilisOlcusu(string Kimlik, double IslemciSn, double DiskMb);

public sealed class AcilisVerisi
{
    public DateTime? Zaman { get; set; }
    /// <summary>Oturum açıldıktan kaç saniye sonra ölçüldüğü.</summary>
    public int Saniye { get; set; }
    public List<AcilisOlcusu> Olculer { get; set; } = [];
}

/// <summary>Windows'la başlayan programların açılışa yükü. Sınırlar Görev Yöneticisi'ndekilerle aynıdır.</summary>
public static class AcilisYuku
{
    public static AcilisDuzeyi Duzey(AcilisOlcusu? o) => o is null ? AcilisDuzeyi.Olculmedi
        : o.IslemciSn > 1 || o.DiskMb > 3 ? AcilisDuzeyi.Yuksek : o.IslemciSn >= 0.3 || o.DiskMb >= 0.3 ? AcilisDuzeyi.Orta : AcilisDuzeyi.Dusuk;

    /// <summary>Run kaydındaki komuttan programın yolunu ayırır. Güncelleyici başka programı açıyorsa onun adı da döner.</summary>
    public static (string Yol, string? Acilan) Coz(string komut)
    {
        komut = Environment.ExpandEnvironmentVariables(komut).Trim();
        string yol, kalan;
        if (komut.StartsWith('"') && komut.IndexOf('"', 1) is > 0 and var s) (yol, kalan) = (komut[1..s], komut[(s + 1)..]);
        else
        {
            // Tırnaksız yolda boşluk olabilir: ".exe" sonuna kadar yoldur.
            var i = komut.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
            var b = i > 0 ? i + 4 : komut.IndexOf(' ') is > 0 and var x ? x : komut.Length;
            (yol, kalan) = (komut[..b], komut[b..]);
        }
        var p = kalan.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var a = Array.FindIndex(p, x => x.Equals("--processStart", StringComparison.OrdinalIgnoreCase));
        return (yol, a >= 0 && a + 1 < p.Length ? p[a + 1].Trim('"') : null);
    }

    /// <summary>Çalışan süreç bu başlangıç kaydına mı ait: aynı dosya, aynı klasör ağacı veya güncelleyicinin açtığı program.</summary>
    public static bool Ait(string yol, string? acilan, string surec, string windows)
    {
        if (surec.Equals(yol, StringComparison.OrdinalIgnoreCase)) return true;
        if (Path.GetDirectoryName(yol) is not { Length: > 3 } k || k.StartsWith(windows, StringComparison.OrdinalIgnoreCase)) return false;
        if (acilan is not null) return surec.StartsWith(k + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) && Path.GetFileName(surec).Equals(Path.GetFileName(acilan), StringComparison.OrdinalIgnoreCase);
        // Program Files gibi ortak klasörde duran program bütün programları üstüne almasın.
        return k.Count(c => c == Path.DirectorySeparatorChar) >= 2 && surec.StartsWith(k + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }
}
