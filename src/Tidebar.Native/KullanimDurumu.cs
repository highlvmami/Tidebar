using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Tidebar.Native;

/// <summary>Kullanıcının işini bölmemek için: boşta geçen süre, kamera, mikrofon ve ekran kaydı kullanımı.</summary>
public static partial class KullanimDurumu
{
    private const string Izinler = @"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\";
    private static readonly string[] Yetenekler = ["webcam", "microphone", "graphicsCaptureProgrammatic", "graphicsCaptureWithoutBorder"];
    private static readonly HashSet<string> Kaydediciler = new(StringComparer.OrdinalIgnoreCase)
        { "obs64", "obs32", "Streamlabs OBS", "Streamlabs Desktop", "XSplit.Core", "bdcam", "CamtasiaRecorder", "CamRecorder", "Action" };

    public static TimeSpan Bosta
    {
        get
        {
            var g = new LASTINPUTINFO { cbSize = (uint)Marshal.SizeOf<LASTINPUTINFO>() };
            return GetLastInputInfo(ref g) ? TimeSpan.FromMilliseconds(unchecked((uint)Environment.TickCount - g.dwTime)) : TimeSpan.Zero;
        }
    }

    /// <summary>
    /// Bir uygulama kamera, mikrofon veya ekran yakalama kullanıyor mu. Windows'un kendi gizlilik kaydına bakar.
    /// Eski yöntemle ekran yakalayan uygulamaları Windows bildirmediği için bilinen kaydediciler adından tanınır.
    /// </summary>
    public static bool KayitVeyaGorusme =>
        Yetenekler.Any(YetenekKullaniliyor) || OrtamIzleyici.OyunCalisiyor(Kaydediciler);

    private static bool YetenekKullaniliyor(string ad)
    {
        using var kok = Registry.CurrentUser.OpenSubKey(Izinler + ad);
        return kok is not null && AltlarindaKullaniliyor(kok);
    }

    private static bool AltlarindaKullaniliyor(RegistryKey kok)
    {
        foreach (var ad in kok.GetSubKeyNames())
        {
            using var k = kok.OpenSubKey(ad);
            if (k is null) continue;
            if (k.GetValue("LastUsedTimeStart") is long and > 0 && k.GetValue("LastUsedTimeStop") is long and 0) return true;
            if (ad == "NonPackaged" && AltlarindaKullaniliyor(k)) return true;
        }
        return false;
    }

    [StructLayout(LayoutKind.Sequential)] private struct LASTINPUTINFO { public uint cbSize, dwTime; }
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool GetLastInputInfo(ref LASTINPUTINFO g);
}
