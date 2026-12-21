using Microsoft.Win32;

namespace Tidebar.Native;

/// <summary>Windows ile başlama. Yalnızca kullanıcının Run listesine yazar, kabuk ayarına dokunmaz.</summary>
public static class BaslangicKaydi
{
    private const string Anahtar = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string OnayAnahtari = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    private const string Ad = "Tidebar";

    private static string Komut => $"\"{Environment.ProcessPath}\" --baslangic";

    /// <summary>Kayıt var ve Görev Yöneticisi'nden kapatılmamışsa true.</summary>
    public static bool Acik
    {
        get
        {
            using var k = Registry.CurrentUser.OpenSubKey(Anahtar);
            if (k?.GetValue(Ad) is not string) return false;
            using var onay = Registry.CurrentUser.OpenSubKey(OnayAnahtari);
            return onay?.GetValue(Ad) is not byte[] { Length: > 0 } b || (b[0] & 1) == 0;
        }
        set
        {
            using var k = Registry.CurrentUser.CreateSubKey(Anahtar);
            using var onay = Registry.CurrentUser.CreateSubKey(OnayAnahtari);
            onay.DeleteValue(Ad, throwOnMissingValue: false);
            if (value) k.SetValue(Ad, Komut);
            else k.DeleteValue(Ad, throwOnMissingValue: false);
        }
    }
}
