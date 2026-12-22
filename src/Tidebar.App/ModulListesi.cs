using Tidebar.App.Moduller;
using Tidebar.App.Ortam;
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
            VarsayilanAcik: true, ModulEtiketi.Yok, () => new MuzikModulu(baglam)),
        new("sayac", "Sayaç sekmesi",
            "Adada pomodoro, geri sayım ve kronometre. Çalışırken kalan süre adada saatin yerinde görünür.",
            VarsayilanAcik: true, ModulEtiketi.Yok, () => new SayacModulu(baglam)),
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
