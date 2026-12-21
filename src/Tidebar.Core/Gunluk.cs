namespace Tidebar.Core;

/// <summary>Küçük metin günlüğü. 512 KB'ı geçince eskisi silinir.</summary>
public sealed class Gunluk(string yol)
{
    private const long EnFazla = 512 * 1024;
    private readonly Lock _kilit = new();

    public void Yaz(string ileti)
    {
        lock (_kilit)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(yol)!);
                if (File.Exists(yol) && new FileInfo(yol).Length > EnFazla)
                    File.Move(yol, yol + ".eski", overwrite: true);
                File.AppendAllText(yol, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {ileti}{Environment.NewLine}");
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
