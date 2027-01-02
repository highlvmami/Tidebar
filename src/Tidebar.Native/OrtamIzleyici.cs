using System.Runtime.InteropServices;

namespace Tidebar.Native;

/// <summary>
/// Öndeki pencereyi izler: tam ekran mı, hile korumalı bir oyun açık mı. Oyunun sürecine erişmez,
/// yalnızca Windows'un verdiği süreç adları listesine bakar.
/// </summary>
public sealed unsafe partial class OrtamIzleyici : IDisposable
{
    private const uint EVENT_SYSTEM_FOREGROUND = 3;
    private const int SurecTaramaTiki = 3;
    private static OrtamIzleyici? s_tek;

    private readonly Func<IReadOnlySet<string>> _oyunlar;
    private readonly nint _kanca;
    private readonly SynchronizationContext? _dongu = SynchronizationContext.Current;
    private int _tik;
    private bool _bekleyen;

    /// <summary>Oluşturan iş parçacığının ileti döngüsü olmalıdır.</summary>
    public OrtamIzleyici(Func<IReadOnlySet<string>> oyunlar)
    {
        _oyunlar = oyunlar;
        s_tek = this;
        _kanca = SetWinEventHook(EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_FOREGROUND, 0, &OnPencereDegisti, 0, 0, 0);
    }

    /// <summary>Üstünde tam ekran pencere olan monitör, yoksa 0.</summary>
    public nint TamEkran { get; private set; }

    /// <summary>Tidebar'ın bütün ekranı kaplayan kendi penceresi; öndeyken o ekran tam ekran sayılır.</summary>
    public static nint KendiTamEkrani { get; set; }

    public bool OyunVar { get; private set; }

    public event Action? Degisti;

    /// <summary>Öndeki pencere değişti veya 2 saniyelik denetim yapıldı.</summary>
    public event Action? Tiklandi;

    /// <summary>2 saniyede bir çağrılır: aynı pencerenin sonradan tam ekran olmasını ve oyunun açılıp kapanmasını yakalar.</summary>
    public void Tik()
    {
        Bak(surecleriTara: _tik++ % SurecTaramaTiki == 0);
        Tiklandi?.Invoke();
    }

    public void Dispose()
    {
        UnhookWinEvent(_kanca);
        if (s_tek == this) s_tek = null;
    }

    private void Bak(bool surecleriTara)
    {
        var tamEkran = TamEkranMonitoru();
        var oyun = surecleriTara ? OyunCalisiyor(_oyunlar()) : OyunVar;
        if (tamEkran == TamEkran && oyun == OyunVar) return;
        (TamEkran, OyunVar) = (tamEkran, oyun);
        Degisti?.Invoke();
    }

    [UnmanagedCallersOnly]
    private static void OnPencereDegisti(nint kanca, uint olay, nint pencere, int nesne, int cocuk, uint ip, uint zaman)
    {
        if (s_tek is not { _bekleyen: false, _dongu: { } dongu } ben) return;
        // Buradan hata sızarsa Windows süreci anında kapatır. Asıl iş ileti döngüsünde yapılır, hatayı orada modül koruması yakalar.
        ben._bekleyen = true;
        dongu.Post(static o =>
        {
            var b = (OrtamIzleyici)o!;
            b._bekleyen = false;
            if (s_tek != b) return;
            b.Bak(surecleriTara: true);
            b.Tiklandi?.Invoke();
        }, ben);
    }

    private static nint TamEkranMonitoru()
    {
        var p = GetForegroundWindow();
        if (p == 0 || p == GetShellWindow() || Baslikli(p)) return 0;
        GetWindowThreadProcessId(p, out var pid);
        if (pid == Environment.ProcessId) return p == KendiTamEkrani ? Ekran.PencereninEkrani(p) : 0;
        var ad = stackalloc char[64];
        var sinif = new string(ad, 0, GetClassNameW(p, ad, 64));
        if (sinif is "WorkerW" or "Progman" or "XamlExplorerHostIslandWindow" or "Windows.UI.Core.CoreWindow") return 0;
        if (!GetWindowRect(p, out var r)) return 0;
        var monitor = Ekran.PencereninEkrani(p);
        foreach (var e in Ekran.Hepsi())
            if (e.Tutamac == monitor && r.Sol <= e.Alan.Sol && r.Ust <= e.Alan.Ust && r.Sag >= e.Alan.Sag && r.Alt >= e.Alan.Alt)
                return monitor;
        return 0;
    }

    // Başlık çubuğu olan pencere ekranı kaplasa da tam ekran değildir; elle büyütülen pencere kenarlarıyla ekranı aşabilir.
    private static bool Baslikli(nint p) => (GetWindowLongPtrW(p, -16) & 0x00C00000) == 0x00C00000;

    /// <summary>Süreç listesinin anlık görüntüsünden yalnızca adlara bakar, hiçbir süreci açmaz.</summary>
    public static bool OyunCalisiyor(IReadOnlySet<string> adlar)
    {
        foreach (var ad in Surecler().Values) if (adlar.Contains(ad)) return true;
        return false;
    }

    /// <summary>Süreç numaraları, adlarına göre. Hiçbir süreci açmaz.</summary>
    internal static ILookup<string, uint> SurecNumaralari() => Surecler().ToLookup(s => s.Value, s => s.Key, StringComparer.OrdinalIgnoreCase);

    /// <param name="taze">false: son görüntü yeterli. Yalnızca adı göstermek için; süreç açılacaksa taze olmalı.</param>
    public static string? SurecAdi(uint aranan, bool taze = true) =>
        !taze && s_surecler.TryGetValue(aranan, out var ad) ? ad : Surecler().GetValueOrDefault(aranan);

    // Oyun denetimi birkaç saniyede bir yeniler. Tablo hiç değiştirilmez, yenisiyle değişir; her iş parçacığından okunabilir.
    private static volatile Dictionary<uint, string> s_surecler = [];

    private static Dictionary<uint, string> Surecler()
    {
        var eski = s_surecler;
        var goruntu = CreateToolhelp32Snapshot(2, 0);
        if (goruntu == -1) return [];
        try
        {
            var yeni = new Dictionary<uint, string>(eski.Count + 16);
            var g = new PROCESSENTRY32W { dwSize = (uint)sizeof(PROCESSENTRY32W) };
            for (var devam = Process32FirstW(goruntu, &g); devam != 0; devam = Process32NextW(goruntu, &g))
            {
                var ad = Path.GetFileNameWithoutExtension(MemoryMarshal.CreateReadOnlySpanFromNullTerminated(g.szExeFile));
                // Aynı süreç için yeni yazı ayrılmaz: liste yüzlerce süreçtir ve sık okunur.
                yeni[g.th32ProcessID] = eski.TryGetValue(g.th32ProcessID, out var e) && ad.SequenceEqual(e) ? e : ad.ToString();
            }
            return s_surecler = yeni;
        }
        finally { CloseHandle(goruntu); }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PROCESSENTRY32W
    {
        public uint dwSize, cntUsage, th32ProcessID;
        public nint th32DefaultHeapID;
        public uint th32ModuleID, cntThreads, th32ParentProcessID;
        public int pcPriClassBase;
        public uint dwFlags;
        public fixed char szExeFile[260];
    }

    [LibraryImport("user32.dll")] private static partial nint GetForegroundWindow();
    [LibraryImport("user32.dll")] private static partial nint GetShellWindow();
    [LibraryImport("user32.dll")] private static partial nint GetWindowLongPtrW(nint p, int dizin);
    [LibraryImport("user32.dll")] private static partial uint GetWindowThreadProcessId(nint p, out uint pid);
    [LibraryImport("user32.dll")] private static partial int GetClassNameW(nint p, char* ad, int boy);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool GetWindowRect(nint p, out Dikdortgen r);
    [LibraryImport("user32.dll")]
    private static partial nint SetWinEventHook(uint ilk, uint son, nint modul, delegate* unmanaged<nint, uint, nint, int, int, uint, uint, void> islem, uint pid, uint tid, uint bayrak);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool UnhookWinEvent(nint kanca);
    [LibraryImport("kernel32.dll")] private static partial nint CreateToolhelp32Snapshot(uint bayrak, uint pid);
    [LibraryImport("kernel32.dll")] private static partial int Process32FirstW(nint goruntu, PROCESSENTRY32W* g);
    [LibraryImport("kernel32.dll")] private static partial int Process32NextW(nint goruntu, PROCESSENTRY32W* g);
    [LibraryImport("kernel32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool CloseHandle(nint t);
}
