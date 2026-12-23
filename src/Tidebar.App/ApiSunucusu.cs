using System.IO;
using System.IO.Pipes;
using Tidebar.Core;
using Tidebar.Core.Api;

namespace Tidebar.App;

/// <summary>Yerel API sunucusu. Ayarlardan açılmadıkça kanal hiç oluşturulmaz.</summary>
/// <param name="calistir">Arayüz iş parçacığında çalışır; anahtarı doğrulanmış isteği yürütür.</param>
public sealed class ApiSunucusu(EslesmeDefteri defter, Gunluk gunluk, Func<ApiIstegi, Task<ApiYaniti>> calistir) : IDisposable
{
    private static readonly TimeSpan IstekSuresi = TimeSpan.FromSeconds(5);
    /// <summary>Gemini yanıtı uzun sürebilir; okuma süresinden ayrı tutulur.</summary>
    private static readonly TimeSpan YanitSuresi = TimeSpan.FromSeconds(75);
    /// <summary>Uzun süren bir Gemini işi diğer komutları bekletmesin.</summary>
    private const int Dinleyici = 3;
    private CancellationTokenSource? _iptal;

    public bool Acik
    {
        get => _iptal is not null;
        set
        {
            if (value == Acik) return;
            if (value)
            {
                _iptal = new CancellationTokenSource();
                var iptal = _iptal.Token;
                for (var i = 0; i < Dinleyici; i++) _ = Task.Run(() => Dinle(iptal));
            }
            else
            {
                _iptal!.Cancel();
                _iptal = null;
            }
        }
    }

    public void Dispose() => Acik = false;

    private async Task Dinle(CancellationToken iptal)
    {
        while (!iptal.IsCancellationRequested)
        {
            try
            {
                await using var kanal = new NamedPipeServerStream(ApiProtokolu.KanalAdi, PipeDirection.InOut, NamedPipeServerStream.MaxAllowedServerInstances,
                    PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                await kanal.WaitForConnectionAsync(iptal);
                using var sure = CancellationTokenSource.CreateLinkedTokenSource(iptal);
                sure.CancelAfter(IstekSuresi);
                var satir = await ApiProtokolu.SatirOku(kanal, sure.Token);
                sure.CancelAfter(YanitSuresi);
                var yanit = satir is null || ApiProtokolu.Oku<ApiIstegi>(satir) is not { Komut: not null } istek
                    ? new ApiYaniti(false, Dil.C("İstek anlaşılamadı."))
                    : await Yanitla(istek);
                await ApiProtokolu.SatirYaz(kanal, ApiProtokolu.Yaz(yanit), sure.Token);
                kanal.WaitForPipeDrain();
            }
            catch (OperationCanceledException) { }
            // Tek bir bozuk istek dinlemeyi bitirmesin.
            catch (Exception h)
            {
                gunluk.Yaz($"Yerel API: {h.Message}");
                try { await Task.Delay(1000, iptal); } catch (OperationCanceledException) { }
            }
        }
    }

    private async Task<ApiYaniti> Yanitla(ApiIstegi istek)
    {
        if (istek.Komut == ApiProtokolu.Eslestir)
            return defter.Eslestir(istek.Metin ?? "") is { } anahtar
                ? new ApiYaniti(true, anahtar)
                : new ApiYaniti(false, Dil.C("Kod yanlış veya süresi dolmuş. Tidebar ayarlarından yeni kod al."));
        if (!defter.Gecerli(istek.Anahtar ?? "")) return new ApiYaniti(false, Dil.C("Eşleştirme gerekli: tidebar eslestir <kod>"));
        return await calistir(istek);
    }
}
