using System.IO.Pipes;
using System.Text;
using Tidebar.Core;
using Tidebar.Core.Api;
using Tidebar.Core.YapayZeka;
using Tidebar.Native;

Console.OutputEncoding = Encoding.UTF8;
if (Console.IsInputRedirected) Console.InputEncoding = Encoding.UTF8;
var anahtarYolu = Yollar.Varsayilan.KomutAnahtari;

if (args.Length == 0 || args[0] is "-h" or "--help" or "yardim")
{
    Console.WriteLine($"""
        tidebar {UygulamaBilgisi.Surum}

          tidebar eslestir <kod>   Tidebar ayarlarındaki kodla bu bilgisayarı eşleştirir
          tidebar ada "merhaba"    Adada kısa bir ileti gösterir
          tidebar durum            Sürümü ve çalışan modülleri yazar
          tidebar ayarlar          Ayarlar penceresini açar
          tidebar gemini "soru"    Gemini'ye sorar, yanıtı yazar. Sonuna - eklersen standart girdiyi de gönderir

        Yerel API varsayılan olarak kapalıdır, Tidebar ayarlarından açılır.
        """);
    return args.Length == 0 ? 2 : 0;
}

var komut = args[0].ToLowerInvariant();
if (komut == ClaudeBagi.Komut) return DurumSatiri();
if (komut is not (ApiProtokolu.Eslestir or ApiProtokolu.Ada or ApiProtokolu.Durum or ApiProtokolu.AyarlariAc or ApiProtokolu.Gemini))
    return Hata($"Bilinmeyen komut: {args[0]}. Komutlar için: tidebar yardim");
var gemini = komut == ApiProtokolu.Gemini;
var girdiden = gemini && args is [_, .., "-"];
var metin = string.Join(' ', args.Skip(1).SkipLast(girdiden ? 1 : 0));
if (girdiden) metin += "\n\n" + Console.In.ReadToEnd();
if (metin.Length > GeminiProtokolu.EnUzunMetin) return Hata($"Metin çok uzun, en fazla {GeminiProtokolu.EnUzunMetin} karakter gönderilebilir.");
if (komut is ApiProtokolu.Eslestir or ApiProtokolu.Ada or ApiProtokolu.Gemini && metin.Trim().Length == 0) return Hata("Eksik bilgi. Komutlar için: tidebar yardim");

var gonderilecek = komut == ApiProtokolu.Eslestir ? "" : AnahtarOku();
ApiYaniti? yanit;
try
{
    using var sure = new CancellationTokenSource(TimeSpan.FromSeconds(gemini ? 150 : 8));
    await using var kanal = new NamedPipeClientStream(".", ApiProtokolu.KanalAdi, PipeDirection.InOut,
        PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
    await kanal.ConnectAsync(gemini ? 70_000 : 2000, sure.Token);
    var istek = new ApiIstegi(komut, gemini ? metin : ApiProtokolu.Temizle(metin), gonderilecek);
    await ApiProtokolu.SatirYaz(kanal, ApiProtokolu.Yaz(istek), sure.Token);
    var satir = await ApiProtokolu.SatirOku(kanal, sure.Token);
    yanit = satir is null ? null : ApiProtokolu.Oku<ApiYaniti>(satir);
}
catch (Exception h) when (h is TimeoutException or IOException or OperationCanceledException or UnauthorizedAccessException)
{
    return Hata("Tidebar'a bağlanılamadı. Tidebar açık mı, ayarlarda yerel API açık mı?");
}

if (yanit is null) return Hata("Tidebar yanıt vermedi.");
if (!yanit.Tamam) return Hata(yanit.Ileti);
if (komut == ApiProtokolu.Eslestir)
{
    AnahtarYaz(yanit.Ileti);
    Console.WriteLine("Eşleştirildi.");
}
else if (yanit.Ileti.Length > 0) Console.WriteLine(yanit.Ileti);
return 0;

string AnahtarOku()
{
    if (!File.Exists(anahtarYolu)) return "";
    return Dpapi.Coz(File.ReadAllBytes(anahtarYolu)) is { } acik ? Encoding.UTF8.GetString(acik) : "";
}

void AnahtarYaz(string anahtar)
{
    Directory.CreateDirectory(Path.GetDirectoryName(anahtarYolu)!);
    File.WriteAllBytes(anahtarYolu, Dpapi.Sifrele(Encoding.UTF8.GetBytes(anahtar)));
}

// Claude Code durum satırını çizerken bu komutu çalıştırır: yalnızca limitler saklanır, kısa özet yazılır.
static int DurumSatiri()
{
    if (!Console.IsInputRedirected) return Hata("Bu komutu Claude Code kendisi çalıştırır.");
    if (ClaudeLimitleri.DurumSatirindan(Console.In.ReadToEnd(), DateTime.Now) is not { } l) return 0;
    try { l.Yaz(Yollar.Varsayilan.ClaudeLimitleri); }
    catch (Exception h) when (h is IOException or UnauthorizedAccessException) { }
    Console.WriteLine(l.Ozet());
    return 0;
}

static int Hata(string ileti)
{
    Console.Error.WriteLine(ileti);
    return 1;
}
