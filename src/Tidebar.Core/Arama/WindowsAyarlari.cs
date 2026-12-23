namespace Tidebar.Core.Arama;

/// <summary>Windows Ayarlar'ın sayfaları. Adresler Microsoft'un belgelediği ms-settings bağlantılarıdır.</summary>
public static class WindowsAyarlari
{
    /// <param name="Kelimeler">Adında geçmeyen ama aranabilecek sözcükler.</param>
    public sealed record Sayfa(string Ad, string Adres, string Kelimeler = "");

    public static readonly IReadOnlyList<Sayfa> Hepsi =
    [
        new("Ekran", "display", "çözünürlük ölçek monitör parlaklık"), new("Gece ışığı", "nightlight", "mavi ışık"), new("Ses", "sound", "hoparlör mikrofon çıkış"), new("Uygulama sesleri", "apps-volume", "mikser karıştırıcı"),
        new("Bildirimler", "notifications"), new("Odaklanma", "quiethours", "rahatsız etme"), new("Güç ve pil", "powersleep", "uyku ekran kapanma"), new("Pil kullanımı", "batterysaver", "tasarruf"),
        new("Depolama", "storagesense", "disk yer temizlik"), new("Çoklu görev", "multitasking", "yapıştır masaüstü"), new("Sistem hakkında", "about", "sürüm bilgisayar adı"), new("Pano", "clipboard", "kopyala geçmiş"), new("Uzak masaüstü", "remotedesktop"),
        new("Bluetooth ve cihazlar", "bluetooth", "kulaklık eşleştir"), new("Yazıcılar ve tarayıcılar", "printers"), new("Fare", "mousetouchpad", "imleç hızı"), new("Dokunmatik yüzey", "devices-touchpad", "touchpad"), new("Kalem", "pen"), new("USB", "usb"), new("Otomatik kullan", "autoplay"), new("Yazma", "typing", "klavye düzeltme"),
        new("Wi-Fi", "network-wifi", "kablosuz internet"), new("Ağ ve internet", "network", "bağlantı"), new("Ethernet", "network-ethernet", "kablo"), new("VPN", "network-vpn"), new("Mobil erişim noktası", "network-mobilehotspot", "hotspot paylaş"), new("Uçak modu", "network-airplanemode"), new("Ara sunucu", "network-proxy", "proxy"), new("Veri kullanımı", "datausage"),
        new("Arka plan", "personalization-background", "duvar kâğıdı"), new("Renkler", "colors", "koyu açık mod vurgu"), new("Temalar", "themes"), new("Kilit ekranı", "lockscreen"), new("Başlat ayarları", "personalization-start"), new("Görev çubuğu ayarları", "taskbar"), new("Yazı tipleri", "fonts", "font"),
        new("Yüklü uygulamalar", "appsfeatures", "kaldır program sil"), new("Varsayılan uygulamalar", "defaultapps", "tarayıcı"), new("Başlangıç uygulamaları", "startupapps", "açılış otomatik"), new("İsteğe bağlı özellikler", "optionalfeatures"),
        new("Hesap bilgilerin", "yourinfo", "kullanıcı"), new("Oturum açma seçenekleri", "signinoptions", "parola pin parmak izi hello"), new("Diğer kullanıcılar", "otherusers", "aile"), new("Windows yedekleme", "backup", "eşitle"),
        new("Tarih ve saat", "dateandtime", "saat dilimi"), new("Dil ve bölge", "regionlanguage", "klavye türkçe ingilizce"), new("Konuşma", "speech"), new("Oyun modu", "gaming-gamemode"), new("Oyun çubuğu", "gaming-gamebar", "xbox"),
        new("Metin boyutu", "easeofaccess-display", "yazı büyüklüğü erişilebilirlik"), new("Görsel efektler", "easeofaccess-visualeffects", "animasyon saydamlık"), new("Büyüteç", "easeofaccess-magnifier"), new("Renk filtreleri", "easeofaccess-colorfilter", "renk körü"), new("Yüksek karşıtlık", "easeofaccess-highcontrast", "kontrast"), new("Ekran okuyucusu", "easeofaccess-narrator", "narrator"), new("Altyazılar", "easeofaccess-closedcaptioning"),
        new("Gizlilik", "privacy", "izin"), new("Konum izni", "privacy-location"), new("Kamera izni", "privacy-webcam"), new("Mikrofon izni", "privacy-microphone"), new("Windows Güvenliği", "windowsdefender", "virüs defender güvenlik duvarı"),
        new("Windows Update", "windowsupdate", "güncelleme"), new("Kurtarma", "recovery", "sıfırla"), new("Sorun giderme", "troubleshoot", "onar"), new("Etkinleştirme", "activation", "lisans ürün anahtarı"), new("Geliştirici ayarları", "developers", "mod"),
    ];

    public static IEnumerable<Sayfa> Ara(string metin)
    {
        var adinda = UygulamaArama.Ara(Hepsi, metin, s => s.Ad);
        return adinda.Concat(metin.Trim().Length < 3 ? [] : UygulamaArama.Ara(Hepsi, metin, s => s.Kelimeler)).Distinct();
    }
}
