using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Tidebar.Core;

namespace Tidebar.Native;

/// <param name="Kimlik">Açmak, adını ve ikonunu almak için: program dosyası veya shell:AppsFolder\ kimliği.</param>
/// <param name="Yol">Çalışan program dosyası.</param>
public sealed record TepsiUygulamasi(string Kimlik, string Yol);

public enum KapatmaSonucu { Kapandi, Soruyor, Olmadi }

/// <summary>
/// Bildirim alanına simge koymuş ve şu an çalışan uygulamalar. Windows simgelerin kendisini vermez;
/// hangi programın simge koyduğunu kendi kaydında tutar, o kayıt çalışan süreçlerle eşleştirilir.
/// </summary>
public static unsafe partial class TepsiUygulamalari
{
    private const string Kayit = @"Control Panel\NotifyIconSettings";

    public static List<TepsiUygulamasi> Listele(IReadOnlySet<string> oyunlar)
    {
        var l = new List<TepsiUygulamasi>();
        var numaralar = OrtamIzleyici.SurecNumaralari();
        foreach (var yol in Kayitlilar())
            if (Surecler(yol, oyunlar, numaralar) is { Count: > 0 } s) l.Add(new(Kimligi(s[0]) is { } k ? Kabuk.UygulamaOneki + k : yol, yol));
        return l;
    }

    /// <summary>
    /// Önce pencerelerinden kapanmaları istenir, sonra arka planda kalan süreç bitirilir. Pencere hâlâ açıksa
    /// uygulama bir şey soruyor veya kapanma isteğini saymıyordur; karar kullanıcınındır. Bekler, arayüz iş parçacığından çağrılmaz.
    /// </summary>
    /// <param name="zorla">Pencerelere sormadan süreci bitirir.</param>
    public static KapatmaSonucu Kapat(string yol, IReadOnlySet<string> oyunlar, bool zorla = false)
    {
        var pencereler = zorla ? [] : Pencereler(yol, oyunlar);
        foreach (var p in pencereler) AcikPencereler.Kapat(p);
        for (var i = 0; i < 25 && pencereler.Count > 0; i++)
        {
            Thread.Sleep(100);
            if (Surecler(yol, oyunlar).Count == 0) return KapatmaSonucu.Kapandi;
            pencereler = Pencereler(yol, oyunlar);
        }
        if (pencereler.Count > 0) return KapatmaSonucu.Soruyor;
        // Yalnızca bu programın süreçleri: başlattığı başka uygulamalar açık kalır. Ana süreç, biten yardımcısını
        // son anda yeniden başlatabilir; bu yüzden bir kez bitirmek yetmez.
        for (var tur = 0; tur < 5; tur++)
        {
            var kalan = Surecler(yol, oyunlar);
            if (kalan.Count == 0) return KapatmaSonucu.Kapandi;
            foreach (var pid in kalan) Bitir(pid);
            Thread.Sleep(250);
        }
        return Surecler(yol, oyunlar).Count == 0 ? KapatmaSonucu.Kapandi : KapatmaSonucu.Olmadi;
    }

    private static void Bitir(uint pid)
    {
        try
        {
            using var s = Process.GetProcessById((int)pid);
            s.Kill();
        }
        catch (Exception h) when (h is ArgumentException or Win32Exception or InvalidOperationException) { }
    }

    private static List<nint> Pencereler(string yol, IReadOnlySet<string> oyunlar)
    {
        using var l = new AcikPencereler(() => oyunlar, dinle: false);
        return [.. l.Listele().Where(p => p.Yol.Equals(yol, StringComparison.OrdinalIgnoreCase)).Select(p => p.Tutamac)];
    }

    private static HashSet<string> Kayitlilar()
    {
        var l = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using var k = Registry.CurrentUser.OpenSubKey(Kayit);
        var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        foreach (var ad in k?.GetSubKeyNames() ?? [])
        {
            using var a = k!.OpenSubKey(ad);
            if (TepsiYolu.Coz(a?.GetValue("ExecutablePath") as string, Klasor) is { } yol && TepsiYolu.Gosterilir(yol, windows, AppContext.BaseDirectory)) l.Add(yol);
        }
        return l;
    }

    /// <summary>Önce ada bakılır; yalnızca adı uyan süreçlere yolu sorulur, oyuna hiç dokunulmaz.</summary>
    private static List<uint> Surecler(string yol, IReadOnlySet<string> oyunlar, ILookup<string, uint>? numaralar = null)
    {
        var ad = Path.GetFileNameWithoutExtension(yol);
        if (oyunlar.Contains(ad)) return [];
        return [.. (numaralar ?? OrtamIzleyici.SurecNumaralari())[ad].Where(p => yol.Equals(Yolu(p), StringComparison.OrdinalIgnoreCase))];
    }

    /// <summary>Sürecin program dosyası. Windows vermiyorsa null.</summary>
    public static string? Yolu(uint pid)
    {
        var s = OpenProcess(0x1000, false, pid);
        if (s == 0) return null;
        try
        {
            var t = stackalloc char[1024];
            var boy = 1024u;
            return QueryFullProcessImageNameW(s, 0, t, ref boy) ? new string(t, 0, (int)boy) : null;
        }
        finally { CloseHandle(s); }
    }

    /// <summary>Mağaza uygulamasının kimliği. Öteki programlarda null.</summary>
    public static string? Kimligi(uint pid)
    {
        var s = OpenProcess(0x1000, false, pid);
        if (s == 0) return null;
        try
        {
            var t = stackalloc char[256];
            var boy = 256u;
            return GetApplicationUserModelId(s, ref boy, t) == 0 ? new string(t) : null;
        }
        finally { CloseHandle(s); }
    }

    private static string? Klasor(Guid kimlik)
    {
        if (SHGetKnownFolderPath(in kimlik, 0, 0, out var p) != 0) return null;
        try { return Marshal.PtrToStringUni(p); }
        finally { Marshal.FreeCoTaskMem(p); }
    }

    [LibraryImport("kernel32.dll")] private static partial nint OpenProcess(uint erisim, [MarshalAs(UnmanagedType.Bool)] bool miras, uint pid);
    [LibraryImport("kernel32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool QueryFullProcessImageNameW(nint s, uint bayrak, char* ad, ref uint boy);
    [LibraryImport("kernel32.dll")] private static partial int GetApplicationUserModelId(nint s, ref uint boy, char* kimlik);
    [LibraryImport("kernel32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool CloseHandle(nint t);
    [LibraryImport("shell32.dll")] private static partial int SHGetKnownFolderPath(in Guid kimlik, uint bayrak, nint belirtec, out nint yol);
}
