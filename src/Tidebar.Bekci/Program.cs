using System.ComponentModel;
using System.Diagnostics;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using Tidebar.Core;
using Tidebar.Core.Bekci;
using Tidebar.Native;

namespace Tidebar.Bekci;

/// <summary>
/// Arayüzü gözeten küçük süreç. Görev çubuğunu yalnızca bu süreç gizler; arayüz kapanır, çöker veya donarsa geri getirir.
/// </summary>
internal sealed partial class Program : IBekciEylemleri
{
    private static readonly long BaglantiBekleme = (long)TimeSpan.FromSeconds(20).TotalMilliseconds;

    private readonly Gunluk _gunluk = new(Yollar.Varsayilan.GunlukDosyasi("bekci"));
    private readonly GorevCubugu _cubuk = new(Yollar.Varsayilan.GorevCubuguDurumu);
    private readonly IletiDongusu _dongu = new(BekciProtokolu.NabizAraligi);
    private readonly BekciMantigi _mantik;
    private Process? _uygulama;
    private StreamWriter? _yazici;
    private long _baslangic;
    private long _baglantiSonu;

    private Program() =>
        _mantik = new BekciMantigi(this, new CokmeSayaci(Yollar.Varsayilan.CokmeDosyasi), _dongu.KisayolVar);

    private static void Main(string[] args)
    {
        if (args is ["--nobet", var kurulum])
        {
            new GuncellemeNobeti(kurulum, new Gunluk(Yollar.Varsayilan.GunlukDosyasi("nobetci"))).Calistir();
            return;
        }

        using var kilit = new Mutex(true, BekciProtokolu.BekciKilidi, out var ilk);
        if (ilk) new Program().Calistir();
    }

    private void Calistir()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, o) =>
        {
            _gunluk.Yaz($"Bekçi hatası: {o.ExceptionObject}");
            _cubuk.GeriGetir();
        };

        // Önceki çalışma yarıda kaldıysa çubuk gizli olabilir.
        Masaustu.GeriAl(Yollar.Varsayilan.GeciciDurum);
        if (File.Exists(Yollar.Varsayilan.GorevCubuguDurumu)) _cubuk.GeriGetir();
        if (!_dongu.KisayolVar) _gunluk.Yaz("Acil çıkış kısayolu alınamadı, görev çubuğu gizlenmeyecek.");

        _baglantiSonu = Environment.TickCount64 + BaglantiBekleme;
        _dongu.Kisayol = () => { _gunluk.Yaz("Acil çıkış kullanıldı."); _mantik.AcilCikis(); };
        _dongu.CubukGorundu = _mantik.CubukGorundu;
        _dongu.Tik = () =>
        {
            if (_uygulama is not null) _mantik.Tik();
            else if (Environment.TickCount64 > _baglantiSonu) BekcidenCik();
        };
        new Thread(KanaliDinle) { IsBackground = true, Name = "Kanal" }.Start();
        _dongu.Calistir();
        _cubuk.GeriGetir();
        Masaustu.GeriAl(Yollar.Varsayilan.GeciciDurum);
    }

    private void KanaliDinle()
    {
        while (true)
        {
            try
            {
                using var kanal = new NamedPipeServerStream(BekciProtokolu.KanalAdi, PipeDirection.InOut, 1,
                    PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                kanal.WaitForConnection();
                if (!GetNamedPipeClientProcessId(kanal.SafePipeHandle, out var pid)) continue;

                using var okuyucu = new StreamReader(kanal, leaveOpen: true);
                var yazici = new StreamWriter(kanal, leaveOpen: true) { AutoFlush = true };
                _dongu.Gonder(() => UygulamaBaglandi((int)pid, yazici));
                while (okuyucu.ReadLine() is { } satir) _dongu.Gonder(() => _mantik.IletiGeldi(satir));
                _dongu.Gonder(() => { if (_yazici == yazici) _yazici = null; });
            }
            catch (IOException) { Thread.Sleep(200); }
        }
    }

    private void UygulamaBaglandi(int pid, StreamWriter yazici)
    {
        _yazici = yazici;
        if (_uygulama?.Id != pid)
        {
            try
            {
                var surec = Process.GetProcessById(pid);
                _uygulama = surec;
                _baslangic = Environment.TickCount64;
                surec.Exited += (_, _) => _dongu.Gonder(() => UygulamaBitti(surec));
                surec.EnableRaisingEvents = true;
            }
            catch (ArgumentException) { return; }
        }
        Yaz(_dongu.KisayolVar ? BekciProtokolu.Hazir : BekciProtokolu.KisayolYok);
    }

    private void UygulamaBitti(Process surec)
    {
        if (_uygulama != surec) return;
        _uygulama = null;
        Masaustu.GeriAl(Yollar.Varsayilan.GeciciDurum);
        _baglantiSonu = Environment.TickCount64 + BaglantiBekleme;
        _mantik.UygulamaBitti(TimeSpan.FromMilliseconds(Environment.TickCount64 - _baslangic));
    }

    private void Yaz(string ileti)
    {
        try { _yazici?.WriteLine(ileti); }
        catch (Exception h) when (h is IOException or ObjectDisposedException) { }
    }

    public void CubuguGizle() => _cubuk.Gizle();

    public void CubuguGeriGetir() => _cubuk.GeriGetir();

    public void UygulamayiBaslat(bool guvenliMod)
    {
        _gunluk.Yaz($"Uygulama beklenmedik şekilde kapandı, yeniden başlatılıyor (güvenli mod: {guvenliMod}).");
        var yol = Path.Combine(AppContext.BaseDirectory, "TidebarApp.exe");
        try { Process.Start(new ProcessStartInfo(yol, guvenliMod ? "--guvenli-mod" : "--baslangic") { UseShellExecute = false })?.Dispose(); }
        catch (Win32Exception h) { _gunluk.Yaz($"Başlatılamadı: {h.Message}"); }
    }

    public void UygulamayiKapat()
    {
        if (_uygulama is not { } surec) return;
        try { if (!surec.HasExited) surec.Kill(); }
        catch (Exception h) when (h is InvalidOperationException or Win32Exception)
        {
            _gunluk.Yaz($"Uygulama kapatılamadı: {h.Message}");
        }
    }

    public void BekcidenCik() => _dongu.Bitir();

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetNamedPipeClientProcessId(SafePipeHandle kanal, out uint pid);
}
