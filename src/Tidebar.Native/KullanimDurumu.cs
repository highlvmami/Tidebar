using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Tidebar.Native;

/// <summary>Kullanıcının işini bölmemek için: boşta geçen süre, kamera, mikrofon ve ekran kaydı kullanımı.</summary>
public static partial class KullanimDurumu
{
    public const string Izinler = @"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\";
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

    private static bool YetenekKullaniliyor(string ad) => Kullananlar(ad).Count > 0;

    /// <summary>Yeteneği şu an kullanan uygulamaların adları ("webcam", "microphone").</summary>
    public static IReadOnlyList<string> Kullananlar(string yetenek, string kokYolu = Izinler)
    {
        using var kok = Registry.CurrentUser.OpenSubKey(kokYolu + yetenek);
        var adlar = new List<string>();
        if (kok is not null) Topla(kok, adlar);
        return adlar;
    }

    private static void Topla(RegistryKey kok, List<string> adlar)
    {
        foreach (var ad in kok.GetSubKeyNames())
        {
            using var k = kok.OpenSubKey(ad);
            if (k is null) continue;
            if (k.GetValue("LastUsedTimeStart") is long and > 0 && k.GetValue("LastUsedTimeStop") is long and 0) adlar.Add(UygulamaAdi(ad));
            if (ad == "NonPackaged") Topla(k, adlar);
        }
    }

    // Masaüstü uygulaması "C:#Program Files#x.exe", mağaza uygulaması "Yayimci.Uygulama_kimlik" biçimindedir.
    private static string UygulamaAdi(string ad)
    {
        if (!ad.Contains('#')) return ad.Split('_')[0].Split('.')[^1];
        var yol = ad.Replace('#', '\\');
        try { if (System.Diagnostics.FileVersionInfo.GetVersionInfo(yol).FileDescription is { Length: > 0 and < 40 } a) return a.Trim(); }
        catch (FileNotFoundException) { }
        return Path.GetFileNameWithoutExtension(yol);
    }

    [StructLayout(LayoutKind.Sequential)] private struct LASTINPUTINFO { public uint cbSize, dwTime; }
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool GetLastInputInfo(ref LASTINPUTINFO g);
}
