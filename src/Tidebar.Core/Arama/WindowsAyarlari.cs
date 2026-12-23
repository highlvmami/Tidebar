namespace Tidebar.Core.Arama;

/// <summary>Windows Ayarlar'ın sayfaları. Adresler Microsoft'un belgelediği ms-settings bağlantılarıdır.</summary>
public static class WindowsAyarlari
{
    /// <param name="Kelimeler">Adında geçmeyen ama aranabilecek sözcükler.</param>
    public sealed record Sayfa(string Ad, string Adres, string Kelimeler = "");

    public static readonly IReadOnlyList<Sayfa> Hepsi =
    [
        new(Dil.C("Ekran"), "display", Dil.C("çözünürlük ölçek monitör parlaklık")), new(Dil.C("Gece ışığı"), "nightlight", Dil.C("mavi ışık")), new(Dil.C("Ses"), "sound", Dil.C("hoparlör mikrofon çıkış")), new(Dil.C("Uygulama sesleri"), "apps-volume", Dil.C("mikser karıştırıcı")),
        new(Dil.C("Bildirimler"), "notifications"), new(Dil.C("Odaklanma"), "quiethours", Dil.C("rahatsız etme")), new(Dil.C("Güç ve pil"), "powersleep", Dil.C("uyku ekran kapanma")), new(Dil.C("Pil kullanımı"), "batterysaver", "tasarruf"),
        new(Dil.C("Depolama"), "storagesense", Dil.C("disk yer temizlik")), new(Dil.C("Çoklu görev"), "multitasking", Dil.C("yapıştır masaüstü")), new(Dil.C("Sistem hakkında"), "about", Dil.C("sürüm bilgisayar adı")), new(Dil.C("Pano"), "clipboard", Dil.C("kopyala geçmiş")), new(Dil.C("Uzak masaüstü"), "remotedesktop"),
        new(Dil.C("Bluetooth ve cihazlar"), "bluetooth", Dil.C("kulaklık eşleştir")), new(Dil.C("Yazıcılar ve tarayıcılar"), "printers"), new(Dil.C("Fare"), "mousetouchpad", Dil.C("imleç hızı")), new(Dil.C("Dokunmatik yüzey"), "devices-touchpad", "touchpad"), new(Dil.C("Kalem"), "pen"), new("USB", "usb"), new(Dil.C("Otomatik kullan"), "autoplay"), new(Dil.C("Yazma"), "typing", Dil.C("klavye düzeltme")),
        new("Wi-Fi", "network-wifi", Dil.C("kablosuz internet")), new(Dil.C("Ağ ve internet"), "network", Dil.C("bağlantı")), new("Ethernet", "network-ethernet", "kablo"), new("VPN", "network-vpn"), new(Dil.C("Mobil erişim noktası"), "network-mobilehotspot", Dil.C("hotspot paylaş")), new(Dil.C("Uçak modu"), "network-airplanemode"), new(Dil.C("Ara sunucu"), "network-proxy", "proxy"), new(Dil.C("Veri kullanımı"), "datausage"),
        new(Dil.C("Arka plan"), "personalization-background", Dil.C("duvar kâğıdı")), new(Dil.C("Renkler"), "colors", Dil.C("koyu açık mod vurgu")), new(Dil.C("Temalar"), "themes"), new(Dil.C("Kilit ekranı"), "lockscreen"), new(Dil.C("Başlat ayarları"), "personalization-start"), new(Dil.C("Görev çubuğu ayarları"), "taskbar"), new(Dil.C("Yazı tipleri"), "fonts", "font"),
        new(Dil.C("Yüklü uygulamalar"), "appsfeatures", Dil.C("kaldır program sil")), new(Dil.C("Varsayılan uygulamalar"), "defaultapps", Dil.C("tarayıcı")), new(Dil.C("Başlangıç uygulamaları"), "startupapps", Dil.C("açılış otomatik")), new(Dil.C("İsteğe bağlı özellikler"), "optionalfeatures"),
        new(Dil.C("Hesap bilgilerin"), "yourinfo", Dil.C("kullanıcı")), new(Dil.C("Oturum açma seçenekleri"), "signinoptions", Dil.C("parola pin parmak izi hello")), new(Dil.C("Diğer kullanıcılar"), "otherusers", "aile"), new(Dil.C("Windows yedekleme"), "backup", Dil.C("eşitle")),
        new(Dil.C("Tarih ve saat"), "dateandtime", Dil.C("saat dilimi")), new(Dil.C("Dil ve bölge"), "regionlanguage", Dil.C("klavye türkçe ingilizce")), new(Dil.C("Konuşma"), "speech"), new(Dil.C("Oyun modu"), "gaming-gamemode"), new(Dil.C("Oyun çubuğu"), "gaming-gamebar", "xbox"),
        new(Dil.C("Metin boyutu"), "easeofaccess-display", Dil.C("yazı büyüklüğü erişilebilirlik")), new(Dil.C("Görsel efektler"), "easeofaccess-visualeffects", Dil.C("animasyon saydamlık")), new(Dil.C("Büyüteç"), "easeofaccess-magnifier"), new(Dil.C("Renk filtreleri"), "easeofaccess-colorfilter", Dil.C("renk körü")), new(Dil.C("Yüksek karşıtlık"), "easeofaccess-highcontrast", "kontrast"), new(Dil.C("Ekran okuyucusu"), "easeofaccess-narrator", "narrator"), new(Dil.C("Altyazılar"), "easeofaccess-closedcaptioning"),
        new(Dil.C("Gizlilik"), "privacy", "izin"), new(Dil.C("Konum izni"), "privacy-location"), new(Dil.C("Kamera izni"), "privacy-webcam"), new(Dil.C("Mikrofon izni"), "privacy-microphone"), new(Dil.C("Windows Güvenliği"), "windowsdefender", Dil.C("virüs defender güvenlik duvarı")),
        new("Windows Update", "windowsupdate", Dil.C("güncelleme")), new(Dil.C("Kurtarma"), "recovery", Dil.C("sıfırla")), new(Dil.C("Sorun giderme"), "troubleshoot", "onar"), new(Dil.C("Etkinleştirme"), "activation", Dil.C("lisans ürün anahtarı")), new(Dil.C("Geliştirici ayarları"), "developers", "mod"),
    ];

    public static IEnumerable<Sayfa> Ara(string metin)
    {
        var adinda = UygulamaArama.Ara(Hepsi, metin, s => s.Ad);
        return adinda.Concat(metin.Trim().Length < 3 ? [] : UygulamaArama.Ara(Hepsi, metin, s => s.Kelimeler)).Distinct();
    }
}
