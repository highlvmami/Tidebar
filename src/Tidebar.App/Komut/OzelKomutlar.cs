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
        new("kurallar", Dil.C("Kurallar"), Dil.C("Saat, Wi-Fi, kulaklık, uygulama ve şarja göre komut çalıştırır. Kuralları arama kutusundaki Kurallar ve profiller komutuyla eklersin."), true, ModulEtiketi.OyundaKapan, () => new KuralModulu(b)),
        new("yerlesim-kural", Dil.C("Yerleşim kuralları"), Dil.C("Saate veya açık uygulamaya göre yerleşimi değiştirir. Kuralları ayarların Yerleşim sayfasındaki Kendiliğinden değiştir düğmesiyle eklersin."), true, ModulEtiketi.OyundaKapan, () => new YerlesimKuralModulu(b)),
        new("ekran-suresi", Dil.C("Ekran süresi"), Dil.C("Hangi uygulamada ne kadar kaldığını bu bilgisayarda sayar. Pencere başlığı ve içerik kaydedilmez."), false, ModulEtiketi.OyundaKapan, () => new SureModulu(b)),
        new("fare-yolu", Dil.C("Farenin gittiği yol"), Dil.C("İmlecin kaç metre gittiğini sayar, nereye gittiğini kaydetmez."), false, ModulEtiketi.OyundaKapan, () => new FareYoluModulu(b)),
        new("harfler", Dil.C("Harflerle faresiz kullanım"), Dil.C("Kısayoluyla (ilk hâli Windows+Alt+F) öndeki pencerenin düğmelerinde harfler çıkar, harfi yazınca basılır."), true, ModulEtiketi.OyundaKapan, () => new HarfModulu(b)),
        new("telefon-kumanda", Dil.C("Telefondan kumanda"), Dil.C("Telefondan dosya alma açıkken aynı sayfada müzik, ses ve sunum düğmeleri çıkar."), false, ModulEtiketi.OyundaKapan, () => new BayrakModulu(b, "telefon-kumanda")),
        new("panik", Dil.C("Panik tuşu"), Dil.C("Kısayolu (ilk hâli Windows+Alt+X) pencereleri küçültür, sesi ve notları kapatır, seçtiğin dosyayı açar. Yeniden basınca geri gelir."), true, ModulEtiketi.OyundaKapan, () => new PanikModulu(b)),
        new("gorunmez", Dil.C("Ekran paylaşımında gizle"), Dil.C("Tidebar'ın notları, adası ve panelleri ekran görüntüsünde, kayıtta ve paylaşımda görünmez."), false, ModulEtiketi.Yok, () => new GorunmezModulu()),
        new("pano-parola", Dil.C("Panoda parolayı atla"), Dil.C("Parolaya benzeyen metinler pano geçmişine alınmaz. Parola yöneticilerinin işaretlediği metinler zaten alınmaz."), true, ModulEtiketi.Yok, () => new BayrakModulu(b, "pano-parola")),
    ];

    public static IEnumerable<Komut> Liste(Baglam b)
    {
        yield return new("kurallar", Dil.C("Kurallar ve profiller"), "\uE945", () => AracPenceresi.Goster(() => new KuralPenceresi(b)));
        yield return new("kasma", Dil.C("Bilgisayarı ne yoruyor?"), "\uE9D9", () => Bakim.KasmaPenceresi.Ac(b));
        yield return new("disk", Dil.C("Disk temizliği"), "\uE74D", () => AracPenceresi.Goster(() => new Bakim.DiskPenceresi()));
        yield return new("programlar", Dil.C("Programları güncelle"), "\uE777", () => AracPenceresi.Goster(() => new Bakim.ProgramPenceresi()));
        yield return new("cetvel", Dil.C("Ekran cetveli"), "\uED5E", EkranArac.Cetvel.Ac);
        if (b.Bayrak("sol-kod") && b.Paneli("sol-kod") is not null) yield return new("kod-parcaciklari", Dil.C("Kod parçacıkları"), "\uE8C8", () => b.PanelSekmesiAc("sol-kod"));
        if (b.Bayrak("sol-proje") && b.Paneli("sol-proje") is not null) yield return new("github-panel", Dil.C("GitHub katkıları ve depolar"), "\uE943", () => b.PanelSekmesiAc("sol-proje", "github"));
        yield return new("indirilenler", Dil.C("İndirilenleri düzenle"), "\uE896", () => AracPenceresi.Goster(() => new IndirilenPenceresi(b)));
        yield return new("masaustu-duzenle", Dil.C("Masaüstünü düzenle"), "\uE7F4", () => AracPenceresi.Goster(() => new MasaustuDuzenPenceresi(b)));
        yield return new("gorunum", Dil.C("Görünüm paketleri ve yazı tipi"), "\uE790", () => b.AyarBolumuAc("gorunum"));
        yield return new("yonetim", Dil.C("Yerleşimi yönet"), "\uE70F", () => b.AyarBolumuAc("yerlesim"));
        yield return new("yerlesim-kurallari", Dil.C("Yerleşim kuralları"), "\uE70F", () => AracPenceresi.Goster(() => new YerlesimKuralPenceresi(b)));
        yield return new("kisayollar", Dil.C("Kısayol tuşlarını değiştir"), "\uE765", () => b.AyarBolumuAc("kisayol"));
        yield return new("saglik", Dil.C("Tidebar'ın sağlığı"), "\uE95E", () => b.AyarBolumuAc("saglik"));
        yield return new("hafif-mod", Core.HafifMod.Acik(b.Ayarlar.Simdiki) ? Dil.C("Hafif moddan çık") : Dil.C("Hafif moda geç"), "\uE945", b.HafifModCevir);
        yield return new("istatistik", Dil.C("Ekran süresi ve karne"), "\uE9D2", () => AracPenceresi.Goster(() => new IstatistikPenceresi(b)));
        yield return new("baglantilar", Dil.C("İnternete bağlı uygulamalar"), "\uE774", () => AracPenceresi.Goster(() => new AgPenceresi(false)));
        yield return new("sunucular", Dil.C("Çalışan sunucular ve kapılar"), "\uE968", () => AracPenceresi.Goster(() => new SunucuPenceresi()));
        yield return new("kanban", Dil.C("Kanban tahtası"), "\uE9D5", () => AracPenceresi.Goster(() => new KanbanPenceresi(b)));
        yield return new("etiketler", Dil.C("Etiketler"), "\uE8EC", () => AracPenceresi.Goster(() => new EtiketPenceresi(b)));
        yield return new("kanban-github", Dil.C("Kanban'ı GitHub ile eşle"), "\uE943", () => AracPenceresi.Goster(() => new GithubTahtaPenceresi(b)));
        yield return new("notion", Dil.C("Notion bağlantısı"), "\uE8A7", () => AracPenceresi.Goster(() => new NotionPenceresi(b)));
        yield return new("defter", Dil.C("Tidebar not defteri"), "\uE70B", () => AracPenceresi.Goster(() => new DefterPenceresi(b)));
        yield return new("cizim", Dil.C("Çizim tahtası"), "\uE76D", () => AracPenceresi.Goster(() => new CizimPenceresi()));
        yield return new("widget-galerisi", Dil.C("Widget galerisi"), "\uF246", () => AracPenceresi.Goster(() => new Masaustu.WidgetGalerisi(b)));
        yield return new("rozetler", Dil.C("Rozetler ve seri"), "\uE734", () => AracPenceresi.Goster(() => new Eglence.RozetPenceresi(b)));
        yield return new("yercekimi", Dil.C("Yer çekimi modu"), "\uE74B", () => { Eglence.YerCekimiPenceresi.Ac(Ekran.Hepsi().First(e => e.Ana)); b.OlayBildir("yercekimi"); });
        yield return new("kurulum", Dil.C("Kurulum sihirbazı"), "\uE771", () => AracPenceresi.Goster(() => new Eglence.KurulumPenceresi(b)));
        yield return new("sessiz", Dil.C("Sesi kapat"), "\uE74F", () => Ses.SessizYaz(true), Aramada: true);
        yield return new("sesli", Dil.C("Sesi aç"), "\uE767", () => Ses.SessizYaz(false), Aramada: true);
        yield return new("muzik", Dil.C("Müziği çal veya duraklat"), "\uE768", MedyaKaynagi.CalDuraklat, Aramada: true);
        yield return new("muzik-sonraki", Dil.C("Sonraki şarkı"), "\uE893", MedyaKaynagi.Sonraki, Aramada: true);
        yield return new("muzik-onceki", Dil.C("Önceki şarkı"), "\uE892", MedyaKaynagi.Onceki, Aramada: true);
        yield return new("muzik-sabitle", b.MuzikSabit ? Dil.C("Müziğin sabitlemesini kaldır") : Dil.C("Müziği sabitle"), b.MuzikSabit ? "\uE77A" : "\uE718", b.MuzikSabitle, Aramada: true);
        yield return new("muzik-buyuk", Dil.C("Büyük müzik modu"), "\uE740", () => Sekmeler.BuyukOynatici.Ac(b), Aramada: true);
        foreach (var s in b.Sekmeler) yield return new("sekme:" + s.Kimlik, Dil.B($"Adada aç: {s.Ad}"), s.Simge, () => b.SekmeIste(s.Kimlik));
        if (b.NotlarPanelde) yield return new("sekme:notlar", Dil.C("Notlar ve yapılacaklar"), "\uE70B", () => b.SekmeIste("notlar"));
        yield return new("sekme:dunya", Dil.C("Dünya saatleri"), "\uE774", () => b.SekmeIste("dunya"), Aramada: true);
        foreach (var p in DockDuzeni.HazirProfiller) yield return new("dockprofil:" + p, Dil.B($"Dock profili: {Dil.C(p)}"), "\uE7F4", () => b.Ayarlar.Degistir(a => DockDuzeni.ProfilSec(a, p)));
        foreach (var p in b.Yan.Veri.Profiller) yield return new("profil:" + p.Ad, Dil.B($"Profil: {p.Ad}"), "\uE77B", () => { foreach (var k in p.Komutlar) if (!k.StartsWith("profil:")) b.KomutCalistir(k); b.AdadaGoster(Dil.B($"{p.Ad} profili açıldı")); });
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
            // Başka yere taşınan sekmeler listede yoktur ama köşede veya kuralda seçilmiş olabilir.
            case "sekme": b.SekmeIste(p[1]); return true;
            case "ac" or "kapat" when b.Moduller is { } m && m.Tanimlar.FirstOrDefault(t => t.Kimlik == p[1]) is { } t:
                if (m.AcikMi(t) != (p[0] == "ac")) m.AcKapat(t, p[0] == "ac");
                return true;
            default: return false;
        }
    }
}
