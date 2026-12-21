namespace Tidebar.Core;

public static class Dosya
{
    /// <summary>Önce geçici dosyaya yazar, sonra yerine koyar. Yarım kalan yazma eski dosyayı bozmaz.</summary>
    public static void AtomikYaz(string yol, string icerik)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(yol)!);
        var gecici = $"{yol}.{Environment.ProcessId}.tmp";
        File.WriteAllText(gecici, icerik);
        File.Move(gecici, yol, overwrite: true);
    }
}
