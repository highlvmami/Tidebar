namespace Tidebar.Core.Guncelleme;

public enum NobetKarari { Bekle, Baslat, GeriDon, Bitti }

/// <summary>
/// Güncellemeden sonra yeni sürümü izler. İki kez açılamaz veya açılıp yanıt vermezse eski sürüme dönülür.
/// Windows'a dokunmaz, testlerle denetlenir.
/// </summary>
public sealed class NobetMantigi
{
    public static readonly TimeSpan KurulumSuresi = TimeSpan.FromSeconds(60);
    public static readonly TimeSpan AcilisSuresi = TimeSpan.FromSeconds(15);
    public static readonly TimeSpan OnaySuresi = TimeSpan.FromMinutes(2);
    private const int EnFazlaBasarisiz = 2;

    private TimeSpan _durumBasi;
    private TimeSpan _izin = KurulumSuresi;
    private bool _vardi;
    private bool _dustu;
    private int _basarisiz;

    /// <param name="simdi">Nöbetin başından beri geçen süre.</param>
    /// <param name="calisiyor">Uygulama süreci var mı.</param>
    /// <param name="onaylandi">Yeni sürüm sağlam açıldığını bildirdi mi.</param>
    public NobetKarari Bak(TimeSpan simdi, bool calisiyor, bool onaylandi)
    {
        if (onaylandi) return NobetKarari.Bitti;
        if (calisiyor)
        {
            if (!_vardi) (_vardi, _dustu, _durumBasi) = (true, false, simdi);
            return simdi - _durumBasi > OnaySuresi ? NobetKarari.GeriDon : NobetKarari.Bekle;
        }

        if (_vardi)
        {
            (_vardi, _dustu, _durumBasi, _izin) = (false, true, simdi, AcilisSuresi);
            return Basarisiz(NobetKarari.Bekle);
        }
        if (simdi - _durumBasi <= _izin) return NobetKarari.Bekle;

        (_durumBasi, _izin) = (simdi, AcilisSuresi);
        // Çöktüğü zaten sayıldı ve kendi bekçisi de yeniden açmadı: bu kez biz açarız.
        if (_dustu) { _dustu = false; return NobetKarari.Baslat; }
        return Basarisiz(NobetKarari.Baslat);
    }

    private NobetKarari Basarisiz(NobetKarari degilse) => ++_basarisiz >= EnFazlaBasarisiz ? NobetKarari.GeriDon : degilse;
}
