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

> Proje daha yolun başında. Şu an dinamik adanın ilk hâli, dock, ayarlar penceresi, görev çubuğunu gizleme ve acil çıkış çalışıyor. Paneller henüz yazılmadı, indirilecek bir sürüm de yok. Hangi özelliğin ne durumda olduğu [OZELLIKLER.md](OZELLIKLER.md) dosyasında.

## Planlananlar

- **Dinamik ada:** müzik, ses, pil, takvim, sayaçlar, dosya rafı ve hızlı notlar tek yerde
- **Dock:** dalga gibi büyüyen ikonlar, otomatik gizlenme, sabit ve açık uygulamalar
- **Yan paneller:** uygulama çekmecesi, hızlı ayarlar, widget alanı, notlar
- **Modüler yapı:** her özellik ayarlardan tek tek açılıp kapatılır, kapalı olan çalışmaz
- **Oyun güvenliği:** hile korumalı bir oyun açılınca riskli modüller kapanır; hiçbir sürece müdahale edilmez

## Ekran görüntüleri

<p align="center"><img src="docs/ekran/ada.png" alt="Açık dinamik ada: saat, tarih ve üç sekme" width="600" /></p>

Yeni parçalar hazır oldukça buraya eklenecek.

## Kurulum

Henüz yayımlanmış sürüm yok. İlk sürüm çıkınca kurulum dosyası [Releases](https://github.com/highlvmami/Tidebar/releases) sayfasında olacak. O zamana kadar aşağıdaki gibi kaynaktan derleyebilirsin.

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

Acil çıkışı arayüzden ayrı bir bekçi süreç dinler, bu yüzden arayüz donsa bile çalışır. Tidebar çökerse bekçi görev çubuğunu kendiliğinden geri getirir. Kısayolu başka bir uygulama almışsa Tidebar görev çubuğunu hiç gizlemez.

Tidebar açıkken bir kez daha çalıştırırsan ayarlar penceresi açılır.

## Gizlilik

Şu anki sürüm hiçbir veri toplamaz ve internete bağlanmaz. İnternete bağlanan bir özellik eklendiğinde hangi verinin nereye gittiği burada yazacak.

## Lisans

[MIT](LICENSE) © 2026 Muhammet Oruçoğlu. Üçüncü taraf bildirimleri: [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
