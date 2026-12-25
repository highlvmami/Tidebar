using System.Runtime.InteropServices;

namespace Tidebar.Native;

/// <param name="Yol">Uygulamanın dosyası veya shell:AppsFolder\ kimliği. Aynı uygulamanın pencereleri aynı yolu taşır.</param>
public sealed record AcikPencere(nint Tutamac, string Baslik, string Yol);

/// <summary>Görev çubuğunda görünecek pencereleri listeler ve değişiklikleri bildirir. Süreçlere yalnızca dosya yolunu sormak için bakar.</summary>
public sealed unsafe partial class AcikPencereler : IDisposable
{
    private const uint EVENT_SYSTEM_FOREGROUND = 3, EVENT_SYSTEM_MINIMIZESTART = 0x16, EVENT_SYSTEM_MINIMIZEEND = 0x17,
        EVENT_OBJECT_CREATE = 0x8000, EVENT_OBJECT_HIDE = 0x8003, EVENT_OBJECT_CLOAKED = 0x8017, EVENT_OBJECT_UNCLOAKED = 0x8018;

    // Birden çok dinleyici olabilir; Windows kancası bir kez kurulur ve olay hepsine iletilir.
    private static readonly List<AcikPencereler> s_dinleyenler = [];
    private static readonly List<nint> s_kancalar = [];
    // Bir kerelik listeler de aynı yolları kullanır; her yeni süreç için sistemin süreç listesi okunur ve bu pahalıdır.
    [ThreadStatic] private static Dictionary<uint, string?>? s_yollar;
    [ThreadStatic] private static long s_sonListe;
    private const long YolOmru = 30_000;
    private readonly Func<IReadOnlySet<string>> _oyunlar;

    /// <summary>Oluşturan iş parçacığının ileti döngüsü olmalıdır.</summary>
    /// <param name="dinle">Yalnızca bir kez listelemek için false.</param>
    public AcikPencereler(Func<IReadOnlySet<string>> oyunlar, bool dinle = true)
    {
        _oyunlar = oyunlar;
        if (!dinle) return;
        s_dinleyenler.Add(this);
        if (s_kancalar.Count > 0) return;
        foreach (var (ilk, son) in ((uint, uint)[])[(EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_FOREGROUND), (EVENT_SYSTEM_MINIMIZESTART, EVENT_SYSTEM_MINIMIZEEND),
                     (EVENT_OBJECT_CREATE, EVENT_OBJECT_HIDE), (EVENT_OBJECT_CLOAKED, EVENT_OBJECT_UNCLOAKED)])
            s_kancalar.Add(SetWinEventHook(ilk, son, 0, &OlayGeldi, 0, 0, 2 /* kendi sürecimiz hariç */));
    }

    /// <summary>Sık gelebilir; dinleyen taraf biriktirip işlemelidir.</summary>
    public event Action? Degisti;

    public void Dispose()
    {
        if (!s_dinleyenler.Remove(this) || s_dinleyenler.Count > 0) return;
        foreach (var k in s_kancalar) UnhookWinEvent(k);
        s_kancalar.Clear();
    }

    public List<AcikPencere> Listele()
    {
        var tutamaclar = new List<nint>();
        var g = GCHandle.Alloc(tutamaclar);
        try { EnumWindows(&Topla, GCHandle.ToIntPtr(g)); }
        finally { g.Free(); }

        var yollar = Yollar();
        var sonuc = new List<AcikPencere>();
        var gorulen = new HashSet<uint>();
        foreach (var p in tutamaclar)
            if (Oku(p, yollar, out var pid) is { } acik) { gorulen.Add(pid); sonuc.Add(acik); }
            else if (pid != 0) gorulen.Add(pid);
        foreach (var pid in yollar.Keys.Where(k => !gorulen.Contains(k)).ToList()) yollar.Remove(pid);
        return sonuc;
    }

    /// <summary>Öndeki pencere listede görünecek türdense bilgisi. Bütün listeyi çıkarmaktan çok ucuzdur.</summary>
    public AcikPencere? OndekiPencere() => GetForegroundWindow() is var p and not 0 ? Oku(p, Yollar(), out _) : null;

    private static Dictionary<uint, string?> Yollar()
    {
        // Uzun süre bakılmadıysa süreç numaraları başkasına geçmiş olabilir.
        var simdi = Environment.TickCount64;
        if (s_yollar is null || simdi - s_sonListe > YolOmru) s_yollar = [];
        s_sonListe = simdi;
        return s_yollar;
    }

    /// <param name="pid">Pencere listeye uygun türdeyse süreci, değilse 0.</param>
    private AcikPencere? Oku(nint p, Dictionary<uint, string?> yollar, out uint pid)
    {
        pid = 0;
        if (!GorevCubugundaGorunur(p) || Baslik(p) is not { Length: > 0 } baslik) return null;
        GetWindowThreadProcessId(p, out var surec);
        if (surec == Environment.ProcessId) return null;
        pid = surec;
        if (SinifAdi(p) == "ApplicationFrameWindow") return Kabuk.PencereKimligi(p) is { } kimlik ? new(p, baslik, Kabuk.UygulamaOneki + kimlik) : null;
        return SurecYolu(surec, yollar) is { } yol ? new(p, baslik, yol) : null;
    }

    /// <summary>Pencerenin sürecinin şimdiye kadar harcadığı işlemci süresi. Yalnızca listelenen pencereler için çağrılır; oyunlar listede yoktur.</summary>
    public static TimeSpan? IslemciSuresi(nint pencere)
    {
        GetWindowThreadProcessId(pencere, out var pid);
        var s = OpenProcess(0x1000, false, pid);
        if (s == 0) return null;
        try { return GetProcessTimes(s, out _, out _, out var c, out var k) ? TimeSpan.FromTicks(c + k) : null; }
        finally { CloseHandle(s); }
    }
    [LibraryImport("kernel32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool GetProcessTimes(nint s, out long a, out long b, out long cekirdek, out long kullanici);

    public static nint Ondeki() => GetForegroundWindow();

    public static void OneGetir(nint p)
    {
        if (IsIconic(p)) ShowWindow(p, 9);
        SetForegroundWindow(p);
    }

    public static void Kucult(nint p) => ShowWindow(p, 6);

    public static void Kapat(nint p) => PostMessageW(p, 0x10, 0, 0);

    /// <summary>Öndeki normal pencere verilen alanın üstüne geliyor mu.</summary>
    public static bool OndekiOrtuyorMu(Dikdortgen alan)
    {
        var p = GetForegroundWindow();
        return p != 0 && p != GetShellWindow() && GorevCubugundaGorunur(p) && !IsIconic(p) && GetWindowRect(p, out var r)
            && r.Sol < alan.Sag && r.Sag > alan.Sol && r.Ust < alan.Alt && r.Alt > alan.Ust;
    }

    /// <summary>Alanın altında Tidebar'a ait olmayan görünür bir pencere var mı.</summary>
    public static bool PencereVarMi(Dikdortgen alan)
    {
        var l = new List<nint>();
        var g = GCHandle.Alloc(l);
        try { EnumWindows(&Topla, GCHandle.ToIntPtr(g)); }
        finally { g.Free(); }
        foreach (var p in l)
        {
            if (!GorevCubugundaGorunur(p) || IsIconic(p) || !GetWindowRect(p, out var r) || r.Sol >= alan.Sag || r.Sag <= alan.Sol || r.Ust >= alan.Alt || r.Alt <= alan.Ust) continue;
            GetWindowThreadProcessId(p, out var pid);
            if (pid != Environment.ProcessId) return true;
        }
        return false;
    }

    [UnmanagedCallersOnly]
    private static void OlayGeldi(nint kanca, uint olay, nint pencere, int nesne, int cocuk, uint ip, uint zaman)
    {
        if (nesne != 0 || cocuk != 0 || pencere == 0) return;
        if (GetAncestor(pencere, 2) == pencere || olay == EVENT_OBJECT_CREATE + 1) {
            foreach (var d in s_dinleyenler.ToArray()) d.Degisti?.Invoke();
        }
    }

    [UnmanagedCallersOnly]
    private static int Topla(nint p, nint veri)
    {
        ((List<nint>)GCHandle.FromIntPtr(veri).Target!).Add(p);
        return 1;
    }

    private static bool GorevCubugundaGorunur(nint p)
    {
        if (!IsWindowVisible(p)) return false;
        var ex = GetWindowLongPtrW(p, -20);
        if ((ex & 0x40000) == 0 && ((ex & 0x80) != 0 || (ex & 0x8000000) != 0 || GetWindow(p, 4) != 0)) return false;
        return DwmGetWindowAttribute(p, 14, out var gizli, 4) != 0 || gizli == 0;
    }

    private string? SurecYolu(uint pid, Dictionary<uint, string?> yollar)
    {
        if (yollar.TryGetValue(pid, out var yol)) return yol;
        // Hile korumalı oyunun sürecine bilgi sormak için bile dokunma.
        if (OrtamIzleyici.SurecAdi(pid) is not { } ad || _oyunlar().Contains(ad)) return yollar[pid] = null;
        var s = OpenProcess(0x1000, false, pid);
        if (s == 0) return yollar[pid] = null;
        try
        {
            var tampon = stackalloc char[1024];
            var boy = 1024u;
            return yollar[pid] = QueryFullProcessImageNameW(s, 0, tampon, ref boy) ? new string(tampon, 0, (int)boy) : null;
        }
        finally { CloseHandle(s); }
    }

    private static string Baslik(nint p)
    {
        var t = stackalloc char[256];
        return new string(t, 0, GetWindowTextW(p, t, 256));
    }

    private static string SinifAdi(nint p)
    {
        var t = stackalloc char[64];
        return new string(t, 0, GetClassNameW(p, t, 64));
    }

    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool EnumWindows(delegate* unmanaged<nint, nint, int> islem, nint veri);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool IsWindowVisible(nint p);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool IsIconic(nint p);
    [LibraryImport("user32.dll")] private static partial nint GetWindowLongPtrW(nint p, int dizin);
    [LibraryImport("user32.dll")] private static partial nint GetWindow(nint p, uint komut);
    [LibraryImport("user32.dll")] private static partial nint GetAncestor(nint p, uint tur);
    [LibraryImport("user32.dll")] private static partial nint GetForegroundWindow();
    [LibraryImport("user32.dll")] private static partial nint GetShellWindow();
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool SetForegroundWindow(nint p);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool ShowWindow(nint p, int komut);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool PostMessageW(nint p, uint ileti, nint w, nint l);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool GetWindowRect(nint p, out Dikdortgen r);
    [LibraryImport("user32.dll")] private static partial int GetWindowTextW(nint p, char* metin, int boy);
    [LibraryImport("user32.dll")] private static partial int GetClassNameW(nint p, char* metin, int boy);
    [LibraryImport("user32.dll")] private static partial uint GetWindowThreadProcessId(nint p, out uint pid);
    [LibraryImport("dwmapi.dll")] private static partial int DwmGetWindowAttribute(nint p, int oznitelik, out int deger, int boyut);
    [LibraryImport("kernel32.dll")] private static partial nint OpenProcess(uint erisim, [MarshalAs(UnmanagedType.Bool)] bool miras, uint pid);
    [LibraryImport("kernel32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool QueryFullProcessImageNameW(nint s, uint bayrak, char* ad, ref uint boy);
    [LibraryImport("kernel32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool CloseHandle(nint t);
    [LibraryImport("user32.dll")]
    private static partial nint SetWinEventHook(uint ilk, uint son, nint modul, delegate* unmanaged<nint, uint, nint, int, int, uint, uint, void> islem, uint pid, uint tid, uint bayrak);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool UnhookWinEvent(nint kanca);
}
