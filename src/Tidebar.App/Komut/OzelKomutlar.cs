using Tidebar.App.Gizlilik;
using Tidebar.App.Istatistik;
using Tidebar.App.Moduller;
using Tidebar.App.Ortam;
using Tidebar.App.Otomasyon;
using Tidebar.App.Yan;
using Tidebar.Core;
using Tidebar.Core.Modul;
using Tidebar.Native;

namespace Tidebar.App.Komut;

/// <summary>Aşama 5'in modülleri ve parametreli komutlar.</summary>
internal static class OzelKomutlar
{
    public static IEnumerable<ModulTanimi> Moduller(Baglam b) =>
    [
        new("kurallar", "Kurallar", "Saat, Wi-Fi, kulaklık, uygulama ve şarja göre komut çalıştırır. Kuralları arama kutusundaki Kurallar ve profiller komutuyla eklersin.", true, ModulEtiketi.OyundaKapan, () => new KuralModulu(b)),
        new("ekran-suresi", "Ekran süresi", "Hangi uygulamada ne kadar kaldığını bu bilgisayarda sayar. Pencere başlığı ve içerik kaydedilmez.", false, ModulEtiketi.OyundaKapan, () => new SureModulu(b)),
        new("fare-yolu", "Farenin gittiği yol", "İmlecin kaç metre gittiğini sayar, nereye gittiğini kaydetmez.", false, ModulEtiketi.OyundaKapan, () => new FareYoluModulu(b)),
        new("harfler", "Harflerle faresiz kullanım", "Windows+Alt+F ile öndeki pencerenin düğmelerinde harfler çıkar, harfi yazınca basılır.", true, ModulEtiketi.OyundaKapan, () => new HarfModulu(b)),
        new("telefon-kumanda", "Telefondan kumanda", "Telefondan dosya alma açıkken aynı sayfada müzik, ses ve sunum düğmeleri çıkar.", false, ModulEtiketi.OyundaKapan, () => new BayrakModulu(b, "telefon-kumanda")),
        new("panik", "Panik tuşu", "Windows+Alt+X pencereleri küçültür, sesi ve notları kapatır, seçtiğin dosyayı açar. Yeniden basınca geri gelir.", true, ModulEtiketi.OyundaKapan, () => new PanikModulu(b)),
        new("gorunmez", "Ekran paylaşımında gizle", "Tidebar'ın notları, adası ve panelleri ekran görüntüsünde, kayıtta ve paylaşımda görünmez.", false, ModulEtiketi.Yok, () => new GorunmezModulu()),
        new("pano-parola", "Panoda parolayı atla", "Parolaya benzeyen metinler pano geçmişine alınmaz. Parola yöneticilerinin işaretlediği metinler zaten alınmaz.", true, ModulEtiketi.Yok, () => new BayrakModulu(b, "pano-parola")),
    ];

    public static IEnumerable<Komut> Liste(Baglam b)
    {
        yield return new("kurallar", "Kurallar ve profiller", "\uE945", () => AracPenceresi.Goster(() => new KuralPenceresi(b)));
        yield return new("indirilenler", "İndirilenleri düzenle", "\uE896", () => AracPenceresi.Goster(() => new IndirilenPenceresi(b)));
        yield return new("saglik", "Tidebar sağlık sayfası", "\uE95E", () => AracPenceresi.Goster(() => new Pencereler.SaglikPenceresi(b)));
        yield return new("hafif-mod", Core.HafifMod.Acik(b.Ayarlar.Simdiki) ? "Hafif moddan çık" : "Hafif moda geç", "\uE945", b.HafifModCevir);
        yield return new("istatistik", "Ekran süresi ve karne", "\uE9D2", () => AracPenceresi.Goster(() => new IstatistikPenceresi(b)));
        yield return new("baglantilar", "İnternete bağlı uygulamalar", "\uE774", () => AracPenceresi.Goster(() => new AgPenceresi(false)));
        yield return new("sunucular", "Çalışan sunucular ve kapılar", "\uE968", () => AracPenceresi.Goster(() => new SunucuPenceresi()));
        yield return new("kanban", "Kanban tahtası", "\uE9D5", () => AracPenceresi.Goster(() => new KanbanPenceresi(b)));
        yield return new("defter", "Tidebar not defteri", "\uE70B", () => AracPenceresi.Goster(() => new DefterPenceresi()));
        yield return new("cizim", "Çizim tahtası", "\uE76D", () => AracPenceresi.Goster(() => new CizimPenceresi()));
        yield return new("widget-galerisi", "Widget galerisi", "\uF246", () => AracPenceresi.Goster(() => new Masaustu.WidgetGalerisi(b)));
        yield return new("rozetler", "Rozetler ve seri", "\uE734", () => AracPenceresi.Goster(() => new Eglence.RozetPenceresi(b)));
        yield return new("yercekimi", "Yer çekimi modu", "\uE74B", () => { Eglence.YerCekimiPenceresi.Ac(Ekran.Hepsi().First(e => e.Ana)); b.OlayBildir("yercekimi"); });
        yield return new("kurulum", "Kurulum sihirbazı", "\uE771", () => AracPenceresi.Goster(() => new Eglence.KurulumPenceresi(b)));
        yield return new("sessiz", "Sesi kapat", "\uE74F", () => Ses.SessizYaz(true), Aramada: true);
        yield return new("sesli", "Sesi aç", "\uE767", () => Ses.SessizYaz(false), Aramada: true);
        yield return new("muzik", "Müziği çal veya duraklat", "\uE768", () => Kabuk.MedyaTusu(0xB3), Aramada: true);
        yield return new("muzik-sonraki", "Sonraki şarkı", "\uE893", () => Kabuk.MedyaTusu(0xB0), Aramada: true);
        yield return new("muzik-onceki", "Önceki şarkı", "\uE892", () => Kabuk.MedyaTusu(0xB1), Aramada: true);
        foreach (var s in b.Sekmeler) yield return new("sekme:" + s.Kimlik, $"Adada aç: {s.Ad}", s.Simge, () => b.SekmeIste(s.Kimlik));
        foreach (var p in DockDuzeni.HazirProfiller) yield return new("dockprofil:" + p, $"Dock profili: {p}", "\uE7F4", () => b.Ayarlar.Degistir(a => DockDuzeni.ProfilSec(a, p)));
        foreach (var p in b.Yan.Veri.Profiller) yield return new("profil:" + p.Ad, $"Profil: {p.Ad}", "\uE77B", () => { foreach (var k in p.Komutlar) if (!k.StartsWith("profil:")) b.KomutCalistir(k); b.AdadaGoster($"{p.Ad} profili açıldı"); });
    }

    /// <summary>"ses:40", "parlaklik:60", "ac:odak", "kapat:odak".</summary>
    public static bool Calistir(Baglam b, string kimlik)
    {
        var p = kimlik.Split(':', 2);
        if (p.Length != 2) return false;
        switch (p[0])
        {
            case "ses" when int.TryParse(p[1], out var n): Ses.DuzeyYaz(Math.Clamp(n, 0, 100) / 100.0); if (n > 0) Ses.SessizYaz(false); return true;
            case "parlaklik" when int.TryParse(p[1], out var n): return Parlaklik.Yaz(Math.Clamp(n, 0, 100));
            case "ac" or "kapat" when b.Moduller is { } m && m.Tanimlar.FirstOrDefault(t => t.Kimlik == p[1]) is { } t:
                if (m.AcikMi(t) != (p[0] == "ac")) m.AcKapat(t, p[0] == "ac");
                return true;
            default: return false;
        }
    }
}
