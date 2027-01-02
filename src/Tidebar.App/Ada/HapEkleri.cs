using System.Globalization;
using System.Windows.Controls;
using Tidebar.App.DockAlani;
using Tidebar.App.Ortam;
using Tidebar.App.Sekmeler;
using Tidebar.Core;
using Tidebar.Native;
using Windows.System.Power;

namespace Tidebar.App.Ada;

/// <summary>Kapalı adada saatin yanında yazabilen kısa bilgiler.</summary>
internal static class HapEkleri
{
    private static readonly CultureInfo Tr = Dil.Kultur;
    public static readonly IReadOnlyList<(string Kimlik, string Ad)> Secenekler = [("", Dil.C("Yalnızca saat")), ("hava", Dil.C("Hava")), ("pil", Dil.C("Pil")), ("ders", Dil.C("Sıradaki ders")), ("tarih", Dil.C("Tarih"))];

    /// <param name="yenile">Hava sonradan gelince yeniden yazmak için.</param>
    /// <returns>Simge ve yazı; gösterecek bir şey yoksa null.</returns>
    public static (string Simge, string Yazi)? Al(Baglam b, Action yenile) => Al(b, b.Ayarlar.Simdiki.HapEki, yenile);

    public static (string Simge, string Yazi)? Al(Baglam b, string kimlik, Action yenile)
    {
        switch (kimlik)
        {
            case "hava":
                if (b.Ayarlar.Simdiki.HavaKonumu is not null) _ = Tazele();
                return HavaHizmeti.Elde(b.Ayarlar) is { } t ? (HavaSimgesi(t), HavaHizmeti.Derece(t.Sicaklik)) : null;
            case "pil":
                return PowerManager.BatteryStatus == BatteryStatus.NotPresent ? null : ("\uE83F", Dil.B($"%{PowerManager.RemainingChargePercent}"));
            case "ders":
                return DersProgrami.Siradaki(b.Yan.Veri.Dersler, DateTime.Now) is { } d && d.Bas - DateTime.Now < TimeSpan.FromHours(18) ? ("\uE7BE", d.Suruyor ? d.Ders.Ad : $"{d.Bas:HH:mm} {d.Ders.Ad}") : null;
            case "tarih":
                return ("\uE787", DateTime.Now.ToString("d MMM ddd", Tr));
            default: return null;
        }

        async Task Tazele()
        {
            var onceki = HavaHizmeti.Elde(b.Ayarlar);
            await HavaHizmeti.Tazele(b.Ayarlar);
            if (!ReferenceEquals(onceki, HavaHizmeti.Elde(b.Ayarlar))) yenile();
        }
    }

    private static string HavaSimgesi(HavaTahmini t) => t.Kod <= 1 ? t.GunesYolu(DateTime.UtcNow) is null ? "\uE708" : "\uE706" : "\uE753";
}

/// <summary>Adaya sağ tıklayınca çıkan kısa menü.</summary>
internal static class HapMenusu
{
    public static ContextMenu Olustur(Baglam b)
    {
        var m = new ContextMenu();
        DockEkleri.Ekle(m, Dil.C("Müziği çal veya duraklat"), () => b.KomutCalistir("muzik"));
        var sessiz = Ses.Oku()?.Sessiz == true;
        DockEkleri.Ekle(m, sessiz ? Dil.C("Sesi aç") : Dil.C("Sesi kapat"), () => b.KomutCalistir(sessiz ? "sesli" : "sessiz"));
        if (b.SayacCevir is { } cevir) DockEkleri.Ekle(m, Dil.C("Pomodoro veya sayacı başlat, duraklat"), cevir);
        if (b.Bayrak("ekran-goruntu")) DockEkleri.Ekle(m, Dil.C("Ekran görüntüsü al"), () => b.KomutCalistir("goruntu"));
        DockEkleri.Ekle(m, Dil.C("Ayarlar"), b.AyarlariAc);
        m.Items.Add(new Separator());
        var ek = new MenuItem { Header = Dil.C("Saatin yanında göster") };
        foreach (var (kimlik, ad) in HapEkleri.Secenekler)
        {
            var o = DockEkleri.Ekle(ek, ad, () =>
            {
                b.Ayarlar.Degistir(a => a.HapEki = kimlik);
                if (kimlik == "hava" && b.Ayarlar.Simdiki.HavaKonumu is null) b.SekmeIste("hava");
            });
            if (b.Ayarlar.Simdiki.HapEki == kimlik) o.Icon = new TextBlock { Text = "\uE73E", Style = Yan.Arayuz.Kaynak<System.Windows.Style>("Simge"), FontSize = 12 };
        }
        m.Items.Add(ek);
        Kutular.KutuMenusu.Sabitlenenler(m, b);
        return m;
    }
}
