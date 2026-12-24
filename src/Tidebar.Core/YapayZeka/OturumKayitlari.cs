namespace Tidebar.Core.YapayZeka;

/// <param name="Token">Yeni işlenen girdi ve yazılan çıktı. Önbellekten okunan ayrı tutulur, çünkü çok büyük ve ucuzdur.</param>
public sealed record AracOturumu(string Ad, DateTime Son, long Token, long Onbellek);

/// <summary>Bir günün toplamı.</summary>
public sealed record GunKullanimi(DateOnly Gun, long Token, long Onbellek, int Oturum);

/// <summary>
/// Bir yapay zekâ aracının bu bilgisayardaki satır satır JSON oturum kayıtlarını okur. Yalnızca sayıları, zamanı ve oturum adını alır;
/// konuşma metnine bakmaz. Dosyaların yalnızca yeni eklenen kısmı okunur.
/// </summary>
public abstract class OturumKayitlari(string klasor)
{
    /// <summary>Bundan eski günler tutulmaz.</summary>
    public const int EnCokGun = 30;

    protected sealed class Dosya
    {
        internal long Konum;
        internal readonly Dictionary<DateOnly, (long Token, long Onbellek, DateTime Son)> Gunler = [];
        public string Ad = "";
        /// <summary>Son yanıtın kimliği ve sayıları; aynı yanıt birden çok satıra bölününce ikinci kez toplanmaz.</summary>
        public string SonKimlik = "";
        public (DateTime Zaman, long Token, long Onbellek) SonYanit;
        /// <summary>Aracın kendi tuttuğu birikmiş toplam.</summary>
        public (long Girdi, long Onbellek, long Cikti) Birikmis;

        public void Ekle(DateTime zaman, long token, long onbellek)
        {
            var g = DateOnly.FromDateTime(zaman);
            var v = Gunler.GetValueOrDefault(g);
            Gunler[g] = (v.Token + token, v.Onbellek + onbellek, zaman > v.Son ? zaman : v.Son);
        }

        internal void Sifirla() { Gunler.Clear(); (Konum, SonKimlik, SonYanit, Birikmis) = (0, "", default, default); }
    }

    private readonly Lock _kilit = new();
    private readonly Dictionary<string, Dosya> _dosyalar = new(StringComparer.OrdinalIgnoreCase);

    public bool Var => Directory.Exists(klasor);

    /// <summary>Kayıt dosyalarına en son ne zaman yazıldığı.</summary>
    public DateTime SonYazma { get; private set; }

    /// <summary>Bugün çalışan oturumlar, yeniden eskiye.</summary>
    public IReadOnlyList<AracOturumu> Bugun(DateTime simdi)
    {
        lock (_kilit)
        {
            var bugun = DateOnly.FromDateTime(simdi);
            return [.. Oku(simdi, 1).Where(d => d.Gunler.ContainsKey(bugun)).Select(d => (d.Ad, G: d.Gunler[bugun]))
                .Select(x => new AracOturumu(x.Ad.Length > 0 ? x.Ad : Dil.C("Adsız oturum"), x.G.Son, x.G.Token, x.G.Onbellek)).OrderByDescending(o => o.Son)];
        }
    }

    /// <summary>Son günlerin toplamları, eskiden yeniye. Kullanılmayan gün sıfırdır.</summary>
    public IReadOnlyList<GunKullanimi> Gunler(DateTime simdi, int gun)
    {
        lock (_kilit)
        {
            var dosyalar = Oku(simdi, gun);
            var bugun = DateOnly.FromDateTime(simdi);
            return [.. Enumerable.Range(0, gun).Select(i => bugun.AddDays(i - gun + 1)).Select(g =>
            {
                var o = dosyalar.Where(d => d.Gunler.ContainsKey(g)).Select(d => d.Gunler[g]).ToList();
                return new GunKullanimi(g, o.Sum(x => x.Token), o.Sum(x => x.Onbellek), o.Count);
            })];
        }
    }

    /// <summary>Son günlerde kullanılan ayrı oturumların sayısı. Günler süren oturum bir kez sayılır.</summary>
    public int OturumSayisi(DateTime simdi, int gun)
    {
        var bas = DateOnly.FromDateTime(simdi).AddDays(1 - gun);
        lock (_kilit) return Oku(simdi, gun).Count(d => d.Gunler.Keys.Any(g => g >= bas));
    }

    private List<Dosya> Oku(DateTime simdi, int gun)
    {
        if (!Var) return [];
        var (l, bas) = (new List<Dosya>(), simdi.Date.AddDays(1 - gun));
        foreach (var yol in Directory.EnumerateFiles(klasor, "*.jsonl", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true }))
        {
            var yazma = File.GetLastWriteTime(yol);
            if (yazma > SonYazma) SonYazma = yazma;
            if (yazma < bas) continue;
            if (!_dosyalar.TryGetValue(yol, out var d)) _dosyalar[yol] = d = new Dosya();
            try { Ilerle(yol, d); }
            catch (Exception h) when (h is IOException or UnauthorizedAccessException) { continue; }
            foreach (var eski in d.Gunler.Keys.Where(g => g < DateOnly.FromDateTime(simdi).AddDays(-EnCokGun)).ToList()) d.Gunler.Remove(eski);
            l.Add(d);
        }
        return l;
    }

    private void Ilerle(string yol, Dosya d)
    {
        using var akis = new FileStream(yol, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        if (akis.Length < d.Konum) d.Sifirla();
        akis.Position = d.Konum;
        var satir = new MemoryStream();
        var tampon = new byte[1 << 16];
        int okunan;
        while ((okunan = akis.Read(tampon)) > 0)
        {
            var bas = 0;
            for (var son = Array.IndexOf(tampon, (byte)'\n', 0, okunan); son >= 0; son = Array.IndexOf(tampon, (byte)'\n', bas, okunan - bas))
            {
                satir.Write(tampon, bas, son - bas);
                // Yarım kalan son satır sonraki okumada baştan alınır.
                d.Konum += satir.Length + 1;
                Satir(satir.GetBuffer().AsMemory(0, (int)satir.Length), d);
                satir.SetLength(0);
                bas = son + 1;
            }
            satir.Write(tampon, bas, okunan - bas);
        }
    }

    /// <summary>Bir satırdan sayıları alır. Tanınmayan satır atlanır.</summary>
    protected abstract void Satir(ReadOnlyMemory<byte> satir, Dosya d);
}
