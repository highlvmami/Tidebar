using System.IO;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using Tidebar.App.Ada;
using Tidebar.App.Ortam;
using Tidebar.App.Yan;
using Tidebar.Core;
using Tidebar.Core.Modul;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Moduller;

/// <summary>Ayar, not ve görevleri kullanıcının seçtiği bulut klasörü üzerinden eşitler. Klasör seçilmediyse hiçbir şey yapmaz.</summary>
internal sealed class EsitlemeModulu(Baglam baglam) : IModul
{
    private readonly DispatcherTimer _gecikme = new() { Interval = TimeSpan.FromSeconds(3) };
    private readonly Dispatcher _dongu = Dispatcher.CurrentDispatcher;
    private FileSystemWatcher? _izleyen;
    private Func<IEnumerable<Komut.Komut>>? _komutlar;
    private string _klasor = "";
    private bool _mesgul, _yeniden, _calisiyor;
    private int _dakika;

    public DateTime? Son { get; private set; }
    public string? Hata { get; private set; }
    public IReadOnlyList<(string Ad, DateTime Zaman)> Otekiler { get; private set; } = [];
    public event Action? Degisti;

    public void Baslat()
    {
        _calisiyor = true;
        baglam.Esitleme = this;
        _gecikme.Tick += Vakti;
        baglam.Ayarlar.Degisti += AyarDegisti;
        baglam.KomutKaynaklari.Add(_komutlar = () => [new("esitleme", Dil.C("İki bilgisayarı eşitle"), "\uE895", () => AracPenceresi.Goster(() => new EsitlemePenceresi(baglam)))]);
        KlasorBagla();
    }

    public void Durdur()
    {
        _calisiyor = false;
        baglam.Ayarlar.Degisti -= AyarDegisti;
        _gecikme.Tick -= Vakti;
        Birak();
        baglam.KomutKaynaklari.Remove(_komutlar!);
        baglam.Esitleme = null;
    }

    private void KlasorBagla()
    {
        Birak();
        _klasor = baglam.Ayarlar.Simdiki.EsitlemeKlasoru;
        (Son, Hata, Otekiler) = (null, null, []);
        if (_klasor.Length == 0) { Degisti?.Invoke(); return; }
        baglam.Yan.Degisti += Planla;
        baglam.Notlar.Degisti += Planla;
        baglam.Defter.Degisti += Planla;
        Saat.Dakika += Dakika;
        Izle();
        Planla();
    }

    private void Izle()
    {
        try
        {
            _izleyen = new FileSystemWatcher(_klasor, Esitleme.Onek + "*" + Esitleme.Uzanti) { NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName };
            _izleyen.Changed += DosyaDegisti;
            _izleyen.Created += DosyaDegisti;
            _izleyen.Renamed += DosyaDegisti;
            _izleyen.EnableRaisingEvents = true;
        }
        // Klasör o an yoksa dakikalık bakış yeniden dener.
        catch (Exception h) when (h is ArgumentException or IOException) { _izleyen?.Dispose(); _izleyen = null; }
    }

    private void DosyaDegisti(object s, FileSystemEventArgs e) { if (e.Name?.Contains(DosyaKimligi) != true) _dongu.InvokeAsync(Planla); }

    private void Birak()
    {
        _gecikme.Stop();
        _izleyen?.Dispose();
        _izleyen = null;
        Saat.Dakika -= Dakika;
        baglam.Yan.Degisti -= Planla;
        baglam.Notlar.Degisti -= Planla;
        baglam.Defter.Degisti -= Planla;
    }

    private void AyarDegisti() { if (baglam.Ayarlar.Simdiki.EsitlemeKlasoru != _klasor) KlasorBagla(); else Planla(); }
    private void Dakika() { if (++_dakika % 5 != 0) return; if (_izleyen is null) Izle(); Planla(); }
    private void Planla() { if (_klasor.Length == 0 || !_calisiyor) return; _gecikme.Stop(); _gecikme.Start(); }
    private void Vakti(object? s, EventArgs e) { _gecikme.Stop(); _ = Esitle(); }

    private string DosyaKimligi => _durum?.Makine ?? "\0";
    private EsitDurumu? _durum;

    /// <summary>Gizlilikle ilgili ve bilgisayara bağlı modüller varsayılan olarak kapalıdır; onlar eşitlenmez.</summary>
    private HashSet<string> Moduller => [.. baglam.Moduller!.Tanimlar.Where(t => t.VarsayilanAcik && t.Kimlik is not ("esitleme" or "gorev-cubugu")).Select(t => t.Kimlik)];

    public async Task Esitle()
    {
        if (_klasor.Length == 0) return;
        if (_mesgul) { _yeniden = true; return; }
        _mesgul = true;
        var klasor = _klasor;
        try
        {
            var yerel = Yollar.Varsayilan.EsitlemeDurumu;
            // Bulut klasöründeki dosya o an indiriliyor olabilir; arayüz beklemesin.
            var (durum, otekiler) = await Task.Run(() =>
            {
                if (!Directory.Exists(klasor)) throw new DirectoryNotFoundException();
                var d = File.Exists(yerel) ? Esitleme.Oku(File.ReadAllText(yerel)) : null;
                var l = new List<EsitDurumu>();
                foreach (var f in new DirectoryInfo(klasor).EnumerateFiles(Esitleme.Onek + "*" + Esitleme.Uzanti))
                {
                    try { if (f.Length <= Esitleme.EnBuyuk && Esitleme.Oku(File.ReadAllText(f.FullName)) is { } o && o.Makine != d?.Makine) l.Add(o); }
                    catch (Exception h) when (h is IOException or UnauthorizedAccessException) { }
                }
                return (d, l);
            });
            if (klasor != _klasor || !_calisiyor) return;
            var ilk = durum is null;
            _durum = durum ??= new EsitDurumu { Makine = Guid.NewGuid().ToString("N")[..12] };
            durum.Ad = Environment.MachineName;
            var veri = new EsitVerisi(baglam.Ayarlar.Simdiki, baglam.Notlar, baglam.Yan.Veri, baglam.Defter.Veri);
            var (once, moduller, kopyalar) = (Esitleme.Yaz(durum), Moduller, new List<string>());
            var geri = Esitleme.Isaretle(durum, Esitleme.Topla(veri, moduller), DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), katil: ilk && otekiler.Count > 0);
            List<string> degisen = [.. geri, .. otekiler.SelectMany(o => Esitleme.Birlestir(durum, o, kopyalar))];
            if (ilk && otekiler.Count > 0) YedekAl();
            if (degisen.Count > 0 || kopyalar.Count > 0) Isle(veri, durum, degisen.Distinct().ToList(), kopyalar, moduller);
            if (Esitleme.Yaz(durum) != once || ilk || !File.Exists(Path.Combine(klasor, DosyaAdi(durum))))
            {
                durum.Zaman = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                var metin = Esitleme.Yaz(durum);
                await Task.Run(() => { Dosya.AtomikYaz(yerel, metin); BulutaYaz(Path.Combine(klasor, DosyaAdi(durum)), metin); });
            }
            Otekiler = [.. otekiler.DistinctBy(o => o.Makine).Select(o => (o.Ad, DateTimeOffset.FromUnixTimeMilliseconds(Math.Clamp(o.Zaman, 0, 253402300799999)).LocalDateTime))];
            (Son, Hata) = (DateTime.Now, null);
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { Hata = h is DirectoryNotFoundException ? Dil.C("Klasör bulunamadı. Bulut programı açık mı?") : Dil.C("Klasöre yazılamadı veya okunamadı, birazdan yeniden denenecek."); }
        finally
        {
            _mesgul = false;
            if (_yeniden) { _yeniden = false; Planla(); }
            Degisti?.Invoke();
        }
    }

    private static string DosyaAdi(EsitDurumu d) => Esitleme.Onek + d.Makine + Esitleme.Uzanti;

    /// <summary>Geçici dosya buluta gitmesin diye önce yerelde yazılır.</summary>
    private static void BulutaYaz(string yol, string metin)
    {
        var gecici = Yollar.Varsayilan.EsitlemeDurumu + ".gonder";
        File.WriteAllText(gecici, metin);
        File.Copy(gecici, yol, overwrite: true);
        File.Delete(gecici);
    }

    private void Isle(EsitVerisi veri, EsitDurumu durum, List<string> degisen, List<string> kopyalar, HashSet<string> moduller)
    {
        Esitleme.Uygula(veri, durum, degisen, moduller);
        foreach (var k in kopyalar) baglam.Defter.Veri.Notlar.Add(new DefterNotu { Metin = Dil.B($"# Eşitleme kopyası {DateTime.Now:d MMMM HH:mm}") + "\n" + k, Degisti = DateTime.Now });
        bool Var(params string[] onekler) => degisen.Exists(d => onekler.Any(o => d.StartsWith(o, StringComparison.Ordinal) || d.StartsWith("sira/" + o, StringComparison.Ordinal)));
        if (Var("defter/") || kopyalar.Count > 0) baglam.Defter.Degistir(_ => { });
        if (Var("is/", "gun/")) baglam.Notlar.Yenile();
        if (Var("yan/", "kanban/", "yapiskan/", "plan/", "aliskanlik/", "liste/")) baglam.Yan.Degistir(_ => { });
        if (Var("ayar/", "modul/"))
        {
            baglam.Ayarlar.Degistir(_ => { });
            if (Var("ayar/Ada", "ayar/HapEki", "ayar/SaatYuzu")) baglam.SekmeleriYenile();
            baglam.OlayBildir("tema");
        }
        baglam.VerilerYenilendiBildir();
        if (kopyalar.Count > 0) baglam.AdadaGoster(new AdaIletisi(Dil.C("Aynı not iki bilgisayarda değişmiş, eskisi not defterinde kopya oldu"), "\uE895"));
    }

    /// <summary>Başka bilgisayarın ayarları ilk kez gelmeden önce buradakiler ayrı klasöre kopyalanır.</summary>
    private void YedekAl()
    {
        var hedef = Path.Combine(Yollar.Varsayilan.EsitlemeYedekleri, DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss"));
        Directory.CreateDirectory(hedef);
        Yedek.Al(baglam.Ayarlar, baglam.Yan, Path.Combine(hedef, "Tidebar.tidebar"));
        foreach (var d in (string[])[Yollar.Varsayilan.Notlar, Yollar.Varsayilan.NotDefteri]) if (File.Exists(d)) File.Copy(d, Path.Combine(hedef, Path.GetFileName(d)), overwrite: true);
    }
}

internal sealed class EsitlemePenceresi : AracPenceresi
{
    private readonly Baglam _b;

    public EsitlemePenceresi(Baglam b) : base(Dil.C("İki bilgisayarı eşitle"), 580, 560)
    {
        _b = b;
        Yaz();
        if (b.Esitleme is not { } e) return;
        e.Degisti += Yaz;
        Closed += (_, _) => e.Degisti -= Yaz;
    }

    private void Yaz()
    {
        var klasor = _b.Ayarlar.Simdiki.EsitlemeKlasoru;
        Liste.Children.Clear();
        Liste.Children.Add(Yazi(Dil.C("İki bilgisayarı eşitle"), 18, kalin: true));
        Liste.Children.Add(Uzun(Dil.C("Ayarların, notların, görevlerin, kanban kartların ve alışkanlıkların OneDrive veya Google Drive gibi bir klasör üzerinden iki bilgisayarda aynı kalır. Öteki bilgisayarda da aynı klasörü seç."), soluk: true));
        if (klasor.Length == 0)
        {
            Liste.Children.Add(Uzun(Dil.C("Klasörde başka bir bilgisayar varsa onun ayarları buraya gelir, notların ve görevlerin birleşir. Buradakilerin önce yedeği alınır.")));
            Liste.Children.Add(Uzun(Dil.C("Notların klasörde şifresiz durur; klasörü başkasıyla paylaşma. Erişim anahtarları, dosya yolları, kısayollar ve kamera gibi izinler klasöre yazılmaz."), soluk: true));
            Liste.Children.Add(Sarmal(Dugme(Dil.C("Klasör seç"), Sec)));
            return;
        }
        var e = _b.Esitleme;
        var durum = e?.Hata ?? (e?.Son is { } s ? Dil.B($"Son eşitleme {s:HH:mm}") : Dil.C("Eşitleniyor..."));
        var kart = Dikey(Uzun(klasor), Yazi(durum, soluk: true));
        foreach (var (ad, zaman) in e?.Otekiler ?? []) kart.Children.Add(Yazi(Dil.B($"{ad}, son değişikliği {zaman:d MMMM HH:mm}")));
        if (e is { Son: not null, Otekiler.Count: 0 }) kart.Children.Add(Uzun(Dil.C("Klasörde henüz başka bilgisayar yok. Öteki bilgisayarda da bu klasörü seç."), soluk: true));
        Liste.Children.Add(Kart(kart));
        Liste.Children.Add(Sarmal(
            Dugme(Dil.C("Şimdi eşitle"), () => _ = _b.Esitleme?.Esitle()),
            Dugme(Dil.C("Başka klasör"), Sec),
            Dugme(Dil.C("Eşitlemeyi durdur"), () => { _b.Ayarlar.Degistir(a => a.EsitlemeKlasoru = ""); Yaz(); })));
        Liste.Children.Add(Uzun(Dil.C("Durdurunca buradaki ve klasördeki veriler silinmez."), soluk: true));
    }

    private void Sec()
    {
        var d = new OpenFolderDialog { Title = Dil.C("Eşitleme klasörü"), InitialDirectory = Environment.GetEnvironmentVariable("OneDrive") ?? "" };
        if (d.ShowDialog(this) != true) return;
        // Başka klasöre geçince orası yeni bir katılıştır.
        if (_b.Ayarlar.Simdiki.EsitlemeKlasoru != d.FolderName)
            try { File.Delete(Yollar.Varsayilan.EsitlemeDurumu); } catch (Exception h) when (h is IOException or UnauthorizedAccessException) { }
        _b.Ayarlar.Degistir(a => a.EsitlemeKlasoru = d.FolderName);
        Yaz();
    }
}
