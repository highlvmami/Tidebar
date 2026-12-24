using Microsoft.Win32;

namespace Tidebar.Native;

/// <summary>Windows'un sanal masaüstleri. Yalnızca okunur; Windows bunları değiştirmek için açık bir yol vermiyor.</summary>
public static class SanalMasaustu
{
    public const string Anahtar = @"Software\Microsoft\Windows\CurrentVersion\Explorer\VirtualDesktops";

    /// <returns>Masaüstlerinin kimlikleri sırayla ve şu an açık olan. Hiç ikinci masaüstü açılmadıysa liste boştur.</returns>
    public static (IReadOnlyList<Guid> Hepsi, Guid? Simdiki) Oku()
    {
        using var k = Registry.CurrentUser.OpenSubKey(Anahtar);
        var hepsi = k?.GetValue("VirtualDesktopIDs") is byte[] b ? Enumerable.Range(0, b.Length / 16).Select(i => new Guid(b.AsSpan(i * 16, 16))).ToList() : [];
        var simdiki = k?.GetValue("CurrentVirtualDesktop") as byte[];
        if (simdiki is null)
        {
            // Bazı sürümler açık olanı oturumun kendi anahtarında tutar.
            using var o = Registry.CurrentUser.OpenSubKey($@"Software\Microsoft\Windows\CurrentVersion\Explorer\SessionInfo\{System.Diagnostics.Process.GetCurrentProcess().SessionId}\VirtualDesktops");
            simdiki = o?.GetValue("CurrentVirtualDesktop") as byte[];
        }
        return (hepsi, simdiki is { Length: 16 } ? new Guid(simdiki) : null);
    }

    /// <summary>Kullanıcının Windows'ta verdiği ad. Vermediyse null.</summary>
    public static string? WindowsAdi(Guid g)
    {
        using var k = Registry.CurrentUser.OpenSubKey($@"{Anahtar}\Desktops\{g.ToString("B").ToUpperInvariant()}");
        return k?.GetValue("Name") is string { Length: > 0 } s ? s : null;
    }

    /// <summary>Verilen sayıda masaüstü sağa veya sola geçer.</summary>
    public static void Gec(int adim) { for (var i = 0; i < Math.Abs(adim); i++) Kabuk.WindowsCtrlTusu(adim > 0 ? (byte)0x27 : (byte)0x25); }
    public static void Yeni() => Kabuk.WindowsCtrlTusu((byte)'D');
}
