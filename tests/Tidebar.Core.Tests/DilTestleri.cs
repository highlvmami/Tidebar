using System.Text.RegularExpressions;
using Tidebar.Core;
using Tidebar.Core.Arama;

namespace Tidebar.Core.Tests;

public sealed partial class DilTestleri
{
    [GeneratedRegex(@"\{\d+[^}]*\}")] private static partial Regex Yer();
    // Kaynakta çevrilen metinler: Dil.C("...") ve Dil.B($"...").
    [GeneratedRegex(@"\{g:Dil '((?:[^'\\]|\\.)*)'")] private static partial Regex Xaml();

    [Fact]
    public void Cevirideki_yer_tutucular_turkcedekilerle_ayni()
    {
        var s = Dil.Sozluk();
        Assert.True(s.Count > 1700);
        foreach (var (tr, en) in s)
        {
            Assert.False(string.IsNullOrWhiteSpace(en), tr);
            Assert.Equal(Yer().Matches(tr).Select(m => m.Value).Order(), Yer().Matches(en).Select(m => m.Value).Order());
        }
    }

    [Fact]
    public void Xaml_metinlerinin_hepsi_sozlukte()
    {
        var s = Dil.Sozluk();
        var kok = new DirectoryInfo(AppContext.BaseDirectory);
        while (kok is not null && !File.Exists(Path.Combine(kok.FullName, "Tidebar.slnx"))) kok = kok.Parent;
        var eksik = Directory.EnumerateFiles(Path.Combine(kok!.FullName, "src", "Tidebar.App"), "*.xaml", SearchOption.AllDirectories)
            .Where(d => !d.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            .SelectMany(d => Xaml().Matches(File.ReadAllText(d)).Select(m => System.Net.WebUtility.HtmlDecode(m.Groups[1].Value).Replace("\\'", "'")))
            .Where(m => !s.ContainsKey(m)).Distinct();
        Assert.Empty(eksik);
    }

    [Fact]
    public void Kurulmadan_metinler_turkce_kalir()
    {
        Assert.Equal("Genel", Dil.C("Genel"));
        Assert.Equal("Pil %40", Dil.B($"Pil %{40}"));
        Assert.Equal("", Dil.Secim(Path.Combine(Path.GetTempPath(), "yok-boyle-ayar.json")));
    }

    [Fact]
    public void Ingilizce_yazilan_komutlar_da_anlasilir()
    {
        Assert.Equal(TimeSpan.FromMinutes(80), AdliSayaclar.Oku("homework 1 h 20 min", DateTime.UnixEpoch)!.Sure);
        Assert.Equal(new DateOnly(2027, 6, 15), Notlar.TarihOku("15 june", new DateOnly(2026, 12, 23)));
        Assert.Equal(DayOfWeek.Monday, DersProgrami.Oku("Maths monday 09:00-10:30 B204")!.Gun);
        Assert.Equal([DayOfWeek.Monday, DayOfWeek.Tuesday], KuralMotoru.SaatOku("mon,tue 09:00")!.Value.Gunler);
        Assert.Null(KuralMotoru.Hata(Tetik.Sarj, "plugged in"));
        Assert.Equal("ses:20", DogalKomut.Coz("volume 20", [])!.Value.Kimlik);
        Assert.Equal("parlaklik:40", DogalKomut.Coz("set brightness to 40", [])!.Value.Kimlik);
        Assert.Equal(["a", "b"], Zincir.Coz("a then b", x => x));
    }
}
