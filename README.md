<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/banner-dark.svg" />
    <img src="docs/banner-light.svg" alt="Tidebar: Masaüstün gelgit gibi açılıp kapansın." width="100%" />
  </picture>
</p>

<p align="center">
  <a href="LICENSE"><img alt="Lisans: MIT" src="https://img.shields.io/badge/lisans-MIT-14B8A6" /></a>
  <img alt="Platform: Windows" src="https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-0078D6" />
  <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10-512BD4" />
  <img alt="WPF" src="https://img.shields.io/badge/aray%C3%BCz-WPF-0EA5C6" />
  <img alt="Durum: geliştiriliyor" src="https://img.shields.io/badge/durum-geli%C5%9Ftiriliyor-F59E0B" />
</p>

**Tidebar**, Windows için bir masaüstü arayüzü: üstte dinamik ada, altta imleç yaklaşınca büyüyen dock, solda ve sağda açılır paneller. Windows'un kabuğunu değiştirmez, üstünde ayrı bir katman olarak çalışır.

> **English:** Tidebar is a Windows desktop layer with a dynamic island, a dock and side panels. The interface is available in Turkish and English and follows your Windows language. Documentation is in Turkish for now.

> Altı aşamanın özellikleri yazıldı ve tek bir bilgisayarda (Windows 11, tek ekran) denendi. Henüz indirilecek bir sürüm yok, şimdilik [kaynak koddan](#kaynak-koddan-derleme) derlenir. Hangi özelliğin ne durumda olduğu [OZELLIKLER.md](OZELLIKLER.md) dosyasında.

## Neler var

- **Dinamik ada:** müzik, takvim, sınavlar ve ders programı, dünya saatleri, sayaçlar, pano geçmişi, dosya rafı ve iki mini oyun
- **Dock:** altta, solda veya sağda; dalga gibi büyüyen ikonlar, klasörler, küçük göstergeler, ders ve oyun için ayrı düzenler
- **Başlat menüsü ve hızlı ayarlar:** liste, ızgara veya tam ekran, gruplanan kutular, Wi-Fi, Bluetooth, uygulama sesleri, pil ve güç
- **Yan paneller:** dosyalar, projeler ve GitHub katkı haritası, kod parçacıkları, boyutlandırılan pano, notlar ve yapılacaklar, ortam sesleri
- **Masaüstü ve notlar:** serbest duran kutular, kanban, not defteri, çizim tahtası
- **Tek arama:** Başlat menüsünden uygulama, dosya, hesap ve döviz bulur, "parlaklığı 40 yap" veya "ders modunu aç" gibi komutları anlar
- **Kurallar ve profiller:** saate, Wi-Fi'ye, kulaklığa, uygulamaya veya pile göre komut çalıştırır
- **Görünüm:** on bir tema, tema galerisi ve stüdyosu, kendi simgeleri, kendi çizdiğin pencere ızgarası, tek tuşla sahneler, odak modu ve raporu, bekleme ekranı, hafif mod, sağlık sayfası ve neyin nerede duracağını seçtiğin yerleşim sayfası
- **Türkçe ve İngilizce arayüz:** Windows'un diline uyar, ayarlardan değişir
- **Eklentiler:** bir klasör ve küçük bir JSON dosyasıyla kendi komutların
- **Modüler yapı:** her özellik ayarlardan tek tek açılıp kapatılır, kapalı olan çalışmaz
- **Oyun güvenliği:** hile korumalı bir oyun açılınca riskli modüller kapanır; hiçbir sürece müdahale edilmez

## Ekran görüntüleri

<p align="center"><img src="docs/ekran/ada.png" alt="Dinamik ada: yan yana iki iş, müzik sekmesi ve sistem sekmesi" width="900" /></p>

<p align="center"><img src="docs/ekran/masaustu.png" alt="Yapışkan not, tema stüdyosu ve sağ panel" width="900" /></p>

Yeni parçalar hazır oldukça buraya eklenecek.

## Kurulum

Henüz yayımlanmış sürüm yok. İlk sürüm çıkınca kurulum dosyası [Releases](https://github.com/highlvmami/Tidebar/releases) sayfasında olacak. O zamana kadar aşağıdaki gibi kaynaktan derleyebilirsin.

Kurulum dosyası henüz imzalı değil. Windows SmartScreen "Bilinmeyen yayımcı" uyarısı gösterebilir; dosyayı bu reponun Releases sayfasından indirdiysen **Ek bilgi > Yine de çalıştır** ile devam edebilirsin. Kurulum yönetici izni istemez. .NET 10 masaüstü çalışma zamanı yoksa kurulum onu Microsoft'tan indirir.

Tidebar'ı Windows Ayarlar > Uygulamalar bölümünden kaldırabilirsin. Ayarların `%AppData%\Tidebar`, günlükler `%LocalAppData%\TidebarVeri` klasöründe kalır; istersen elle silebilirsin.

## Güncelleme

Kurulu sürüm açılıştan kısa süre sonra ve 6 saatte bir bu reponun Releases sayfasını denetler, varsa yalnızca fark paketini indirir. Paketin SHA256 özeti tutmazsa kurulmaz. Kurulum, bilgisayar beş dakika boştayken veya Tidebar'ın sonraki açılışında yapılır. Yeni sürüm iki kez açılamazsa önceki sürüm ve ayarlar geri gelir, bozuk sürüm bir daha kurulmaz.

Ekran kaydını Windows'un gizlilik kaydından ve bilinen kayıt uygulamalarının adından anlıyor. Eski yöntemle yakalayan, listede olmayan bir uygulamayı fark edemeyebilir. Böyle bir uygulama kullanıyorsan otomatik güncellemeyi kapatıp **Şimdi yeniden başlat** düğmesini kullan.

## Kaynak koddan derleme

[.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) gerekir.

```powershell
git clone https://github.com/highlvmami/Tidebar
cd Tidebar
dotnet build
dotnet test
dotnet run --project src/Tidebar.App
```

## Kısayollar ve acil çıkış

| Kısayol | İş |
|---|---|
| `Ctrl+Alt+Shift+Q` | Acil çıkış: Tidebar'ı kapatır, görev çubuğunu geri getirir |
| `Windows+Alt+A` | Arama ve komut kutusu |
| `Windows+Alt+Boşluk` | Başlat menüsü |
| `Windows+Alt+F` | Öndeki pencerenin düğmelerine harf koyar, harfi yazınca basar |
| `Ctrl+Alt+Shift+1` ile `9` | Kaydettiğin sahneyi kurar |
| `Windows+Alt+X` | Panik tuşu: her şeyi gizler, yeniden basınca geri getirir |

Başlat, arama, harf ve panik kısayollarını Ayarlar'daki **Kısayol tuşları** düğmesinden değiştirebilirsin; tablodakiler ilk hâlleridir.

Acil çıkışı arayüzden ayrı bir bekçi süreç dinler, bu yüzden arayüz donsa bile çalışır. Tidebar çökerse bekçi görev çubuğunu kendiliğinden geri getirir. Kısayolu başka bir uygulama almışsa Tidebar görev çubuğunu hiç gizlemez.

Tidebar açıkken bir kez daha çalıştırırsan ayarlar penceresi açılır.

## Komut satırı

Yerel API varsayılan olarak kapalıdır. Ayarlar > Gelişmiş bölümünden aç, **Eşleştirme kodu al** düğmesine bas ve kodu beş dakika içinde gir:

```powershell
tidebar eslestir 123456
tidebar ada "Derleme bitti"
tidebar durum
tidebar gemini "Bu cümleyi kısalt: ..."
type notlar.txt | tidebar gemini "Özetle" -
```

`tidebar gemini` ayrıca aynı bölümdeki **Araçlar Gemini'ye iş verebilsin** ayarını ve panelde kayıtlı bir Gemini anahtarını ister.

`tidebar.exe` uygulamanın klasöründedir. Bağlantı yalnızca bu bilgisayardaki aynı kullanıcıya açıktır, ağa açılmaz. Anahtar Windows'un DPAPI şifrelemesiyle saklanır.

## Claude ve Gemini paneli

Sağ kenarın üstündeki ince kulpa tıklayınca açılır.

- **Claude:** Claude Code'un bu bilgisayardaki oturum kayıtlarından bugünkü token sayılarını ve oturum başlıklarını okur, hiçbir yere göndermez. 5 saatlik ve haftalık limitten kalanı, bilgisayarında kurulu Claude Code'un kendi `/usage` komutuna sorar; bu komut token harcamaz. Kalan miktar sağ kenardaki kulpta da görünür. Komut yoksa **Claude Code'a bağla** düğmesi `~/.claude/settings.json` dosyasına bir durum satırı ekler, önce yedek alır ve var olan satıra dokunmaz.
- **Gemini:** [Google AI Studio](https://aistudio.google.com/app/apikey)'dan aldığın kendi API anahtarınla çalışır. Gemini üyeliğinin kotası buradan okunamaz ve kullanılmaz; panel yalnızca Tidebar üzerinden yapılan istekleri sayar.
- **Günlük:** işin türünü, zamanını ve token sayısını tutar. Gönderdiğin metin ve gelen yanıt kaydedilmez.

## Eklenti yazma

Eklentiler `%APPDATA%\Tidebar\eklentiler` içindeki klasörlerdir. Her klasörde bir `eklenti.json` bulunur:

```json
{
  "ad": "Örnek eklenti",
  "komutlar": [
    { "ad": "Sessiz çalışma", "komutlar": ["ses:20", "ac:odak"] },
    { "ad": "Windows sürümü", "program": "cmd.exe", "argumanlar": ["/c", "ver"], "adada": true }
  ]
}
```

`adada` programın yazdığı ilk satırı adada gösterir, `dakika` programı o aralıkla kendiliğinden çalıştırır. Arama kutusuna Eklentiler yazıp izin vermeden hiçbir eklenti çalışmaz ve klasördeki bir dosya değişirse izin yeniden sorulur. İzin verdiğin eklenti seninle aynı yetkiyle program çalıştırır, yalnızca güvendiğine izin ver.

## Gizlilik

Tidebar veri toplamaz. İnternete güncelleme denetimi, senin başlattığın Gemini işleri (çeviri sekmesi ve sohbet dahil), hava durumu, GitHub Actions takibi, sol paneldeki GitHub bölümü ve döviz kurları için bağlanır. Döviz kurları [Frankfurter](https://frankfurter.dev/) hizmetinden gelir; döviz kutusu ekli değilse ve aramaya kur hesabı yazmadıysan istek gitmez. GitHub sekmesi yazdığın kullanıcının yalnızca herkese açık bilgilerini ister, ad yazmadan istek göndermez. "yt lofi" gibi web aramaları yalnızca Enter'a basınca tarayıcında açılır. Actions takibi, ayarlara depo adı yazmadan istek göndermez. Hava durumu şehir seçmeden istek göndermez; seçtiğin şehrin yaklaşık konumu [Open-Meteo](https://open-meteo.com/)'ya gider, IP adresini de görür. Gemini'ye yalnızca kutuya yazdığın veya komutla verdiğin metin gider; ücretsiz katmanda Google bu metni ürünlerini geliştirmek için kullanabilir. API anahtarı Windows'un DPAPI şifrelemesiyle saklanır. Güncelleme için GitHub'dan bu reponun sürüm listesini ve paketlerini ister. GitHub bu isteklerde her site gibi IP adresini görür. Otomatik güncellemeyi ayarlardan kapatabilirsin.

Odak raporu yalnızca pomodoro sürerken, hangi uygulamada ne kadar kaldığını bu bilgisayarda sayar ve ayarlardan kapatılabilir. Ekran süresi ve farenin gittiği yol kapalı gelir, kayıtları yalnızca bu bilgisayarda durur ve tek düğmeyle silinir. Pencere başlıkları, basılan tuşlar ve imlecin gittiği yerler kaydedilmez.

Telefondan dosya alma, telefondan kumanda ve kamera aynası kapalı gelir. Telefon bağlantısı yalnızca sen başlatınca, yalnızca yerel ağda ve her seferinde değişen gizli bir adreste açılır; 15 dakika dosya gelmezse kapanır. Aktarım şifreli değildir, güvendiğin bir ağda kullan. Kamera görüntüsü kaydedilmez ve gönderilmez.

## Lisans

[MIT](LICENSE) © 2026 Muhammet Oruçoğlu. Üçüncü taraf bildirimleri: [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
