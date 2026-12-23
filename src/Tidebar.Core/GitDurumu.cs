namespace Tidebar.Core;

/// <summary>"git status --porcelain=v2 --branch" çıktısının özeti.</summary>
public sealed record GitDurumu(string Dal, int Degisen, int Yeni, int Ileri, int Geri)
{
    public static readonly string[] DurumKomutu = ["--no-optional-locks", "-c", "core.fsmonitor=false", "status", "--porcelain=v2", "--branch"];
    public static readonly string[] SonKomutu = ["--no-optional-locks", "log", "-5", "--no-show-signature", "--pretty=format:%h%x09%ar%x09%s"];

    public string Ozet
    {
        get
        {
            var p = new List<string>();
            if (Degisen > 0) p.Add(Dil.B($"{Degisen} değişiklik"));
            if (Yeni > 0) p.Add(Dil.B($"{Yeni} yeni dosya"));
            if (Ileri > 0) p.Add(Dil.B($"{Ileri} gönderilmemiş"));
            if (Geri > 0) p.Add(Dil.B($"{Geri} geride"));
            return p.Count == 0 ? Dil.C("temiz") : string.Join(", ", p);
        }
    }

    public static GitDurumu Oku(string cikti)
    {
        var (dal, degisen, yeni, ileri, geri) = ("?", 0, 0, 0, 0);
        foreach (var ham in cikti.Split('\n'))
        {
            var s = ham.TrimEnd('\r');
            if (s.StartsWith("# branch.head ", StringComparison.Ordinal)) dal = s[14..];
            else if (s.StartsWith("# branch.ab ", StringComparison.Ordinal) && s[12..].Split(' ') is [var a, var b]) (ileri, geri) = (int.Parse(a), -int.Parse(b));
            else if (s.StartsWith("? ", StringComparison.Ordinal)) yeni++;
            else if (s.Length > 1 && s[0] is '1' or '2' or 'u') degisen++;
        }
        return new GitDurumu(dal, degisen, yeni, ileri, geri);
    }
}
