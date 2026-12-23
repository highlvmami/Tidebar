using System.Globalization;
using System.IO;
using Tidebar.App.Pencereler;
using Tidebar.Core;
using Tidebar.Core.YapayZeka;

namespace Tidebar.App.YapayZeka;

internal sealed record GunlukSatiri(string Saat, string Kim, string Is, string Ayrinti);

/// <summary>Panelin gösterdiği her şey. Claude kayıtları arka planda okunur.</summary>
internal sealed class PanelModeli : Bildiren
{
    private const int EnFazlaSatir = 40;
    private const double AzSinir = 20;
    private static readonly CultureInfo Tr = Dil.Kultur;
    private static readonly string ClaudeKlasoru = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude");

    private readonly GeminiHizmeti _gemini;
    private readonly ClaudeKullanimi _claude = new(Path.Combine(ClaudeKlasoru, "projects"));
    private readonly ClaudeBagi _bag = BagOlustur();
    private IReadOnlyList<ClaudeOturumu> _oturumlar = [];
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
    public string BesSaatYazisi => Yaz(BesSaat);
    public string HaftaYazisi => Yaz(Hafta);
    /// <summary>Kulpta ve ipucunda görünen tek satır.</summary>
    public string Ozet => string.Join("\n", new[] { BesSaatVar ? Dil.B($"5 saatlik limit: %{BesSaatKalan:0} kaldı") : "", HaftaVar ? Dil.B($"Haftalık limit: %{HaftaKalan:0} kaldı") : "" }.Where(x => x.Length > 0));
    public double BesSaatKalan => Kalan(BesSaat);
    public double HaftaKalan => Kalan(Hafta);
    public string LimitNotu { get; private set; } = "";
    public bool Baglanabilir { get; private set; }

    public string ClaudeBugun { get; private set; } = "Okunuyor...";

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
        if (_okunuyor) return;
        _okunuyor = true;
        try
        {
            LimitleriOku();
            Bildir("");
            var simdi = DateTime.Now;
            _oturumlar = await Task.Run(() => _claude.Bugun(simdi));
            _okundu = true;
            ClaudeBugun = !_claude.Var ? Dil.C("Bu bilgisayarda Claude Code kaydı yok")
                : _oturumlar.Count == 0 ? Dil.C("Bugün kullanım yok")
                : Dil.B($"Bugün {Kisa(_oturumlar.Sum(o => o.Token))} token, önbellekten {Kisa(_oturumlar.Sum(o => o.Onbellek))}");
            GunluguKur();
            Bildir("");
        }
        finally { _okunuyor = false; }
    }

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
        var claude = _oturumlar.Select(o => (o.Son, new GunlukSatiri(Saat(o.Son), "Claude", o.Ad, $"{Kisa(o.Token)} token")));
        var gemini = _gemini.Gunluk.Kayitlar.Select(k => (k.Zaman, new GunlukSatiri(Saat(k.Zaman), "Gemini",
            k.Nereden == "komut" ? Dil.B($"{k.Is} (komut satırı)") : k.Is, k.Hata.Length > 0 ? k.Hata : $"{Kisa(k.Girdi + k.Cikti)} token")));
        Gunluk = [.. claude.Concat(gemini).OrderByDescending(x => x.Item1).Take(EnFazlaSatir).Select(x => x.Item2)];
    }

    private static string Saat(DateTime z) => z.ToString(z.Date == DateTime.Today ? "HH:mm" : "d MMM", Tr);

    private static string Yaz(LimitPenceresi? l) =>
        l is null ? "" : Dil.B($"{(l.Sifirlanma.Date == DateTime.Today ? l.Sifirlanma.ToString("HH:mm", Tr) : l.Sifirlanma.ToString("d MMM HH:mm", Tr))} sıfırlanır");

    private static double Kalan(LimitPenceresi? l) => l is null ? 0 : Math.Clamp(100 - l.Yuzde, 0, 100);

    private static string Kisa(long s) => s switch
    {
        >= 1_000_000 => Dil.B($"{s / 1e6:0.#} milyon"),
        >= 1_000 => Dil.B($"{s / 1e3:0.#} bin"),
        _ => s.ToString(Tr),
    };
}
