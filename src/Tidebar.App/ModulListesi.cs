using Tidebar.App.Ada;
using Tidebar.App.Moduller;
using Tidebar.App.Ortam;
using Tidebar.App.Sekmeler;
using Tidebar.Core;
using Tidebar.Core.Modul;

namespace Tidebar.App;

internal static class ModulListesi
{
    public static IReadOnlyList<ModulTanimi> Olustur(Baglam baglam) =>
    [
        new("ada", "Dinamik ada",
            "Ekranın üstünde duran hap. Üstüne gelince sekmeli karta dönüşür.",
            VarsayilanAcik: true, ModulEtiketi.Yok, () => new AdaModulu(baglam)),
        new("muzik", "Müzik sekmesi",
            "Adada çalan şarkıyı, kapağını ve oynatma düğmelerini gösterir. Spotify, tarayıcı ve Windows'a bildiren diğer oynatıcılarla çalışır.",
            VarsayilanAcik: true, ModulEtiketi.Yok, () => new SekmeModulu(baglam, new AdaSekmesi("muzik", "Müzik", "\uE8D6", () => new MuzikIcerik()))),
        new("ses", "Ses sekmesi",
            "Adada genel ses, ekran parlaklığı ve ses çalan uygulamaların ayrı ayrı düzeyleri.",
            VarsayilanAcik: true, ModulEtiketi.Yok, () => new SekmeModulu(baglam, new AdaSekmesi("ses", "Ses ve parlaklık", "\uE767", () => new SesIcerik()))),
        new("sistem", "Sistem sekmesi",
            "Adada işlemci, bellek, ekran kartı ve internet kullanımı. Yalnızca sekme açıkken ölçer.",
            VarsayilanAcik: true, ModulEtiketi.Yok, () => new SekmeModulu(baglam, new AdaSekmesi("sistem", "Sistem", "\uE9D9", () => new SistemIcerik()))),
        new("sayac", "Sayaç sekmesi",
            "Adada pomodoro, geri sayım ve kronometre. Çalışırken kalan süre adada saatin yerinde görünür.",
            VarsayilanAcik: true, ModulEtiketi.Yok, () => new SayacModulu(baglam)),
        new("notlar", "Notlar sekmesi",
            "Adada yapılacaklar, hızlı not ve sınavlara kalan gün.",
            VarsayilanAcik: true, ModulEtiketi.Yok, () => new SekmeModulu(baglam, new AdaSekmesi("notlar", "Notlar", "\uE70B", () => new NotIcerik(new Notlar(Yollar.Varsayilan.Notlar))))),
        new("pano", "Pano geçmişi sekmesi",
            "Kopyaladığın son 25 metni adada gösterir. Metinler yalnızca bellekte durur, Tidebar kapanınca silinir. Parola yöneticilerinin gizli işaretlediği metinler alınmaz.",
            VarsayilanAcik: true, ModulEtiketi.Yok, () => new PanoModulu(baglam)),
        new("raf", "Dosya rafı sekmesi",
            "Dosyaları adaya sürükleyip bekletebilir, sonra başka yere sürükleyebilirsin. Dosyaların kendisi yerinden oynamaz.",
            VarsayilanAcik: true, ModulEtiketi.Yok, () => new RafModulu(baglam)),
        new("hesap", "Hesap makinesi sekmesi",
            "Adada hesap makinesi ve birim çevirici.",
            VarsayilanAcik: true, ModulEtiketi.Yok, () => new SekmeModulu(baglam, new AdaSekmesi("hesap", "Hesap makinesi", "\uE8EF", () => new HesapIcerik()))),
        new("qr", "QR kod sekmesi",
            "Yazdığın metni veya bağlantıyı QR koda çevirir. İnternete bir şey göndermez.",
            VarsayilanAcik: true, ModulEtiketi.Yok, () => new SekmeModulu(baglam, new AdaSekmesi("qr", "QR kod", "\uED14", () => new QrIcerik()))),
        new("canli", "Adada canlı göstergeler",
            "Ses veya parlaklık tuşuna basınca, şarj takılınca, pil azalınca ve ses çıkışı değişince adada kısa gösterge çıkar.",
            VarsayilanAcik: true, ModulEtiketi.Yok, () => new CanliModulu(baglam)),
        new("dock", "Dock",
            "Ekranın altında sabit ve açık uygulamalar. Hile korumalı oyun açılınca kapanır, görev çubuğu geri gelir.",
            VarsayilanAcik: true, ModulEtiketi.OyundaKapan, () => new DockModulu(baglam)),
        new("baslat", "Başlat menüsü",
            "Dock'taki Başlat düğmesi veya Windows+Alt+Boşluk ile açılır. Kapalıyken düğme Windows'un menüsünü açar.",
            VarsayilanAcik: true, ModulEtiketi.OyundaKapan, () => new BaslatModulu(baglam)),
        new("hizli-ayarlar", "Hızlı ayarlar",
            "Dock'taki hızlı ayarlar düğmesiyle açılır: ses, parlaklık, Wi-Fi, Bluetooth ve pil. Kapalıyken düğme Windows'un panelini açar.",
            VarsayilanAcik: true, ModulEtiketi.Yok, () => new HizliAyarModulu(baglam)),
        new("yapay-zeka", "Claude ve Gemini paneli",
            "Sağ kenarın üstündeki ince kulptan açılır. Claude kullanımını, Gemini'ye verdiğin basit işleri ve ortak günlüğü gösterir.",
            VarsayilanAcik: true, ModulEtiketi.Yok, () => new YapayZekaModulu(baglam)),
        new("gorev-cubugu", "Görev çubuğunu gizle",
            "Windows görev çubuğunu gizler. Tidebar kapanınca kendiliğinden geri gelir.",
            VarsayilanAcik: false, ModulEtiketi.OyundaKapan, () => new GorevCubuguModulu(baglam.Bekci)),
    ];
}
