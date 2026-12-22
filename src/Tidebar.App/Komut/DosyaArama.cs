using System.IO;
using Tidebar.Core;

namespace Tidebar.App.Komut;

/// <summary>Belgeler, masaüstü, indirilenler ve favori klasörlerdeki dosya adları. İçerik okunmaz, liste diske yazılmaz.</summary>
internal sealed class DosyaArama(Func<IEnumerable<string>> ekKlasorler)
{
    private const int EnFazla = 30000;
    private static readonly HashSet<string> Atla = new(StringComparer.OrdinalIgnoreCase) { "node_modules", "bin", "obj", "venv", "__pycache__", "packages", "dist", "build" };
    private (string Ad, string Yol)[] _liste = [];
    private DateTime _zaman;
    private bool _okuyor;

    /// <summary>Liste eskidiyse arka planda yeniler. Bitince <paramref name="bitti"/> çağrılır.</summary>
    public async void Yenile(Action bitti)
    {
        if (_okuyor || DateTime.UtcNow - _zaman < TimeSpan.FromMinutes(3)) return;
        _okuyor = true;
        var kokler = new[] { Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.MyPictures, Environment.SpecialFolder.MyVideos, Environment.SpecialFolder.MyMusic }
            .Select(Environment.GetFolderPath).Append(Windows.Storage.UserDataPaths.GetDefault().Downloads).Concat(ekKlasorler()).Where(k => k.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        _liste = await Task.Run(() => Oku(kokler));
        (_zaman, _okuyor) = (DateTime.UtcNow, false);
        bitti();
    }

    public void Bosalt() => (_liste, _zaman) = ([], default);

    public IReadOnlyList<(string Ad, string Yol)> Ara(string metin, int enFazla) => metin.Trim().Length < 2 ? [] : [.. UygulamaArama.Ara(_liste, metin, d => d.Ad).Take(enFazla)];

    private static (string, string)[] Oku(List<string> kokler)
    {
        var bulunan = new List<(string, string)>();
        var sira = new Queue<(string Yol, int Derin)>(kokler.Where(Directory.Exists).Select(k => (k, 0)));
        var secenek = new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = FileAttributes.Hidden | FileAttributes.System };
        var gorulen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        while (sira.TryDequeue(out var k) && bulunan.Count < EnFazla)
        {
            if (!gorulen.Add(k.Yol)) continue;
            try
            {
                foreach (var o in new DirectoryInfo(k.Yol).EnumerateFileSystemInfos("*", secenek))
                {
                    bulunan.Add((o.Name, o.FullName));
                    if (o is DirectoryInfo && k.Derin < 6 && !Atla.Contains(o.Name) && o.Name[0] != '.' && (o.Attributes & FileAttributes.ReparsePoint) == 0 | o.FullName.Contains("OneDrive")) sira.Enqueue((o.FullName, k.Derin + 1));
                    if (bulunan.Count >= EnFazla) break;
                }
            }
            catch (Exception h) when (h is IOException or UnauthorizedAccessException) { }
        }
        return [.. bulunan];
    }
}
