using System.Text;

namespace Tidebar.Core;

public static class SohbetMetni
{
    public const int EnUzunGecmis = 8000;

    /// <summary>Son mesajları soruyla birlikte tek metin yapar. Eskiler sınırı aşınca düşer. Geçmiş yoksa yalnız soru.</summary>
    public static string Kur(IReadOnlyList<(bool Ben, string Metin)> gecmis, string soru)
    {
        var parcalar = new List<string>();
        var boy = 0;
        foreach (var (ben, metin) in gecmis.Reverse())
        {
            if ((boy += metin.Length) > EnUzunGecmis) break;
            parcalar.Insert(0, $"{(ben ? Dil.C("Kullanıcı") : Dil.C("Sen"))}: {metin}");
        }
        if (parcalar.Count == 0) return soru;
        return new StringBuilder(Dil.C("Önceki konuşma:\n")).AppendJoin('\n', parcalar).Append(Dil.C("\n\nKullanıcının yeni mesajı: ")).Append(soru).ToString();
    }
}
