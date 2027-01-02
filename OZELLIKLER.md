# Özellikler

Durumlar: **bekliyor**, **yapıldı**, **yapılamıyor** (denendi, olmadı), **çıkarıldı** (sorun çıkarma ihtimali yüzünden 22 Aralık 2026'da kapsamdan alındı, hiç denenmedi).

## Aşama 1: İskelet

| Kod | Özellik | Durum | Not |
|---|---|---|---|
| R01 | GitHub reposu, MIT lisansı, README, CHANGELOG | yapıldı | 1.1 |
| R02 | GitHub Actions ile derleme, test ve sürüm paketi | bekliyor | Derleme ve test 1.1, sürüm paketi 1.6 |
| H05 | Acil çıkış (Ctrl+Alt+Shift+Q) ve bekçi süreç | yapıldı | 1.2. Çökme, donma ve bekçinin kapanması gerçek görev çubuğunda denendi |
| H01 | Modül aç/kapat | yapıldı | 1.2 |
| H03 | Windows ile başlama | yapıldı | 1.2. Oturum açılışında henüz denenmedi |
| P05 | Üst üste iki çökmede güvenli mod | yapıldı | 1.2. İkinci çökmede güvenli mod, dördüncüde yeniden başlatma durur |
| P01 | 60/120/144 Hz'e uyan animasyon motoru | yapıldı | 1.3. 60 Hz'de denendi; 120/144 Hz yalnızca hesap testiyle doğrulandı, ekranda denenmedi |
| P02 | Kare süresini gösteren gizli geliştirici ekranı | yapıldı | 1.3. Ayarlarda sürüm yazısına beş kez tıklayınca açılır |
| G01 | Cam/bulanık efekt | yapıldı | 1.3. Windows 11'de denendi. Windows 10'da düz yarı saydam görünüm, denenmedi |
| G05 | Yumuşak animasyonlar | yapıldı | 1.3 |
| P07 | Farklı DPI'lı monitörlerde keskin görüntü | yapıldı | 1.3. Tek ekranda denendi, farklı ölçekli iki ekranda denenmedi |
| H04 | Çoklu monitör | yapıldı | 1.3. Tek ekranda denendi, ikinci ekranla denenmedi |
|  | Boş dinamik ada ve sekme yapısı | yapıldı | 1.4 |
| H02 | Sekmeleri sürükleyip sıralama | yapıldı | 1.4 |
| B08 | Tam ekran ve oyunda gizlenme | yapıldı | 1.4. Tam ekran pencere ve sahte oyun süreciyle denendi, gerçek Vanguard ile denenmedi |
| P10 | Ekran okuyucu, yüksek kontrast, hareketi azalt desteği | yapıldı | 1.4. Ekran okuyucu adları, yüksek kontrast ve hareketi azalt yazıldı; gerçek ekran okuyucuyla denenmedi |
| C01 | Dock: yaklaşınca dalga efektiyle büyüme | yapıldı | 1.5 |
| C02 | Dock: otomatik gizlenme | yapıldı | 1.5. Üstüne pencere gelince, her zaman veya hiç |
| C03 | Dock: sabit ve açık uygulamalar | yapıldı | 1.5. İlk açılışta görev çubuğundaki sabitler alınır; Mağaza uygulamalarının sabitleri okunamıyor, açıkken sağ tıkla sabitlenir |
| P03 | Modül başına CPU/RAM bütçesi | yapıldı | 1.5. CPU bütçesi var, aşan modül uyutulur. Modüller aynı süreçte olduğu için RAM modül başına ölçülemiyor |
| P04 | Çöken modülün tek başına yeniden başlaması | yapıldı | 1.5 |
| P06 | Pilde animasyon ve bulanıklığın azalması | yapıldı | 1.5. Pilde 30 kare ve düz cam. Fişten çekilerek denenmedi |
| P08 | Yerel API ve komut satırı | yapıldı | 1.6. Varsayılan kapalı, kodla eşleştirme ister, ağa açılmaz |
| P09 | Ayar geçmişi ve eski hâle dönme | yapıldı | 1.6. Son 20 değişiklik saklanır |
| R03 | Otomatik güncelleme | yapıldı | 1.6. Yerel kaynakla 0.1.0'dan 0.1.1'e geçiş, bozuk paketin reddi ve açılamayan sürümden geri dönüş denendi. GitHub üzerinden ilk sürümle denenecek |
| R04 | Uygulama içi sürüm notları | yapıldı | 1.6 |

## Aşama 2: Dinamik ada


### Sekmeler

| Kod | Özellik | Durum | Not |
|---|---|---|---|
|  | Müzik: kapak, kontroller, ilerleme çubuğu | yapıldı | Kapak, kontroller ve ilerleme. Yalnızca Windows'a bildiren oynatıcılar |
|  | Senkronlu şarkı sözleri | bekliyor | Kaynağın koşulları eklemeden önce sorulacak |
|  | Ses: genel ve uygulama bazlı mikser | yapıldı | Ses sekmesi. Uygulama adları süreç adından gelir |
|  | Ses: çıkış cihazı seçimi | çıkarıldı | Belgelenmemiş Windows arayüzü |
|  | Parlaklık | yapıldı | Ses sekmesinde ve hızlı ayarlarda. Yalnızca dizüstünün kendi ekranı |
|  | Gece ışığı | çıkarıldı | Açık bir Windows API'si yok |
|  | Wi-Fi ve Bluetooth | yapıldı | Hızlı ayarlar panelinde. Açıp kapatma denenmedi |
|  | Uçak modu | çıkarıldı | Açık bir Windows API'si yok |
|  | Pil, güç modu, kulaklık/mouse şarjı | yapıldı | Hızlı ayarlar. Güç modu yalnızca gösterilir; şarjı Windows'a bildiren Bluetooth aygıtları görünür |
|  | CPU, RAM, GPU, internet hızı | yapıldı | Sistem sekmesi, yalnızca açıkken ölçer |
|  | Sıcaklık | çıkarıldı | Çekirdek sürücüsü istiyor, hile korumalı oyunlarla çakışabilir |
|  | Takvim ve yaklaşan etkinlikler | yapıldı | Yaklaşanlar takvimdeki sınavlardır. Windows takvimi imzalı paket kimliği istiyor |
|  | Pomodoro, sayaç, kronometre, alarm | yapıldı | Sayaç sekmesi. Bilgisayar uykudaysa alarm uyanınca haber verir |
|  | Hızlı not ve yapılacaklar | yapıldı | Sağ paneldeki Notlar sekmesi |
|  | Pano geçmişi | yapıldı | Son 25 metin, yalnızca bellekte. Resimler alınmaz |
|  | Dosya rafı (sürükle bırak) | yapıldı | Yalnızca dosya yolu tutulur, dosya kopyalanır |
|  | Hava durumu | yapıldı | Open-Meteo, CC BY 4.0. Şehir seçilmeden istek gitmez |
|  | Kamera aynası | yapıldı | Varsayılan kapalı. Gerçek kamerayla denenmedi |
|  | Hesap makinesi ve birim çevirici | yapıldı | Türkçe sayı biçimi |
|  | Ders/sınav geri sayımı | yapıldı | Takvim sekmesinin Sınavlar bölümünde |
|  | Anlık çeviri | yapıldı | Kullanıcının kendi Gemini anahtarıyla. Geçerli anahtarla denenmedi |
|  | QR kod oluşturucu | yapıldı | QRCoder (MIT) |
|  | Telefondan dosya aktarımı (yerel ağ) | yapıldı | Varsayılan kapalı, her açılışta yeni gizli adres. Gerçek telefonla denenmedi |
|  | Telefon bildirimleri | çıkarıldı | Telefonda ayrı uygulama gerektiriyor |
|  | Maç skoru, döviz, kripto | yapıldı | Döviz sağ paneldeki kutuda (Frankfurter, Avrupa Merkez Bankası kurları). Maç ve kripto şimdilik yok |

### Canlı davranışlar

| Kod | Özellik | Durum | Not |
|---|---|---|---|
|  | Bildirimde genişleme | bekliyor | İmzalı paket kimliği istiyor, Aşama 2 başında karar |
|  | Ses/parlaklık tuşunda gösterge | yapıldı | Windows'un kendi göstergesi de görünmeye devam eder |
|  | Şarj ve kulaklık animasyonu | yapıldı | Şarj, pil azalması ve ses çıkışı değişimi. Fiş ve kulaklık takılarak denenmedi |
|  | İndirme ilerlemesi | yapıldı | İnen boyut gösterilir; toplamı tarayıcı dışarı bildirmiyor. Yalnızca İndirilenler klasörü |
|  | Gezgin'in kopyalama ilerlemesi | çıkarıldı | Dışarıdan okunamıyor |
|  | Mikrofon/kamera kullanım uyarısı | yapıldı | Windows'un gizlilik kaydından. Gerçek kamerayla denenmedi |
|  | Müziğe göre dalga ve renk | yapıldı | Çubuklar sesin yüksekliğini izler, renk kapaktan. Sessiz deneme sesiyle bakıldı, gerçek müzikle denenmedi |
|  | İki iş varsa adanın ikiye bölünmesi | yapıldı | İkinci iş adanın yanında ayrı hapta |
|  | Kopyalanan şeye göre öneri | yapıldı | Bağlantı ve işlem. Metin bilgisayardan çıkmaz |
|  | Toplantıda mikrofon susturma | yapıldı | Mikrofonu bütün uygulamalar için susturur. Gerçek görüşmede denenmedi |
|  | Mola ve su hatırlatma | yapıldı | Varsayılan kapalı. Süreleri dolana kadar beklenerek denenmedi |

### Ada fiziği ve görünümü

| Kod | Özellik | Durum | Not |
|---|---|---|---|
| A21 | Sekme değişince sıvı şekil geçişi | yapıldı | Kart esner, içerik kayarak gelir |
| A22 | Bölünürken damla gibi kopan bağ | yapıldı | İkinci iş adadan ince bir boyunla ayrılır, boyun incelip kopar |
| A23 | Boyuta göre değişen squircle köşeler | yapılamıyor | Köşe yarıçapı boyuta göre değişir ama tam squircle değil: cam katmanı yalnızca yuvarlak dikdörtgeni düşük maliyetle kırpar |
| A24 | Adanın yaklaşan imlece eğilmesi | yapıldı | İmleç yakındayken 3 piksele kadar |
| A25 | Dört boy: nokta, hap, kart, tam panel | yapıldı | Nokta ayarla açılır. Tam panel için açık karta basılı tut |
| A26 | Tekerlekle sekme, basılı tutunca büyüme, yana fırlatma | bekliyor | Tekerlek, basılı tutma ve ada iletisini fırlatma hazır. Windows bildirimini atma bildirim erişimine bağlı |
| A27 | Pil yüzdesi kadar dolan ışık halkası | yapıldı | Pil yüzdesi kadar dolan çizgi |
| A28 | Boştayken %1'lik nefes alma | yapıldı | Dakikada bir, üç saniyelik tek nefes |
| A29 | Adayı koparıp istenen yere yapıştırma | yapıldı | Açık kart sürüklenir, üst ortaya yaklaşınca yerine yapışır. Tek ekranla denendi |
| A30 | Dönen rakamlar | yapıldı | Saat ve sayaç |

### Ek canlı durumlar

| Kod | Özellik | Durum | Not |
|---|---|---|---|
| B12 | Derleme durumu | yapıldı | tidebar calistir komutuyla. Başarıda yeşil, hatada kırmızı ve titreme |
| B13 | GitHub Actions takibi | yapıldı | Herkese açık depolar, ayarlara depo adı yazılınca. Oturum istemez |
| B14 | Claude Code haberleri | yapıldı | Yapay zekâ panelindeki düğmeyle açılır. Gerçek Claude Code oturumuyla denenmedi |
| B15 | Bağlantı kopunca süre sayacı | yapıldı | Gerçek kopmayla denenmedi |
| B16 | USB doluluk çubuğu ve güvenli çıkarma | yapıldı | Yalnızca USB bellekler. Gerçek bellekle denenmedi |
| B17 | Caps Lock ve klavye dili göstergesi | yapıldı | Tuş dinlenmez, durum sorulur. Klavye dili değişimi denenmedi |
| B18 | RAM'i en çok kullanan uygulama uyarısı | yapıldı | Bellek %92 üstünde bir dakika kalınca. Gerçek dolulukla denenmedi |
| B19 | Bildirimleri gruplama | bekliyor | Bildirim erişimine bağlı |
| B19 | Adadan bildirime yanıt | çıkarıldı | Başka uygulamanın yanıt kutusu güvenilir şekilde kullanılamıyor |

## Aşama 3: Dock ve paneller


### Dock

| Kod | Özellik | Durum | Not |
|---|---|---|---|
|  | Pencere önizlemesi | yapıldı | Canlı küçük görüntü, tıklayınca açar, çarpıyla kapatır |
|  | Uygulama klasörleri | yapıldı | Sağ tık menüsünden klasöre taşınır |
|  | İndirilenler yığını | yapıldı | Son on dosya |
|  | Çöp kutusu | yapıldı | Boşaltırken Windows'un onay penceresi çıkar |
|  | Bildirim sayısı | bekliyor | Bildirim erişimine bağlı |
|  | Açılışta zıplama animasyonu | yapıldı |  |
|  | Mini müzik kontrolü | yapıldı |  |
|  | İkona dosya sürükleyip açma | yapıldı | Mağaza uygulamalarında yok, adada söylenir |
|  | Sağ tıkta son dosyalar | yapıldı | Windows'un kendi son dosyalar listesinden |
|  | DestZoo entegrasyonu | çıkarıldı | Kullanıcı kararıyla atlandı |
| C13 | Büyüme eğrisi ayarı | yapıldı | En büyük ikon, etki alanı, sertlik ve sönüm ayarları |
| C14 | Cam yansıma ve gerçek zamanlı gölge | yapıldı |  |
| C15 | Doldukça şişen çöp kutusu | yapıldı | Boşaltınca kâğıt sesi, ses uygulamada hesaplanır |
| C16 | Atılan ikonun duman olması | yapıldı |  |
| C17 | Saate göre uygulama dizilimi | yapıldı | Varsayılan kapalı, yalnızca bilgisayarda sayılır |
| C18 | CPU kullanımına göre kızaran hâle | yapıldı | Varsayılan kapalı |
| C19 | İkon paketi sistemi | yapıldı | Ayar klasöründeki paketler, resimler program adıyla |
| C20 | Tozlanan ve ağ bağlayan ikonlar | yapıldı | 14 gün açılmayan ikon |

### Sol panel

| Kod | Özellik | Durum | Not |
|---|---|---|---|
|  | Uygulama çekmecesi, favori klasörler, son dosyalar | yapıldı |  |
|  | Ders, Kod, Oyun çalışma alanları | yapıldı |  |
|  | Sanal masaüstü geçişi | çıkarıldı | Belgelenmemiş arayüz, Windows güncellemesiyle bozulabilir |
|  | Proje başlatıcı | yapıldı | Klasör, VS Code ve terminal |
|  | Git durumu ve son commitler | yapıldı |  |
|  | Ders programı ve sınav geri sayımı | yapıldı |  |

### Sağ panel

| Kod | Özellik | Durum | Not |
|---|---|---|---|
|  | Bildirim merkezi | bekliyor | İmzalı paket kimliği istiyor, Aşama 2 başında karar |
|  | Hızlı ayarlar | yapıldı | Ses, parlaklık, Wi-Fi, Bluetooth, pil. Wi-Fi ve Bluetooth kapatılıp açılarak denenmedi. Gece ışığının Windows'ta açık bir yolu yok, ayar sayfası açılır. Harici monitör parlaklığı yok |
|  | Boyutlandırılan widget alanı | yapıldı | Köşesinden çekilir, sağ tıkla taşınır |
|  | Claude ve Gemini paneli | yapıldı | Sonradan eklendi. Claude tokenları, limitten kalan, Gemini işleri, ortak günlük. Gemini geçerli anahtarla ve limitler gerçek Claude Code verisiyle denenmedi |
|  | Yapay zekâ sohbet paneli | yapıldı | Kullanıcının kendi Gemini anahtarıyla. Gerçek yanıt anahtar girilince denenecek |
|  | Yapışkan notlar | yapıldı |  |
|  | Alışkanlık takibi | yapıldı |  |
|  | Günün İngilizce kelimeleri | yapıldı | Liste uygulamanın içinde |
|  | Ekran görüntüsü | yapıldı | Varsayılan kapalı |
|  | Ekran kaydı | yapıldı | Varsayılan kapalı, sessiz MP4, kırmızı çerçeveyle |
|  | Renk seçici | yapıldı | Varsayılan kapalı |
|  | OCR | yapıldı | Varsayılan kapalı, bilgisayarda çözülür |

### Panel ekleri

| Kod | Özellik | Durum | Not |
|---|---|---|---|
| D08 | Lastik direnci ve yaylanma | yapıldı | Panelin başlığından çekilir |
| D09 | Boşluk tuşuyla hızlı dosya önizleme | yapıldı | Resim, metin, video ve ses |
| D10 | Kod parçacığı deposu | yapıldı |  |
| D11 | Ders bazlı klasör | yapıldı |  |
| E09 | Sesli not ve yazıya dökme | yapılamıyor | Windows'un konuşma tanıması Türkçe desteklemiyor, dış servise ses göndermek de kurallara aykırı. Yerine Windows+H ile yazdırma kullanılabilir |
| E10 | Panodaki metni yapay zekâyla işleme | yapıldı | Yapay zekâ panelindeki sohbette |
| E11 | Ekrandan alan seçip yapay zekâya sorma | yapıldı | Varsayılan kapalı. Alandaki yazı bilgisayarda çözülür, yalnızca metin gider |
| E12 | Ortam sesleri | yapıldı | Yağmur, deniz, rüzgâr, uğultu, beyaz gürültü |

## Aşama 4: Masaüstü ve görünüm

| Kod | Özellik | Durum | Not |
|---|---|---|---|
|  | Başlat menüsü | yapıldı | Sonradan eklendi. Uyku, yeniden başlatma ve kapatma gerçekten çalıştırılmadı |
|  | Spotlight tarzı arama (Alt+Space) | yapıldı | Windows+Alt+A. Alt+Space başka arama uygulamalarıyla, Ctrl+Alt+Boşluk Claude ile çakıştığı için kullanılmadı |
|  | Masaüstü ikonlarını gizleme ve gruplama kutuları | yapıldı | Varsayılan kapalı. Çökmede bekçi ikonları geri getirir |
|  | Canlı duvar kâğıdı | çıkarıldı | Masaüstü arkasına yerleşmenin belgeli yolu yok |
|  | Köşe kısayolları | yapıldı | Varsayılan kapalı |
|  | Pencere ızgarası | yapıldı | Sürüklerken Shift |
|  | Özel Alt+Tab | çıkarıldı | Global klavye dinleyicisi gerekiyor |
|  | Odak modu | yapıldı | Varsayılan kapalı |
|  | Özel bekleme ekranı | yapıldı | Varsayılan kapalı |
|  | Koyu/açık tema (saate göre) | yapıldı | Varsayılan kapalı |
|  | Duvar kâğıdından renk | yapıldı | Varsayılan kapalı |
|  | Minimal/neon/pixel/retro temalar | yapıldı |  |
|  | Düşük kaynak/oyun modu | yapıldı | Tam ekranda kendiliğinden açılır |
|  | Ayar yedekleme | yapıldı | Tek dosya, API anahtarı girmez |

### Masaüstü dünyası

| Kod | Özellik | Durum | Not |
|---|---|---|---|
| F09 | Hava durumunu yansıtan duvar kâğıdı | çıkarıldı | Canlı duvar kâğıdına bağlı |
| F10 | Güneş konumuna göre ışık ve gölge | çıkarıldı | Canlı duvar kâğıdına bağlı |
| F11 | Fareyle parallax | çıkarıldı | Canlı duvar kâğıdına bağlı |
| F12 | Müziğe tepki veren duvar kâğıdı | çıkarıldı | Canlı duvar kâğıdına bağlı |
| F13 | Pencere kapanma efektleri | çıkarıldı | Kapanan pencerenin görüntüsü kalmıyor, sürekli yakalama pahalı |
| F14 | Sallanan pencerenin diğerlerini küçültmesi | yapıldı | Varsayılan kapalı |
| F15 | Pencereyi küçük canlı kutuya çevirme | yapıldı | Pencere yerinde kalır, canlı görüntüsü köşede durur |
| F16 | Pencere düzenini kaydedip kurma | yapıldı | Arama kutusundan |
| F17 | Pencereleri kenarda istifleme | yapıldı | Canlı görüntülerle, arama kutusundan |

### Görsel detaylar

| Kod | Özellik | Durum | Not |
|---|---|---|---|
| G06 | İnce film greni | yapıldı | Varsayılan kapalı |
| G07 | İmlecin altında ışık lekesi | yapıldı |  |
| G08 | Cam kenarında ışık kırılması | yapıldı |  |
| G09 | Açık pencerenin rengine boyanma | yapıldı | Uygulamanın ikonundaki renk kullanılır, pencere içeriği okunmaz. Varsayılan kapalı |
| G10 | Tıklanan noktadan yayılan dalga | yapıldı |  |
| G11 | Saate göre uzayan gölgeler | yapıldı | Dock ikonlarında |
| G12 | CRT modu | yapıldı | Varsayılan kapalı |
| G13 | Mevsim ve özel gün temaları | yapıldı | Varsayılan kapalı |
| G14 | Canlı önizlemeli tema stüdyosu | yapıldı |  |
| G15 | İmleç paketleri ve imleç izi | yapıldı | Üç paket, varsayılan kapalı |

### Ses

| Kod | Özellik | Durum | Not |
|---|---|---|---|
| M01 | Etkileşimlere özel minik sesler | yapıldı | Varsayılan kapalı |
| M02 | Konuma göre soldan/sağdan gelen ses | yapıldı |  |
| M03 | Mekanik klavye sesi | çıkarıldı | Global klavye dinleyicisi, hile korumasıyla çakışabilir |
| M04 | Gece otomatik kısılma | yapıldı |  |
| M05 | Özel açılış ve kapanış melodisi | yapıldı | Varsayılan kapalı |

## Aşama 5: Akıllı özellikler ve istatistik

| Kod | Özellik | Durum | Not |
|---|---|---|---|
|  | Komut paleti | yapıldı | Windows+Alt+A. "parlaklığı 40 yap", "sesi 30 yap", "ders modunu aç" gibi yazılanı anlar |
|  | Türkçe sesli komut | yapılamıyor | Windows'ta internetsiz Türkçe tanıma yok. Yerine arama kutusundaki mikrofon düğmesi Windows'un sesle yazmasını açar |
|  | Saate veya Wi-Fi'ye göre otomatik profil | yapıldı | Kurallar ve profiller penceresi |
|  | Otomasyon kuralları | yapıldı | Saat, Wi-Fi, kulaklık, uygulama, şarj ve pil |
|  | İndirilenler klasörünü düzenleme | yapıldı | Önizleme, onay ve geri alma ile |
|  | Ekran süresi, uygulama kullanımı, odak puanı, haftalık özet | yapıldı | Varsayılan kapalı, yalnızca bilgisayarda, tek düğmeyle silinir |
| N01 | İpucu harfleriyle faresiz kullanım | yapıldı | Windows+Alt+F |
| N02 | Fare hareketi çizerek komut | çıkarıldı | Global fare dinleyicisi, hile korumasıyla çakışabilir |
| N03 | Touchpad'de üç/dört parmak hareketleri | çıkarıldı | Windows'un kendi hareketleriyle çakışıyor |
| N04 | Kamerayla el hareketi algılama | çıkarıldı | Sürekli kamera ve yüksek CPU |
| N05 | Telefonu uzaktan kumanda yapma | yapıldı | Varsayılan kapalı. Telefondan dosya alma bağlantısının tek kullanımlık adresiyle çalışır |
| N06 | Metin kısaltmaları | çıkarıldı | Global klavye dinleyicisi, hile korumasıyla çakışabilir |
| O01 | Panik tuşu | yapıldı | Windows+Alt+X, ikinci basış geri getirir |
| O02 | Ekran paylaşırken bildirim ve notları gizleme | yapıldı | Varsayılan kapalı. Tidebar'ın kendi pencerelerini gizler, başka uygulamaların bildirimine karışmaz |
| O03 | Pano geçmişine parola düşmesini engelleme | yapıldı | Parolaya benzeyen metin pano geçmişine alınmaz |
| O04 | Telefon uzaklaşınca kilitleme | çıkarıldı | Bluetooth sinyali mesafeyi güvenilir vermiyor |
| O05 | İnternete bağlanan uygulamalar listesi | yapıldı | Açık TCP bağlantıları, trafiğin içine bakmaz |

## Aşama 6: Eğlence ve geliştirici

| Kod | Özellik | Durum | Not |
|---|---|---|---|
|  | Adada mini oyunlar (yılan, 2048) | yapıldı |  |
|  | Seri ve rozet sistemi | yapıldı | On altı rozet, üçü gizli |
|  | Ses efektleri paketi | yapıldı | Su, ahşap ve retro. Hepsi Tidebar'ın kendi hesapladığı sesler |
|  | Easter egg'ler | yapıldı | Arama kutusuna çay, 42 veya zar at yaz |
|  | Eklenti sistemi | yapıldı | Klasör ve eklenti.json. İzin verilmeden çalışmaz, dosyası değişirse yeniden izin ister |
|  | Tema içe/dışa aktarma | yapıldı | Tema stüdyosunda |
|  | İlk açılış kurulum sihirbazı | yapıldı | Dört adım, arama kutusundan yeniden açılır |
|  | Port ve çalışan sunucu görüntüleyici | yapıldı | Tarayıcıda açma ve onaylı durdurma |
| K05 | Adanın ruh hâli | yapıldı | Gece 2-6 arası uykulu, işlemci otuz saniye %90 üstündeyse panik |
| K06 | İhmal edilince küsen ada | yapıldı | Üç gün uğranmazsa. Ayardan kapanır |
| K07 | Farenin kat ettiği mesafe | yapıldı | Varsayılan kapalı, ekran süresi penceresinde görünür |
| K08 | Konami koduyla ters dönen arayüz | yapıldı | Yalnızca Tidebar'ın kendi pencereleri döner |
| K09 | Yer çekimi modu | yapıldı | İkonların kopyaları ayrı bir ekranda düşer, gerçek masaüstüne dokunulmaz |
| K10 | Aylık bilgisayar karnesi | yapıldı | Ekran süresi penceresinde |

## Aşama 7: Tasarım ve ikinci tur

| Kod | Özellik | Durum | Not |
|---|---|---|---|
| T1 | Tek yazı ölçeği | yapıldı | Altı basamak |
| T2 | Tek köşe ve boşluk ölçeği | yapıldı |  |
| T3 | Üç basamaklı gölge | yapıldı | Ada ve dock, paneller, menüler |
| T4 | Boş listelerde resim ve düğme | yapıldı |  |
| T5 | Parlak zeminde kendini koyulaştıran cam | yapıldı | Ekran görüntüsü almaz. Arkada pencere varsa en kötü durum, yoksa duvar kâğıdının o bölgesi esas alınır |
| T6 | Ortak hareket dili | yapıldı | Kapanış açılıştan kısa |
| T7 | Satırların sırayla gelmesi | yapıldı |  |
| T8 | Tidebar'ın kendi simgeleri | yapıldı | 109 simge, araclar/simge-yazitipi.py üretir |
| T9 | Seçili sekmede dolu simge | yapıldı |  |
| T10 | Temalı başlık çubuğu | yapıldı | Windows 10'da yalnızca koyu veya açık olur |
| T11 | Küçük masaüstü resimli tema galerisi | yapıldı |  |
| T12 | Bölümlü ve aramalı ayarlar | yapıldı |  |
| T13 | Canlı modül kartları | yapıldı | Fare üstüne gelince oynar |
| T14 | Sıkışık, normal ve ferah aralık | yapıldı |  |
| T15 | Tidebar'a özel yazı boyu | yapıldı | %90 ile %140 arası |
| T16 | Beş yeni tema | yapıldı |  |
| T17 | Bütün tema duvar kâğıdından | yapıldı | Varsayılan kapalı |
| T18 | Tema dalgası | yapıldı |  |
| T19 | Renk körü dostu durumlar | yapıldı | Anahtarlarda onay çizgisi, isteğe bağlı mavi turuncu |
| T20 | Sıvı cam kenarı | yapıldı | Işık halkası olarak. Arkadaki görüntüyü gerçekten bükmek ekran yakalama gerektirdiği için yapılmadı |
| T21 | Haber gelince dönen ışık | yapıldı |  |
| T22 | Çöken ve yaylanan düğmeler | yapıldı |  |
| AD1 | Özet sayfası | yapıldı | Hava, sıradaki ders, çalan şarkı ve bugünün işi; ada bu sayfayla açılır |
| AD2 | Sekme çubuğu düzeni ve seçili sekmenin adı | yapıldı |  |
| AD3 | Sekme grupları | yapıldı | Beş grup. "Gruplu sekmeler" kapatılınca hepsi yan yana durur |
| AD4 | Hapta ne görüneceğini seçme | yapıldı | Hava, pil, sıradaki ders veya tarih |
| AD5 | Hapa sağ tık menüsü | yapıldı | Müzik, ses, sayaç, ekran görüntüsü, ayarlar ve saatin yanındaki bilgi |
| AD6 | Yeni müzik kartı | yapıldı | Kapağın renginde zemin, plak gibi dönen kapak |
| AD7 | Dalgalı ilerleme çubuğu | yapıldı |  |
| AD8 | Senkronlu şarkı sözleri | yapıldı | Kullanıcının koyduğu .lrc dosyalarından. İnternetten söz indirmek kaynağın koşulları onaylanmadan eklenmedi |
| AD9 | Suyla dolan pomodoro | yapıldı |  |
| AD10 | Ders zili | yapıldı | 10 dakika önce haber, ders sürerken adanın altında ince çizgi |
| AD11 | Neyi kaçırdım listesi | yapıldı | Son 30 ileti, yalnızca bellekte. Adadaki sekmeden sağ üst köşe menüsüne taşındı (GZ1) |
| AD12 | Son dakikanın işlemci ve ağ grafikleri | yapıldı |  |
| AD13 | Hareketli hava kartı | yapıldı |  |
| AD14 | Gün doğumu, batımı ve ay evresi | yapıldı | Ay evresi hesaplanır, birkaç saat yanılabilir |
| AD15 | Aynı anda birkaç adlı sayaç | yapıldı | "çay 5" yazınca başlar, en çok 12 sayaç |
| AD16 | Adaya metin bırakma | yapıldı | Yapılacak, not, QR ve çeviri. Metin yalnızca düğmeye basınca gider |
| AD17 | Saat yüzleri | yapıldı | Rakamlı, ibreli, yazıyla, ikili, kum saati |
| AD18 | Windows bildirimleri | yapılamıyor | Windows yalnızca imzalı paket kimliği olan uygulamaya bildirimleri okutur. İmza sertifikası gerekir, satın alınmadı |
| AD19 | Dünya saatleri | yapıldı | 66 şehir, internete bağlanmaz |
| DK1 | Dock solda veya sağda | yapıldı |  |
| DK2 | Dock ayraçları | yapıldı | Sağ tık menüsünden |
| DK3 | Dock widget'ları | yapıldı | Saat, hava, pil ve çalan şarkı; her biri ayrı kapanır |
| DK4 | Dock profilleri | yapıldı | Genel, Ders, Kod, Oyun |
| DK5 | Dock klasörleri | yapıldı | İkonu ikonun üstüne bırakınca klasör olur |
| DK6 | Orta tık ve tekerlek | yapıldı | Orta tık yeni pencere, tekerlek pencereler arasında gezer |
| DK7 | Dock zemini seçenekleri | yapıldı | Cam, tek hap, ayrı baloncuklar, zeminsiz |
| DK8 | Çalışıyor işareti seçenekleri | yapıldı | Nokta, çizgi, ışıltı, her pencereye bir nokta |
| DK9 | Tek renk ikonlar | yapıldı |  |
| DK10 | Klasörün yelpaze veya ızgara açılması | yapıldı |  |
| DK11 | İkonda uygulama sesi | yapıldı | Ses çalan uygulamanın ikonunda rozet, üstünde tekerlekle düzeyi değişir |
| DK12 | Su yüzeyi | yapıldı | Varsayılan kapalı |
| DK13 | Dosya yaklaşınca açılan çöp kutusu | yapıldı |  |
| BA1 | Aramada önizleme bölmesi | yapıldı | Metin, resim, klasör ve belge. Yalnızca buluttaki dosyalar indirilmez |
| BA3 | Emoji ve sembol bulma | yapıldı | "emoji kalp", "sembol ok" |
| BA4 | Web kısayolları | yapıldı | "yt lofi", "g hava durumu" |
| BA5 | Döviz | yapıldı | Günlük kurla, 3 saat saklanır |
| BA6 | Zincirleme komutlar | yapıldı | "sessiz, sonra yt lofi". Bir parça anlaşılmazsa hiçbiri çalışmaz |
| BA7 | Öğrenen sıralama | yapıldı | Yalnızca bilgisayarda durur, "arama-unut" ile silinir |
| BA8 | Windows ayar sayfaları | yapıldı |  |
| BA9 | Başlat düzenleri | yapıldı | Liste, ızgara, tam ekran |
| BA10 | Başlat grupları | yapıldı | Kutuyu kutunun üstüne bırakınca grup olur |
| BA11 | Kendi komutların | yapıldı | Adreste {} varsa yazılan metin oraya gelir |
| PL1 | Masaüstü widget'ları | yapıldı | Pencerelerin altında durur, ekran paylaşılırken gizlenir |
| PL2 | Widget galerisi ve boyutları | yapıldı | 10 kutu, üç boy |
| PL6 | Kanban | yapıldı | Sürükleyerek, menüden veya ok tuşlarıyla |
| PL7 | Biçimli ve aranabilir notlar | yapıldı | Başlık, madde, iş, alıntı ve kod |
| PL8 | Çizim tahtası | yapıldı | Çizim kendiliğinden saklanır, PNG olarak kaydedilir |
| PL13 | GitHub katkı haritası ve son depolar | yapıldı | Oturum istemez, yalnızca herkese açık bilgiler |
| PL14 | İzleme ve okuma listesi | yapıldı |  |
| PL15 | Kendi ortam sesi karışımın | yapıldı | Beş ses birlikte çalar, düzeyleri ayrı |
| PN1 | Kendi pencere ızgaranı çizme | yapıldı | Ayarlardan veya aramadan açılır, fareyle çizilir; Shift ile sürüklerken görünür |
| PN2 | Hep üstte tutma | yapıldı | Dock sağ tık menüsünde; kapanınca geri alınır |
| PN3 | Pencere saydamlığı | yapıldı | Dock sağ tık menüsünde dört düzey; kapanınca geri alınır |
| PN4 | Odak bekçisi | yapıldı | Dock menüsünde "Odakta uyar"; en sık üç dakikada bir hatırlatır |
| PN5 | Odak raporu | yapıldı | İstatistik penceresinin Odak sekmesi; yalnızca yerel |
| PN6 | Tek tuşla sahne | yapıldı | Ctrl+Alt+Shift+1 ile 9 arası veya arama |
| PN7 | Aramada açık pencereler | yapıldı | Arama kutusunda |
| PN8 | Her ekrana ayrı dock | yapıldı | Kapalı gelir. İkinci ekran olmadığı için iki ekranda denenmedi |
| GL1 | Hafif mod düğmesi | yapıldı | Hızlı ayarlarda ve aramada; kapatınca önceki seçimler geri gelir |
| GL2 | Bellek diyeti | yapıldı | Paneller açıldıktan sonra 194 MB yerine 85 MB ölçüldü, ayarlardan kapatılabilir |
| GL3 | Sağlık sayfası | yapıldı | Ayarlardan veya aramadan "sağlık" ile açılır |
| GL8 | İngilizce arayüz | yapıldı | Sürüm notları, komut satırı aracı, günlük kayıtları ve emoji adları Türkçe kalır |
| GL9 | Tanıtım sayfası | bekliyor | Sayfa ve videosu `docs` klasöründe hazır. Yayına açılması kaldı |
| GL12 | winget ile kurulum | bekliyor | Paket tanımını üreten `araclar/winget.ps1` hazır. İlk sürüm yayımlanınca winget deposuna gönderilecek |
| YN1 | Tidebar yönetim ekranı | yapıldı | Ayarlardan, dock menüsünden veya aramada "yönetim" ile açılır. Köşeler, hazır yerleşimler ve geri alma da burada |
| YN16 | Müzik pikabı | yapıldı | Müzik sekmesinde büyük, kapalı adada küçük. Kapağı oynatıcı vermezse nota simgesi görünür |
| YN17 | Kalan Claude limiti | yapıldı | Claude Code'un kendi komutundan okunur, token harcamaz. Gemini üyeliğinin kotası okunamıyor |
| YN18 | Küçük dock ve dock boyu ayarı | yapıldı | Varsayılan 36, aralık 28-56 |
| YN3 | Adanın boyu ve köşeleri | yapıldı | Yönetim ekranında dört sürgü: kapalı en ve boy, açık en, köşe |
| YN5 | Her parçaya ayrı renk ve saydamlık | yapıldı | Ada, dock, yan paneller, menüler. Yazı okunmayacaksa renk temaya yaklaşır |
| YN6 | Kısayol tuşlarını seçme | yapıldı | Dört genel kısayol. Acil çıkış ve sahne kısayolları sabit |
| YN7 | Saate veya uygulamaya göre yerleşim | yapıldı | Koşul 5 saniyede bir bakılır. Elle yapılan değişiklik korunur |
| YN19 | Sağ altta masaüstü düğmesi | yapıldı | İmleç yaklaşınca çıkar, uzaklaşınca kapanır |
| DO1 | Etiketli dock | yapıldı | Öndeki uygulamanın adı ikonunun yanında, ayrı kapatılır |
| DO2 | Dock durum parçası | yapıldı | Saat, internet, ses ve pil; tıklama, tekerlek ve orta tık |
| DO3 | Dock akıllı bölme | yapıldı | Sıra: süren iş, çalan şarkı, üç saat içindeki ders |
| DO4 | Eş boy ikonlar ve kayan vurgu | yapıldı | İki ayrı ayar |
| DO5 | Dock'ta dosya bırakma yerleri | yapıldı | Raf, telefon ve onaylı çöp kutusu; yalnızca alttaki dock'ta |
| DO6 | Gizlenince incelen dock | yapıldı | Ayrı kapatılır |
| DO7 | İndirme halkası | yapıldı | Tarayıcılar toplam boyu bildirmediği için yüzde yerine sayı ve dönen halka |
| DO8 | Uygulamanın pencereleri birlikte | yapıldı | Sağ tık menüsü ve Shift ile tıklama |
| SN3 | Telefonla ortak pano | yapıldı | Bağlantı açıkken, düğmeye basınca |
| SN4 | Telefonda not ve görevler | yapıldı | Notlar sekmesindekiler |
| SN5 | Bilgisayardan telefona dosya | yapıldı | Yalnızca seçilen dosyalar görünür |
| SN6 | Web sayfasını telefonda sürdürme | yapıldı | Adres yalnızca komut verilince okunur |
| BR1 | Odak görünümü | yapıldı | Pomodoro sürerken; imleç gelince parça eski hâline döner |
| BR2 | Çalan şarkının rengi | yapıldı | Kapağı veren oynatıcılarda, Müzik dalgası açıkken |
| BR4 | Görevi takvime sürükleyip saat ayırma | yapıldı | Yeni haftalık takvim penceresi; sağ tıkla ve klavyeyle de olur |
| BR5 | Öğe taşıma | yapıldı | Görev, kart ve metinler; başka uygulamadan gelen metin kopyalanır |
| BR6 | Etiketler | yapıldı | #etiket yazılır, dosyalar pencereye sürüklenir |
| BR7 | Birlikte hareket | yapıldı | Hareketi azalt açıkken çalışmaz |
| SN1 | Google Takvim, salt okunur | yapıldı | Gizli iCal adresiyle; adres DPAPI ile şifreli, adresi kullanıcı ekler |
| AA2 | Kopyalama ve arşiv ilerlemesi | yapıldı | Windows'un ve arşiv programının ilerleme penceresindeki yüzde okunur; penceresi yüzde yazmayan program görünmez |
| AA3 | Kulaklık haberi | yapıldı | Pil yalnızca Windows biliyorsa yazılır |
| AA4 | Hızlı not satırı | yapıldı | Windows+Alt+N, değiştirilebilir |
| AA5 | İki iş yan yana | yapıldı | Tıklanınca iş yapan ikinci iş yanda ayrı hapta kalır |
| PC1 | Canlı pencere seçici | yapıldı | Windows+Alt+W, Alt+Tab'a dokunmaz |
| PC2 | Pencere çiftleri | yapıldı | Arama kutusu ve sol paneldeki çalışma alanları |
| PC3 | Sanal masaüstü adları ve renkleri | yapıldı | Yalnızca Tidebar'da görünür; Windows kendi adlarını değiştirmek için açık bir yol vermiyor |
| PC4 | Masaüstünü düzenleme | yapıldı | Önizleme, onay ve geri alma var; kısayollar yerinde kalır |
| PC5 | Pencerelerin arkasına bakma | yapıldı | Masaüstü düğmesine basılı tutunca |
| GR1 | Görünümü tek dosyada paylaşma | yapıldı | Tema, yazı, ölçüler, Başlat bölümleri ve yerleşim; uygulama listesi, not, şehir, kısayol girmez. Yabancı dosya kamera gibi modülleri açamaz |
| GR2 | Yazı tipi seçimi | yapıldı | Bilgisayardaki, Türkçe harfleri olan yazı tipleri |
| GR3 | Hareket hızı | yapıldı | Çok yavaştan çok hızlıya beş basamak |
| GR4 | Panel eni ve boyu | yapıldı | 360-560 en, 480-1200 boy |
| GR5 | Başlat menüsü bölümleri | yapıldı | Sabitler, uygulama listesi, kısa yollar ve güç düğmeleri sıralanır veya gizlenir |
| GR6 | Yeni saat yüzleri | yapıldı | Halkalar, Güneşin yolu, Yapraklı |
| GR7 | Mevsim temaları genişledi | yapıldı | Yedi yeni özel gün ve dini bayramlar (hesapla, bir gün oynayabilir), bütün temayı mevsimden üretme, özel gün selamı |
| GR8 | Hazır görünüm paketleri | yapıldı | Sade, Oyuncu, Öğrenci, Retro |
| SN2 | İki bilgisayar arası eşitleme | yapıldı | Kullanıcının seçtiği bulut klasörü; öğe öğe birleşir, her bilgisayar kendi dosyasını yazar, çakışan metnin eskisi kopya not olur. Yol, kısayol, anahtar ve gizlilik modülleri eşitlenmez |
| SN7 | Kanban ve GitHub issue'ları | yapıldı | Farklar önce listelenir, yalnızca seçilen ve onaylananlar uygulanır; anahtarı kullanıcı girer, DPAPI ile şifreli |
| SN8 | Notları Notion'a yollama | yapıldı | Not defterinden, seçilen sayfanın altına yeni sayfa; anahtarı kullanıcı girer, DPAPI ile şifreli |
| VR6 | Açılışı yavaşlatan programlar | yapıldı | Windows'un kendi ölçümü yönetici izni istediği için Tidebar ölçer; açılıştan iki dakika sonra bir kez. Kapatma geri alınabilir |
| YN20 | Araçlar sol alt köşede | yapıldı | Çöp kutusu, indirilenler ve müzik düğmesi ayrı bir grupta; yerleri Yönetim ekranından değişir, dock yandaysa dock'a geçer |
| YN21 | Yapay zekâ paneli yenilendi | yapıldı | Oturumlar, Limit, Bugün, 7 gün ve 30 gün sekmeleri; Codex yalnızca kaydı varsa görünür, Gemini API'si kalan kotayı vermediği için istek sayısı yazılır |
| YN22 | Gemini'nin kalan limiti | yapıldı | Google'ın Antigravity komut satırı aracı kuruluysa üyelik limiti okunur, yalnızca panel açıkken ve en sık beş dakikada bir; ücretsiz planda yalnızca haftalık limit gelir, 5 saatlik alan gerçek hesapla denenmedi |
| YN23 | Dock: dolu zemin | yapıldı | Dock'un ve sol alt grubun camı en az %90 dolu; parça doluluğu elle seçildiyse o geçerli |
| YN24 | Pencereler dock'un önünde biter | yapıldı | Windows'un belgeli uygulama çubuğu yolu (SHAppBarMessage); kapanınca veya çökünce yer kendiliğinden geri gelir. Varsayılan değil, "Dock ne zaman gizlensin" ayarından seçilir |
| YN25 | Uygulama adı ikonun üstünde | yapıldı | Ad 1,6 saniye görünür, dock genişlemez |
| YN26 | Dock: bölüm çizgileri | yapıldı | Sabitlenenler, yalnızca açık olanlar ve durum bölümü ayrılır; çizgiler sürüklenmez, ayara yazılmaz |
| YN27 | Dock: aynı kutuda ikonlar | yapıldı | Kendisi kare olan ikon kutuyu doldurur, ötekiler ortasında durur |
| YN28 | Dock: sırayla gelen ikonlar | yapıldı | Hareketi azalt açıkken çalışmaz |
| YN29 | Dock: ayarlar düğmesi | yapıldı | Sol alt grupta; sağ tıkla yönetim ekranı |
| SD1 | Ses, parlaklık ve pil tek yerde | yapıldı | Hızlı ayarlar; uygulama sesleri, güç modu ve Bluetooth pilleri de orada |
| SD2 | Notlar ve yapılacaklar tek yerde | yapıldı | Sağ panelin Notlar sekmesi; sekme veya panel kapalıysa adada durur |
| SD3 | Takvim, sınavlar ve dersler tek sekmede | yapıldı | Adadaki Takvim sekmesi |
| SD4 | Uygulama listesi yalnızca Başlat'ta | yapıldı | GitHub da Projeler sekmesine girdi |
| SD5 | Adadan hızlı işlemler ve hakkında çıktı | yapıldı | Ayarlarda zaten var; dünya saatleri Saat sekmesinde |
| SD6 | Yapay zekâ sohbeti sağ üstteki panelde | yapıldı | Limitler ve sohbet aynı yerde |
| SD7 | Bütün ayarlar tek pencerede | yapıldı | Yerleşim, kısayollar ve sağlık soldaki menüde, hazır görünümler Görünüm bölümünde |
| YE1 | Başlat araması ile komut kutusu birleşti | yapıldı | Windows+Alt+A Başlat menüsünü açar; Başlat kapalıysa eski arama kutusu çıkar |
| YN30 | Dock: arka planda çalışanlar | yapıldı | Windows'un bildirim alanı kaydı çalışan süreçlerle eşleşir; simgenin kendi sağ tık menüsü Windows'tan alınamadığı için açma ve onaylı kapatma var. Windows'un kendi parçaları listelenmez |
| YN31 | Dock: Adacıklar görünümü | yapıldı | Başlat, uygulamalar ve durum ayrı kapsüllerde; sol alt grup tek düğmeye toplanır, imleç veya sürüklenen dosya gelince açılır. Bu zeminde ikon kutusu, gölge ve yansıma çizilmez |
| YN32 | Hızlı ayarlar: kapsüller | yapıldı | Gece ışığını açıp kapatmak için Windows'ta resmî bir yol yok; ayar sayfası dişli menüsünden açılır, yerinde Odak modu var |
| YN33 | Başlat: adacık görünümü | yapıldı | Kartta sabitlenenler, sonra çok açılanlar, dock'takiler ve ekran süresinde öne çıkanlar; ızgara ve tam ekran yalnızca eski tasarımda |
| YN34 | Yan paneller: çekmece | yapıldı | Kenara yapışık ve tam boy; panel boyu ayarı yalnızca eski tasarımda geçerli |
| YN35 | Ada: ayrı kapsüller | yapıldı | Şarkı, saat ve süren iş yan yana; kapsüle tıklayınca kendi sekmesi açılır |
| YN36 | Yan paneller: kenara yaklaşınca açılma | yapıldı | Kenarın orta bölümünde çalışır; fare tuşu basılıyken ve tam ekranda açılmaz |
| YN37 | Sol alt grup: hafif mod düğmesi | yapıldı | Açıkken simgesi vurgu renginde; dock yandayken dock'un içinde durur |
| YN38 | Ada: müziği küçük oynatıcıda sabitleme | yapıldı | Varsayılan olarak kapalı; müzik yokken, tam ekranda ve ada üstüne açılınca gizlenir |
| YN39 | Ada: sade ana sayfa | yapıldı | Gün, hava ve sıradaki ders, iş, iki hafta içindeki sınav; şarkı sol kapsülde yazdığı için buradan kalktı |
| YN40 | Sabitlenen müzik: ilerleme çizgisi ve tekerlekle ses | yapıldı | Süresi bilinmeyen yayında çizgi görünmez; Ctrl ile tekerlek Windows'un sesini değiştirir |
| YN41 | Ayarlar: kısa sayfa | yapıldı | On seçenek ve Yerleşim; kalanı Tüm ayarlar düğmesinde |
| YN42 | Akıcı açılış | yapıldı | Hafif modda menüler 60 kare açılır; yan panellerin ilk açılışı ölçümde 1064 ms yerine 93 ms |
| GE1 | Kasma dedektifi | yapıldı | Öndeki uygulama ve Windows'un parçaları sayılmaz; ölçüm süreçleri açmadan tek çağrıyla yapılır, oyunda kapanır |
| GE2 | Disk temizliği | yapıldı | Seçilenler onayla çöp kutusuna gider; buluttaki dosyalara, git projelerine ve kalacak kopyaya dokunulmaz |
| HK2 | Program güncelleyici | yapıldı | winget kullanır; yalnızca seçilenler onaydan sonra sırayla kurulur |
| SU1 | Araç menüsü: ekran araçları | yapıldı | Sol üst köşede açılır; kapalı araç basınca açılmayı sorar |
| SU2 | Araç menüsü: bakım | yapıldı | Sistem sekmesindeki üç düğme buraya taşındı |
| SU3 | Araç menüsü: gizlilik | yapıldı | Panik tuşu, kamera aynası, internete bağlı uygulamalar |
| SU4 | Araç menüsü: geliştirici | yapıldı | Çalışan sunucular, kod parçacıkları, projeler ve GitHub |
| SU7 | Ekran cetveli | yapıldı | Saydam örtüdür, ekran görüntüsü almaz |
| GZ1 | Sağ üst köşede kaçırdıkların | yapıldı | Adanın iletileri listelenir; Windows bildirimleri imzasız uygulamaya okutulmadığı için Windows'un kendi listesine düğme var |
| GZ4 | Çember menü | yapıldı | Basılı tut ve bırak veya kısa basıp tıkla; sekiz dilim araç veya uygulama olabilir |
| MO1 | Müzik: kaynak seçme | yapıldı | Seçim Tidebar kapanana kadar geçerli; seçilen uygulama kapanınca Windows'un öne koyduğu gelir |
| MO2 | Müzik: karıştır ve tekrarla | yapıldı | Yalnızca oynatıcı izin veriyorsa görünür |
| MO3 | Müzik: on saniye geri ve ileri | yapıldı | Tarayıcı videoyu da müzik diye bildirdiği için geniş kapağa ve yirmi dakikadan uzun süreye bakılır |
| MO4 | Müzik: yalnızca çalan uygulamanın sesi | yapıldı | Pikabın üstünde tekerlek |
| MO5 | Müzik: pikaptan uygulamayı açma | yapıldı | Penceresi kapalıysa uygulama yeniden açılır |
| MO6 | Müzik sekmesi: yeni yerleşim | yapıldı |  |
| MO7 | Müzik: plak değişme hareketi | yapıldı | Animasyonlar azaltılmışsa kapak doğrudan değişir |
| MO8 | Büyük müzik modu | yapıldı | Fişe takılıyken ve çalarken ekran kararmaz |
| SM1 | Sabitlenen müzik: köşe modu | yapıldı | Alt köşelerde dock araçlarının ve masaüstü düğmesinin üstünde durur |
| SM2 | Sabitlenen müzik: kenar modu | yapıldı | Şarkının adı ipucunda yazar |
| SM3 | Sabitlenen müzik: yapışma izi | yapıldı |  |
| SM4 | Sabitlenen müzik: tekerlekle boy | yapıldı | Ses Ctrl ile tekerleğe geçti |
| SM5 | Sabitlenen müzik: kenara saklanma | yapıldı | Uç, yan panelin açıldığı orta bölüme konmaz |
| SM6 | Sabitlenen müzik: okunaklı zemin | yapıldı | Görünüm ayarında adanın doluluğu elle seçildiyse o geçerlidir |
| SB1 | Sabitlenen sayaç | yapıldı | Köşede halka, kenarda çubuk, bitince büyür; kapalı gelir |
| SB2 | Sabitlenen yapılacaklar | yapıldı | Sıradaki üç iş; kapalı gelir |
| SB3 | Küçük karta dönüşen yapışkan not | yapıldı | Kapalı gelir, nottaki küçültme düğmesi açar |
| SB4 | Sabitlenen indirme ve kopyalama | yapıldı | Yalnızca iş sürerken görünür; indirmenin toplam boyu bilinmediğinden yüzde yerine inen kısım yazar |
| SB5 | Sabitlenen Claude ve Gemini limiti | yapıldı | Yalnızca limiti bilinen araç gösterilir |
| YS2 | Küçük kutuların kenetlenmesi | yapıldı | Birlikte taşınır, sağ tıkla çözülür |
| YS3 | Küçük kutuyu köşeye fırlatma | yapıldı |  |
| YS4 | Altında çalışırken çekilme | yapıldı | Tuşlar okunmaz; yazı imlecinin yerini bildirmeyen uygulamada yalnızca tıklamayla çalışır |
| YS5 | Her uygulamada ayrı yer | yapıldı | En çok 40 uygulama |
| SM7 | Sabitlenen müzik: köşede dönen plak | yapıldı | Sağ tık menüsünden |
| SM8 | Sabitlenen müzik: şarkı sözü | yapıldı | Söz klasöründe .lrc dosyası olan şarkılarda |
| SM9 | Sabitlenen müzik: çizgiyle gezme | yapıldı | Oynatıcı izin veriyorsa |
| SM10 | Sabitlenen müzik: şarkı değişince ad | yapıldı | Kenara saklanmışken |
| HR1 | Küçük kutuların akarak dönüşmesi | yapıldı |  |
| HR2 | Kenara yapışınca esneme ve ses | yapıldı | Ses, uygulamanın ses ayarına uyar |
| HR3 | Her kutuya ayrı saydamlık | yapıldı |  |
