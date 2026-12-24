using System.Globalization;
using System.IO;
using Tidebar.App.Pencereler;
using Tidebar.Core;
using Tidebar.Core.YapayZeka;

namespace Tidebar.App.YapayZeka;

internal enum AracTuru { Claude, Codex, Gemini }

internal sealed record GunlukSatiri(string Saat, string Kim, string Is, string Ayrinti, AracTuru Tur);

/// <param name="LimitYok">Limit bilinmiyorsa onun yerine yazılan kısa bilgi.</param>
internal sealed record Hizmet(AracTuru Tur, string Ad, bool Calisiyor, string Durum, LimitPenceresi? BesSaat, LimitPenceresi? Hafta, string LimitYok);

/// <param name="Adet">Oturum, Gemini'de istek sayısı.</param>
internal sealed record KullanimToplami(long Token, long Onbellek, int Adet);

/// <summary>Panelin gösterdiği her şey. Claude kayıtları arka planda okunur.</summary>
internal sealed class PanelModeli : Bildiren
{
    private const int EnFazlaSatir = 40;
    public const double AzSinir = 20;
    /// <summary>Kayıt dosyasına bu kadar yakın zamanda yazıldıysa araç çalışıyor sayılır.</summary>
    private static readonly TimeSpan CalismaPayi = TimeSpan.FromSeconds(90);
    private static readonly CultureInfo Tr = Dil.Kultur;
    private static readonly string ClaudeKlasoru = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude");

    private readonly GeminiHizmeti _gemini;
    private readonly ClaudeKullanimi _claude = new(Path.Combine(ClaudeKlasoru, "projects"));
    private readonly CodexKullanimi _codex = new(CodexKullanimi.VarsayilanKlasor);
    private readonly ClaudeBagi _bag = BagOlustur();
    private IReadOnlyList<AracOturumu> _oturumlar = [], _codexOturumlari = [];
    private IReadOnlyList<GunKullanimi>? _claudeGunleri, _codexGunleri;
    private readonly Dictionary<(AracTuru, int), int> _oturumSayilari = [];
    private bool _gunlerOkunuyor;
    private bool _okunuyor;
    private bool _okundu;

    private readonly Action? _komutuEslestir;
    public PanelModeli(GeminiHizmeti gemini, Action? komutuEslestir) => (_gemini, _komutuEslestir) = (gemini, komutuEslestir);

    public static ClaudeBagi BagOlustur() =>
        new(Path.Combine(ClaudeKlasoru, "settings.json"), Path.Combine(AppContext.BaseDirectory, "tidebar.exe"));

    public LimitPenceresi? BesSaat { get; private set; }
    public LimitPenceresi? Hafta { get; private set; }
    public bool BesSaatVar => BesSaat is not null;
    public bool HaftaVar => Hafta is not null;
    public bool LimitVar => BesSaatVar || HaftaVar;
    public string BesSaatYuzde => $"%{BesSaatKalan:0}";
    public string HaftaYuzde => $"%{HaftaKalan:0}";
    public bool BesSaatAz => BesSaat is not null && BesSaatKalan <= AzSinir;
    public bool HaftaAz => Hafta is not null && HaftaKalan <= AzSinir;
    /// <summary>Kulpta ve ipucunda görünen tek satır.</summary>
    public string Ozet => string.Join("\n", new[] { BesSaatVar ? Dil.B($"5 saatlik limit: %{BesSaatKalan:0} kaldı") : "", HaftaVar ? Dil.B($"Haftalık limit: %{HaftaKalan:0} kaldı") : "" }.Where(x => x.Length > 0));
    public double BesSaatKalan => Kalan(BesSaat);
    public double HaftaKalan => Kalan(Hafta);
    public string LimitNotu { get; private set; } = "";
    public bool Baglanabilir { get; private set; }

    /// <summary>Panelde satırı olan araçlar. Codex yalnızca bu bilgisayarda kaydı varsa görünür.</summary>
    public IEnumerable<Hizmet> Hizmetler
    {
        get
        {
            var simdi = DateTime.Now;
            bool Calisiyor(OturumKayitlari k) => simdi - k.SonYazma < CalismaPayi;
            yield return new(AracTuru.Claude, "Claude", Calisiyor(_claude), Calisiyor(_claude) ? Dil.C("Claude çalışıyor") : Bosta(_claude), BesSaat, Hafta, _claude.Var ? Dil.C("Limit henüz okunmadı") : Dil.C("Claude Code kurulu değil"));
            if (_codex.Var)
            {
                var l = _codex.Limitler?.Guncel(simdi);
                yield return new(AracTuru.Codex, "Codex", Calisiyor(_codex), Calisiyor(_codex) ? Dil.C("Codex çalışıyor") : Bosta(_codex), l?.BesSaat, l?.Hafta, Dil.C("Limit henüz okunmadı"));
            }
            yield return new(AracTuru.Gemini, "Gemini", _gemini.Calisiyor, _gemini.Calisiyor ? Dil.C("Gemini çalışıyor") : AnahtarVar ? Dil.C("Boşta") : Dil.C("Anahtar girilmedi"), GeminiLimiti?.BesSaat, GeminiLimiti?.Hafta, GeminiBugun);

            string Bosta(OturumKayitlari k) => k.SonYazma.Date == simdi.Date ? Dil.B($"Boşta, son iş {k.SonYazma:HH:mm}") : Dil.C("Boşta");
        }
    }

    /// <summary>Son günlerin toplamı. Kayıtlar daha okunmadıysa null.</summary>
    public KullanimToplami? Toplam(AracTuru tur, int gun)
    {
        if (tur == AracTuru.Gemini)
        {
            var g = Enumerable.Range(0, gun).Select(i => _gemini.Gunluk.Gun(DateTime.Today.AddDays(-i))).ToList();
            return new(g.Sum(x => x.Token), 0, g.Sum(x => x.Istek));
        }
        if (gun == 1)
        {
            var o = tur == AracTuru.Claude ? _oturumlar : _codexOturumlari;
            return _okundu ? new(o.Sum(x => x.Token), o.Sum(x => x.Onbellek), o.Count) : null;
        }
        var l = (tur == AracTuru.Claude ? _claudeGunleri : _codexGunleri)?.TakeLast(gun).ToList();
        return l is null ? null : new(l.Sum(x => x.Token), l.Sum(x => x.Onbellek), _oturumSayilari.GetValueOrDefault((tur, gun)));
    }

    /// <summary>Bütün araçların gün gün toplam tokenı, eskiden yeniye.</summary>
    public IReadOnlyList<(DateOnly Gun, long Token)> GunlukToplam(int gun) =>
        _claudeGunleri is not { } c || _codexGunleri is not { } x ? []
        : [.. c.Zip(x).TakeLast(gun).Select(g => (g.First.Gun, g.First.Token + g.Second.Token + _gemini.Gunluk.Gun(g.First.Gun.ToDateTime(default)).Token))];

    /// <summary>Son otuz günü okur. İlk okuma uzun sürebilir, sonra yalnızca yeni satırlar okunur.</summary>
    public async Task GunleriYukle()
    {
        if (_gunlerOkunuyor) return;
        _gunlerOkunuyor = true;
        try
        {
            var simdi = DateTime.Now;
            var (claude, codex, sayilar) = await Task.Run(() =>
            {
                var s = new List<(AracTuru Tur, int Gun, int Sayi)>();
                foreach (var gun in (int[])[7, OturumKayitlari.EnCokGun])
                {
                    s.Add((AracTuru.Claude, gun, _claude.OturumSayisi(simdi, gun)));
                    s.Add((AracTuru.Codex, gun, _codex.OturumSayisi(simdi, gun)));
                }
                return (_claude.Gunler(simdi, OturumKayitlari.EnCokGun), _codex.Gunler(simdi, OturumKayitlari.EnCokGun), s);
            });
            (_claudeGunleri, _codexGunleri) = (claude, codex);
            foreach (var x in sayilar) _oturumSayilari[(x.Tur, x.Gun)] = x.Sayi;
            Bildir("");
        }
        finally { _gunlerOkunuyor = false; }
    }

    public bool AnahtarVar => _gemini.AnahtarVar;
    public bool AnahtarYok => !AnahtarVar;
    public string GeminiBugun
    {
        get
        {
            var (istek, token) = _gemini.Gunluk.Gun(DateTime.Now);
            return istek == 0 ? Dil.C("Bugün istek yok") : Dil.B($"Bugün {istek} istek, {Kisa(token)} token");
        }
    }

    public IReadOnlyList<GunlukSatiri> Gunluk { get; private set; } = [];
    public bool GunlukBos => _okundu && Gunluk.Count == 0;

    private ClaudeLimitleri? GeminiLimiti { get; set; }
    public string GeminiNotu => GeminiSorgu.Var
        ? Dil.C("Kalan limit, Antigravity'de açık olan Google hesabından okunur. Buraya girdiğin anahtarla sorulanlar bu limitten düşmez.")
        : Dil.C("Google, API anahtarı için kalan kotayı vermiyor. Google'ın Antigravity komut satırı aracını kurup hesabınla girersen kalan limit burada görünür.");

    /// <summary>Panel açıkken çağrılır, arka planda araç çalıştırılmaz.</summary>
    private async Task GeminiLimitiniYenile()
    {
        if (!await GeminiSorgu.Oku()) return;
        LimitleriOku();
        Bildir("");
    }

    /// <summary>Yalnızca limitleri tazeler; oturum kayıtlarına bakmaz.</summary>
    public async Task LimitYenile()
    {
        LimitleriOku();
        Bildir("");
        if (!await ClaudeSorgu.Oku()) return;
        LimitleriOku();
        Bildir("");
    }

    /// <summary>Son sorudan sonra bu bilgisayarda Claude Code çalıştı mı.</summary>
    public Task<bool> ClaudeCalisti(DateTime beri) => Task.Run(() =>
    {
        try { return _claude.Var && Directory.EnumerateFiles(Path.Combine(ClaudeKlasoru, "projects"), "*.jsonl", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true }).Any(f => File.GetLastWriteTime(f) > beri); }
        catch (IOException) { return false; }
    });

    public async Task Yenile()
    {
        _ = LimitYenile();
        _ = GeminiLimitiniYenile();
        if (_okunuyor) return;
        _okunuyor = true;
        try
        {
            LimitleriOku();
            Bildir("");
            var simdi = DateTime.Now;
            (_oturumlar, _codexOturumlari) = await Task.Run(() => (_claude.Bugun(simdi), _codex.Bugun(simdi)));
            if (_claudeGunleri is not null) await GunleriYukle();
            _okundu = true;
            GunluguKur();
            Bildir("");
        }
        finally { _okunuyor = false; }
    }

    public string CodexNotu => _codex.Var ? Dil.C("Token sayısı ve kalan limit, Codex'in bu bilgisayardaki kayıtlarından okunur.") : Dil.C("Bu bilgisayarda Codex kaydı yok. Codex'i kurup bir kez kullanınca satırı kendiliğinden çıkar.");

    public string AnahtarNotu { get; private set; } = Dil.C("Google AI Studio'dan aldığın ücretsiz API anahtarını yapıştır. Anahtar bu bilgisayarda şifreli saklanır.");

    public void AnahtarYaz(string anahtar)
    {
        if (!_gemini.AnahtarYaz(anahtar)) AnahtarNotu = Dil.C("Bu metin anahtara benzemiyor veya kaydedilemedi. Anahtarı baştan sona kopyalayıp yeniden yapıştır.");
        Bildir("");
    }

    public void AnahtarSil() { _gemini.AnahtarSil(); Bildir(""); }

    public void ClaudeBagla()
    {
        try
        {
            _bag.Bagla();
            LimitleriOku();
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { LimitNotu = Dil.C("Claude Code ayar dosyasına yazılamadı, bir şey değişmedi."); }
        Bildir("");
    }

    public async Task<(bool Tamam, string Metin)> Calistir(GeminiIsi i, string metin)
    {
        var sonuc = await _gemini.Calistir(i, metin, "panel");
        GunluguKur();
        Bildir("");
        return sonuc;
    }

    public string HaberNotu { get; private set; } = "";
    public string HaberDugmesi { get; private set; } = "";
    public bool HaberKurulabilir { get; private set; }

    /// <summary>Claude Code haberlerini açar veya kapatır.</summary>
    public void ClaudeHaber()
    {
        try
        {
            if (_bag.HaberVar() == true) _bag.HaberKaldir();
            else if (_bag.HaberKur()) _komutuEslestir?.Invoke();
            LimitleriOku();
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException or InvalidOperationException) { HaberNotu = Dil.C("Claude Code ayar dosyasına yazılamadı."); }
        Bildir("");
    }

    private void LimitleriOku()
    {
        var haber = _bag.HaberVar();
        HaberKurulabilir = _claude.Var && haber is not null;
        HaberDugmesi = haber == true ? Dil.C("Haberleri kapat") : Dil.C("Bitince haber ver");
        HaberNotu = !HaberKurulabilir ? "" : haber == true ? Dil.C("Claude Code işini bitirince veya onay bekleyince adada görünür.")
            : Dil.C("Claude Code bitince veya onay bekleyince adada haber verebilir. Ayar dosyasına iki kanca ekler ve Tidebar'ın yerel API'sini açar, önce yedek alır.");
        var kayit = ClaudeLimitleri.Oku(Yollar.Varsayilan.ClaudeLimitleri);
        var l = kayit?.Guncel(DateTime.Now);
        GeminiLimiti = GeminiSorgu.Var ? GeminiSorgu.Kayit()?.Guncel(DateTime.Now) : null;
        BesSaat = l?.BesSaat;
        Hafta = l?.Hafta;
        var bag = _bag.Durum();
        Baglanabilir = _claude.Var && bag == ClaudeBagDurumu.Yok && !ClaudeSorgu.Var;
        LimitNotu = LimitVar ? Dil.B($"Son bilgi: {kayit!.Okundu.ToString("d MMM HH:mm", Tr)}") : ClaudeSorgu.Var ? Dil.C("Kalan limit Claude Code'dan soruluyor. Görünmezse terminalde bir kez claude yazıp giriş yap.") : bag switch
        {
            ClaudeBagDurumu.Yok => Dil.C("Üyelik limitinden ne kadar kaldığını görmek için Claude Code'a bağla. Ayar dosyasına bir durum satırı ekler, önce yedek alır."),
            ClaudeBagDurumu.BaskaSatirVar => Dil.C("Claude Code'da başka bir durum satırı kullanıyorsun, ona dokunulmadı. Limitler bu yüzden görünmüyor."),
            ClaudeBagDurumu.Okunamadi => Dil.C("Claude Code ayar dosyası okunamadı, limitler görünmüyor."),
            _ => Dil.C("Bağlı. Limitler, terminalde açılan Claude Code ilk yanıtını verince görünür."),
        };
    }

    private void GunluguKur()
    {
        static IEnumerable<(DateTime, GunlukSatiri)> Satirlar(IEnumerable<AracOturumu> l, AracTuru tur, string kim) =>
            l.Select(o => (o.Son, new GunlukSatiri(Saat(o.Son), kim, o.Ad, Dil.B($"{Kisa(o.Token)} token"), tur)));
        var claude = Satirlar(_oturumlar, AracTuru.Claude, "Claude").Concat(Satirlar(_codexOturumlari, AracTuru.Codex, "Codex"));
        var gemini = _gemini.Gunluk.Kayitlar.Select(k => (k.Zaman, new GunlukSatiri(Saat(k.Zaman), "Gemini",
            k.Nereden == "komut" ? Dil.B($"{k.Is} (komut satırı)") : k.Is, k.Hata.Length > 0 ? k.Hata : Dil.B($"{Kisa(k.Girdi + k.Cikti)} token"), AracTuru.Gemini)));
        Gunluk = [.. claude.Concat(gemini).OrderByDescending(x => x.Item1).Take(EnFazlaSatir).Select(x => x.Item2)];
    }

    private static string Saat(DateTime z) => z.ToString(z.Date == DateTime.Today ? "HH:mm" : "d MMM", Tr);

    private static double Kalan(LimitPenceresi? l) => l?.Kalan ?? 0;

    public static string Kisa(long s) => s switch
    {
        >= 1_000_000 => Dil.B($"{s / 1e6:0.#} milyon"),
        >= 1_000 => Dil.B($"{s / 1e3:0.#} bin"),
        _ => s.ToString(Tr),
    };
}
