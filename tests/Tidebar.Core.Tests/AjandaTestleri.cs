using Tidebar.Core;

namespace Tidebar.Core.Tests;

public class AjandaTestleri
{
    private static readonly TimeZoneInfo Istanbul = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
    private static readonly DateTime Bas = new(2026, 12, 21), Bit = new(2026, 12, 28);

    private static List<TakvimOlayi> Oku(string olay, DateTime? bas = null, DateTime? bit = null) =>
        IcsTakvimi.Oku("BEGIN:VCALENDAR\r\nVERSION:2.0\r\n" + string.Concat(olay.Split('|').Select(o => "BEGIN:VEVENT\r\n" + o.Trim().ReplaceLineEndings("\r\n") + "\r\nEND:VEVENT\r\n")) + "END:VCALENDAR", bas ?? Bas, bit ?? Bit, Istanbul)!;

    [Fact]
    public void Utc_dilimli_ve_tum_gun_olaylar_yerel_saate_gelir()
    {
        var l = Oku("""
            SUMMARY:Toplantı\, ofis
            LOCATION:Kat 3
            DTSTART:20261222T070000Z
            DTEND:20261222T080000Z
            BEGIN:VALARM
            SUMMARY:alarm
            END:VALARM
            |SUMMARY:Londra
            DTSTART;TZID=Europe/London:20261223T100000
            DURATION:PT90M
            |SUMMARY:Tatil
            DTSTART;VALUE=DATE:20261224
            |SUMMARY:Uzun bir
              ad
            DTSTART:20261225T120000
            |SUMMARY:Yok
            STATUS:CANCELLED
            DTSTART:20261225T120000Z
            """);
        Assert.Equal(["Toplantı, ofis", "Londra", "Tatil", "Uzun bir ad"], l.Select(o => o.Ad));
        Assert.Equal((new DateTime(2026, 12, 22, 10, 0, 0), new DateTime(2026, 12, 22, 11, 0, 0), "Kat 3"), (l[0].Bas, l[0].Bit, l[0].Yer));
        Assert.Equal((new DateTime(2026, 12, 23, 13, 0, 0), new DateTime(2026, 12, 23, 14, 30, 0)), (l[1].Bas, l[1].Bit));
        Assert.True(l[2].TumGun);
        Assert.Equal(new DateTime(2026, 12, 25), l[2].Bit);
        Assert.Equal(12, l[3].Bas.Hour);
    }

    [Fact]
    public void Haftalik_tekrar_atlanan_ve_tasinan_gun()
    {
        var l = Oku("""
            UID:a
            SUMMARY:Ders
            DTSTART;TZID=Europe/Istanbul:20260907T090000
            DTEND;TZID=Europe/Istanbul:20260907T100000
            RRULE:FREQ=WEEKLY;BYDAY=MO,WE,FR
            EXDATE;TZID=Europe/Istanbul:20261225T090000
            |UID:a
            SUMMARY:Ders kaydı
            RECURRENCE-ID;TZID=Europe/Istanbul:20261223T090000
            DTSTART;TZID=Europe/Istanbul:20261224T140000
            DTEND;TZID=Europe/Istanbul:20261224T150000
            """);
        Assert.Equal([("Ders", 21, 9), ("Ders kaydı", 24, 14)], l.Select(o => (o.Ad, o.Bas.Day, o.Bas.Hour)));
    }

    [Theory]
    [InlineData("20261201", "FREQ=DAILY;COUNT=3", "1,2,3")]
    [InlineData("20261201", "FREQ=DAILY;INTERVAL=10;UNTIL=20261221", "1,11,21")]
    [InlineData("20260908", "FREQ=MONTHLY;BYDAY=2TU", "8")]
    [InlineData("20260925", "FREQ=MONTHLY;BYDAY=-1FR", "25")]
    [InlineData("20260131", "FREQ=MONTHLY", "31")]
    [InlineData("20201224", "FREQ=YEARLY", "24")]
    [InlineData("20261207", "FREQ=WEEKLY;INTERVAL=2", "7,21")]
    [InlineData("20261224", "FREQ=SECONDLY", "24")]
    public void Tekrar_kurallari(string bas, string kural, string gunler)
    {
        var l = Oku($"SUMMARY:x\nDTSTART;VALUE=DATE:{bas}\nRRULE:{kural}", new(2026, 12, 1), new(2027, 1, 1));
        Assert.Equal(gunler, string.Join(',', l.Select(o => o.Bas.Day)));
    }

    [Theory]
    [InlineData("webcal://ornek.com/a.ics", true)]
    [InlineData("https://ornek.com/a.ics", true)]
    [InlineData("http://ornek.com/a.ics", false)]
    [InlineData("https://localhost/a", false)]
    [InlineData("https://127.0.0.1/a", false)]
    [InlineData("https://a:b@ornek.com/", false)]
    [InlineData("merhaba", false)]
    public void Yalnizca_guvenli_adres(string s, bool olur) => Assert.Equal(olur, IcsTakvimi.Adres(s) is not null);

    [Fact]
    public void Takvim_olmayan_metin_reddedilir() => Assert.Null(IcsTakvimi.Oku("<html>", Bas, Bit));

    [Fact]
    public void Olaylar_tek_listede_toplanir_ve_bos_saat_bulunur()
    {
        var gun = new DateOnly(2026, 12, 24); // Perşembe
        var l = Ajanda.Olaylar(gun, gun.AddDays(1), [new("Fizik", DayOfWeek.Thursday, new(9, 0), new(10, 0)), new("Kimya", DayOfWeek.Friday, new(9, 0), new(10, 0))],
            [new() { Ad = "Sınav", Tarih = gun }], [new() { Ad = "Ödev", Bas = new(2026, 12, 24, 10, 30, 0), Dakika = 30 }], [new("Dün", new(2026, 12, 23), new(2026, 12, 24), true, OlayTuru.Takvim)]);
        Assert.Equal(["Sınav", "Fizik", "Ödev"], l.Select(o => o.Ad));
        Assert.Equal(new DateTime(2026, 12, 24, 11, 0, 0), Ajanda.BosSaat(gun, l, 60, new(2026, 12, 20)));
        Assert.Equal(new DateTime(2026, 12, 24, 10, 0, 0), Ajanda.BosSaat(gun, l, 30, new(2026, 12, 20)));
        Assert.Equal(new DateTime(2026, 12, 24, 14, 15, 0), Ajanda.BosSaat(gun, l, 60, new(2026, 12, 24, 14, 3, 0)));
        Assert.Null(Ajanda.BosSaat(gun, l, 60, new(2026, 12, 24, 22, 30, 0)));
    }

    [Fact]
    public void Cakisanlar_yan_yana_durur()
    {
        static TakvimOlayi O(string ad, int bas, int bit) => new(ad, new(2026, 12, 24, bas, 0, 0), new(2026, 12, 24, bit, 0, 0), false, OlayTuru.Plan);
        var y = Ajanda.Yerlestir([O("a", 9, 12), O("b", 10, 11), O("c", 11, 12), O("d", 13, 14)]);
        Assert.Equal([("a", 0, 2), ("b", 1, 2), ("c", 1, 2), ("d", 0, 1)], y.Select(x => (x.Olay.Ad, x.Sutun, x.Toplam)));
    }

    [Fact]
    public void Etiketler_bulunur_renk_ve_sayi_sayilmaz()
    {
        Assert.Equal(["ödev", "mat-1"], Etiketler.Bul("#Ödev yap #mat-1 bitir #ödev rengi #FF00A1 iş #12 a#b https://x/#c1x"));
        Assert.True(Etiketler.Gecerli("Tez"));
        Assert.False(Etiketler.Gecerli("iki söz"));
        var t = Etiketler.Topla([new(EtiketTuru.Gorev, "oku #tez"), new(EtiketTuru.Not, "x")], new Dictionary<string, List<string>> { ["tez"] = ["a.pdf"], ["staj"] = ["b.pdf"] });
        Assert.Equal(["staj", "tez"], t.Keys);
        Assert.Equal(2, t["tez"].Count);
    }
}
