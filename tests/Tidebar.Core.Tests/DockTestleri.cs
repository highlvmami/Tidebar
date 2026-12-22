namespace Tidebar.Core.Tests;

public class DockTestleri
{
    [Fact]
    public void Kullanim_tozlanma_ve_saat_sirasi()
    {
        var yol = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            var gun = new DateTime(2026, 12, 1, 9, 0, 0);
            var k = new DockKullanimi(yol);
            Assert.False(k.Tozlu("a", gun));
            k.Acildi("b", gun);
            k.Acildi("b", gun.AddDays(20));
            k = new DockKullanimi(yol);
            Assert.True(k.Tozlu("a", gun.AddDays(20)));
            Assert.False(k.Tozlu("B", gun.AddDays(20)));
            Assert.Equal(["b", "a", "c"], k.Sirala(["a", "b", "c"], x => x, gun));
            Assert.Equal(["a", "b", "c"], k.Sirala(["a", "b", "c"], x => x, gun.AddHours(8)));
            File.WriteAllText(yol, "{\"a\":{\"Saatler\":[1]},\"b\":null}");
            Assert.False(new DockKullanimi(yol).Tozlu("a", gun));
        }
        finally { File.Delete(yol); }
    }

    [Theory]
    [InlineData(-1.0, true, false)]
    [InlineData(1.0, false, true)]
    public void Ses_yone_gore_dagilir(double yon, bool solda, bool sagda)
    {
        foreach (var t in Enum.GetValues<SesTuru>())
        {
            var w = Sentez.Uret(t, 0.8, yon);
            Assert.Equal((byte)'R', w[0]);
            Assert.Equal(w.Length - 44, BitConverter.ToInt32(w, 40));
            int Enb(int k) => Enumerable.Range(0, (w.Length - 44) / 4).Max(i => Math.Abs((int)BitConverter.ToInt16(w, 44 + i * 4 + k)));
            Assert.Equal((solda, sagda), (Enb(0) > 300, Enb(2) > 300));
        }
    }
}
