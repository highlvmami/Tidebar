using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Windows.Threading;
using Tidebar.Core;
using Tidebar.Core.Bekci;
using Tidebar.Native;

namespace Tidebar.App;

/// <summary>Bekçiyi başlatır, nabız gönderir ve bekçi ölürse çubuğu geri getirip bekçiyi yeniden başlatır.</summary>
public sealed class BekciBaglantisi : IDisposable
{
    private readonly Dispatcher _arayuz = Dispatcher.CurrentDispatcher;
    private readonly DispatcherTimer _nabiz;
    private readonly Gunluk _gunluk;
    private readonly TaskCompletionSource<bool> _ilkYanit = new();
    private readonly CancellationTokenSource _iptal = new();
    private StreamWriter? _yazici;
    private bool _gizle;

    public BekciBaglantisi(Gunluk gunluk)
    {
        _gunluk = gunluk;
        // Nabız arayüz iş parçacığından gider: arayüz donarsa nabız da durur.
        _nabiz = new DispatcherTimer(BekciProtokolu.NabizAraligi, DispatcherPriority.Normal, (_, _) => Yaz(BekciProtokolu.Nabiz), _arayuz);
        _ = Task.Run(Dongu);
    }

    /// <summary>Bekçi acil çıkış kısayolunu aldıysa true.</summary>
    public Task<bool> IlkYanit => _ilkYanit.Task;

    public bool KisayolVar => _ilkYanit.Task is { IsCompletedSuccessfully: true, Result: true };

    public void CubuguGizle(bool gizle)
    {
        _gizle = gizle;
        Yaz(gizle ? BekciProtokolu.Gizle : BekciProtokolu.Goster);
    }

    public void Dispose()
    {
        if (_iptal.IsCancellationRequested) return;
        _nabiz.Stop();
        Yaz(BekciProtokolu.Kapaniyor);
        _iptal.Cancel();
    }

    private async Task Dongu()
    {
        for (var deneme = 0; !_iptal.IsCancellationRequested; deneme++)
        {
            try
            {
                if (!BekciVar()) BekciyiBaslat();
                using var kanal = new NamedPipeClientStream(".", BekciProtokolu.KanalAdi, PipeDirection.InOut,
                    PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                await kanal.ConnectAsync(5000, _iptal.Token);
                using var okuyucu = new StreamReader(kanal, leaveOpen: true);
                var yazici = new StreamWriter(kanal, leaveOpen: true) { AutoFlush = true };
                var yanit = await okuyucu.ReadLineAsync(_iptal.Token);
                await _arayuz.InvokeAsync(() =>
                {
                    _yazici = yazici;
                    _ilkYanit.TrySetResult(yanit == BekciProtokolu.Hazir);
                    if (_gizle) Yaz(BekciProtokolu.Gizle);
                });
                deneme = 0;
                while (await okuyucu.ReadLineAsync(_iptal.Token) is not null) { }
            }
            catch (OperationCanceledException) { return; }
            catch (Exception h) when (h is IOException or TimeoutException or UnauthorizedAccessException or Win32Exception)
            {
                _gunluk.Yaz($"Bekçi bağlantısı: {h.Message}");
            }

            if (_iptal.IsCancellationRequested) return;
            await _arayuz.InvokeAsync(() => _yazici = null);
            // Bekçi yokken çubuk gizli kalmasın.
            if (File.Exists(Yollar.Varsayilan.GorevCubuguDurumu))
                new GorevCubugu(Yollar.Varsayilan.GorevCubuguDurumu).GeriGetir();
            if (deneme == 3) _ilkYanit.TrySetResult(false);
            await Task.Delay(TimeSpan.FromSeconds(Math.Min(1 + deneme * 5, 60)));
        }
    }

    private void Yaz(string ileti)
    {
        try { _yazici?.WriteLine(ileti); }
        catch (Exception h) when (h is IOException or ObjectDisposedException) { _yazici = null; }
    }

    private static bool BekciVar()
    {
        if (!Mutex.TryOpenExisting(BekciProtokolu.BekciKilidi, out var kilit)) return false;
        kilit.Dispose();
        return true;
    }

    private static void BekciyiBaslat() =>
        Process.Start(new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory, "Tidebar.Bekci.exe"))
        {
            UseShellExecute = false,
        })?.Dispose();
}
