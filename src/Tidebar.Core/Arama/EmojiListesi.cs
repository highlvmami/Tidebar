namespace Tidebar.Core.Arama;

/// <summary>Türkçe adlarıyla emoji ve semboller. "emoji gül" veya "sembol ok" yazınca aranır.</summary>
public static class EmojiListesi
{
    public sealed record Im(string Yazi, string Ad);

    // Her satır: im, ardından adı ve aranabilecek sözcükler.
    private const string Emojiler = """
        😀 gülen yüz sevinç gül
        😂 kahkaha gülmekten ağlama gül
        🤣 yerlere yatma gülme
        🙂 hafif gülümseme
        😉 göz kırpma
        😊 utangaç gülümseme
        😍 kalpli göz âşık
        🥰 kalpli gülümseme sevgi
        😘 öpücük
        😜 dil çıkarma şaka
        🤔 düşünen yüz
        🤨 kaş kaldırma şüphe
        😐 ifadesiz yüz
        🙄 göz devirme
        😏 sırıtma
        😴 uyuyan yüz uyku
        😌 rahatlama huzur
        😎 güneş gözlüklü havalı
        🤓 inek gözlüklü çalışkan
        🥳 parti kutlama yüzü
        😢 üzgün ağlayan yüz
        😭 hüngür hüngür ağlama
        😡 kızgın öfkeli yüz
        🤯 beyni yanma şok
        😱 korku çığlık
        😨 korkmuş yüz
        😰 soğuk terleme endişe
        😅 terli gülme
        🥺 yalvaran yüz
        😬 diş sıkma gergin
        🤐 fermuarlı ağız sus
        🤫 sessiz ol şşş
        🤗 sarılma kucak
        🤤 salya iştah
        😷 maske hasta
        🤒 ateşli hasta
        🤢 mide bulantısı
        🥶 donmuş soğuk
        🥵 sıcaktan bunalma
        😇 melek
        😈 şeytan
        💀 kurukafa ölüm
        👻 hayalet
        🤖 robot
        💩 kaka
        🤡 palyaço
        👋 el sallama merhaba selam
        👍 beğeni tamam başparmak
        👎 beğenmeme kötü
        👌 mükemmel tamam işareti
        ✌️ zafer barış iki parmak
        🤞 şans parmak çapraz
        🤟 seni seviyorum işareti
        🤘 rock işareti
        👏 alkış bravo
        🙌 yaşasın eller havada
        🙏 rica dua teşekkür lütfen
        🤝 el sıkışma anlaşma
        💪 kas güç spor
        ✍️ yazan el
        👀 gözler bakma
        🧠 beyin
        🫡 selam asker
        🤷 bilmiyorum omuz silkme
        🤦 yüzüne vurma of
        🏃 koşan insan
        🧑‍💻 yazılımcı bilgisayar başında
        🧑‍🎓 öğrenci mezun
        ❤️ kırmızı kalp aşk sevgi
        🧡 turuncu kalp
        💛 sarı kalp
        💚 yeşil kalp
        💙 mavi kalp
        💜 mor kalp
        🖤 siyah kalp
        🤍 beyaz kalp
        💔 kırık kalp
        💕 iki kalp
        💯 yüz puan tam
        🔥 ateş alev harika
        ✨ parıltı ışıltı
        ⭐ yıldız
        🌟 parlayan yıldız
        💥 patlama
        💫 baş dönmesi yıldız
        💦 su damlaları ter
        💤 uyku zzz
        🎉 kutlama konfeti parti
        🎊 konfeti topu
        🎂 doğum günü pastası
        🎁 hediye
        🎈 balon
        🏆 kupa şampiyon
        🥇 altın madalya birinci
        ⚽ futbol topu
        🏀 basketbol topu
        🏐 voleybol topu
        🎮 oyun kolu
        🎯 hedef dart
        🎲 zar
        🎵 nota müzik
        🎧 kulaklık müzik
        🎸 gitar
        🎹 piyano
        🎤 mikrofon şarkı
        🎬 film klaket
        📷 fotoğraf makinesi kamera
        🎨 resim palet sanat
        🌹 gül çiçek
        🌸 kiraz çiçeği
        🌻 ayçiçeği
        🌷 lale
        💐 çiçek buketi
        🌱 fidan filiz
        🌳 ağaç
        🌲 çam ağacı
        🌴 palmiye
        🍀 dört yapraklı yonca şans
        🍂 sonbahar yaprağı
        ☀️ güneş hava
        🌤️ parçalı bulutlu
        ☁️ bulut
        🌧️ yağmur
        ⛈️ gök gürültülü fırtına
        ❄️ kar tanesi kış
        ⛄ kardan adam
        🌈 gökkuşağı
        🌙 hilal ay gece
        🌊 dalga deniz
        ⚡ şimşek elektrik
        🌍 dünya
        🐶 köpek
        🐱 kedi
        🐭 fare hayvan
        🐰 tavşan
        🦊 tilki
        🐻 ayı
        🐼 panda
        🦁 aslan
        🐯 kaplan
        🐮 inek hayvan
        🐸 kurbağa
        🐵 maymun
        🐔 tavuk
        🐧 penguen
        🐦 kuş
        🦉 baykuş
        🦄 tek boynuzlu at
        🐝 arı
        🦋 kelebek
        🐢 kaplumbağa
        🐍 yılan
        🐙 ahtapot
        🐬 yunus
        🐟 balık
        🍎 kırmızı elma
        🍌 muz
        🍉 karpuz
        🍓 çilek
        🍇 üzüm
        🍋 limon
        🍒 kiraz
        🥑 avokado
        🍅 domates pomodoro
        🍞 ekmek
        🧀 peynir
        🍕 pizza
        🍔 hamburger
        🍟 patates kızartması
        🌯 dürüm
        🥙 döner pide
        🍝 makarna
        🍚 pilav
        🍰 pasta dilimi
        🍫 çikolata
        🍪 kurabiye
        🍦 dondurma
        🍿 patlamış mısır sinema
        ☕ kahve sıcak
        🍵 çay
        🧋 bubble tea içecek
        🥤 soğuk içecek
        🚗 araba
        🚌 otobüs
        🚇 metro
        🚲 bisiklet
        ✈️ uçak yolculuk
        🚀 roket fırlatma
        🚢 gemi
        🏠 ev
        🏫 okul
        🏢 iş yeri ofis bina
        🏖️ plaj tatil
        ⛺ çadır kamp
        🗺️ harita
        ⌚ kol saati
        📱 telefon
        💻 dizüstü bilgisayar
        🖥️ masaüstü bilgisayar
        ⌨️ klavye
        🖱️ bilgisayar faresi
        🔋 pil
        🔌 fiş
        💡 ampul fikir
        🔦 el feneri
        📚 kitaplar ders
        📖 açık kitap okuma
        📝 not yazma
        ✏️ kurşun kalem
        📌 raptiye sabitle
        📎 ataş
        📅 takvim
        ⏰ çalar saat alarm
        ⏳ kum saati bekleme
        📈 yükselen grafik
        📉 düşen grafik
        📊 çubuk grafik
        📦 paket kutu
        📧 e-posta
        💰 para torbası
        💸 uçan para
        💳 kredi kartı
        🔑 anahtar
        🔒 kilit kapalı
        🔓 kilit açık
        🔍 büyüteç arama
        🔗 bağlantı zincir
        🛠️ araçlar tamir
        ⚙️ dişli ayar
        🐛 böcek hata bug
        🧪 deney tüpü test
        🗑️ çöp kutusu
        💊 ilaç hap
        ✅ yeşil onay tamam
        ❌ kırmızı çarpı hayır
        ❓ soru işareti
        ❗ ünlem
        ⚠️ uyarı dikkat
        🚫 yasak
        ♻️ geri dönüşüm
        🔴 kırmızı daire
        🟠 turuncu daire
        🟡 sarı daire
        🟢 yeşil daire
        🔵 mavi daire
        🟣 mor daire
        ⚫ siyah daire
        ⚪ beyaz daire
        🇹🇷 türkiye bayrağı türk
        🏁 damalı bayrak bitiş
        """;

    private const string Semboller = """
        → sağ ok
        ← sol ok
        ↑ yukarı ok
        ↓ aşağı ok
        ↔ iki yönlü ok
        ⇒ kalın sağ ok ise
        ⇔ ancak ve ancak çift ok
        • madde işareti nokta
        · orta nokta
        … üç nokta
        – kısa çizgi tire
        — uzun çizgi tire
        “ açılan tırnak
        ” kapanan tırnak
        « açılan köşeli tırnak
        » kapanan köşeli tırnak
        © telif hakkı
        ® tescilli
        ™ ticari marka
        ° derece
        ± artı eksi
        × çarpı
        ÷ bölü
        ≈ yaklaşık
        ≠ eşit değil
        ≤ küçük eşit
        ≥ büyük eşit
        ∞ sonsuz
        √ karekök
        ∑ toplam sigma
        ∏ çarpım pi
        ∫ integral
        ∂ kısmi türev
        ∆ delta fark
        π pi sayısı
        α alfa
        β beta
        γ gama
        θ teta
        λ lambda
        μ mü mikro
        σ sigma standart sapma
        φ fi
        ω omega
        Ω ohm büyük omega
        ∈ elemanıdır küme
        ∉ elemanı değildir
        ⊂ alt küme
        ∪ birleşim
        ∩ kesişim
        ∅ boş küme
        ∀ her için
        ∃ vardır
        ¬ değil mantık
        ∧ ve mantık
        ∨ veya mantık
        ¹ üst bir
        ² kare üst iki
        ³ küp üst üç
        ½ yarım
        ¼ çeyrek
        ¾ üç çeyrek
        ‰ binde
        € euro para
        £ sterlin para
        ₺ türk lirası para
        $ dolar para
        ¥ yen para
        § paragraf bölüm
        ✓ onay işareti
        ✗ çarpı işareti yanlış
        ★ dolu yıldız
        ☆ boş yıldız
        ♥ dolu kalp
        ♪ nota
        ■ dolu kare
        □ boş kare
        ▲ üçgen yukarı
        ▼ üçgen aşağı
        ● dolu daire
        ○ boş daire
        ⌘ komut tuşu
        ⌥ seçenek tuşu
        ⇧ shift tuşu
        ⏎ enter tuşu
        """;

    private static readonly Lazy<(Im[] Emoji, Im[] Sembol)> Liste = new(() => (Oku(Emojiler), Oku(Semboller)));
    public static IReadOnlyList<Im> Emoji => Liste.Value.Emoji;
    public static IReadOnlyList<Im> Sembol => Liste.Value.Sembol;

    /// <returns>Yazılan "emoji ..." veya "sembol ..." değilse null. Aranan boşsa baştan ilkleri verir.</returns>
    public static IReadOnlyList<Im>? Ara(string metin, int enCok)
    {
        var p = metin.Trim().Split(' ', 2, StringSplitOptions.TrimEntries);
        var l = p[0].ToLowerInvariant() switch { "emoji" => Emoji, "sembol" or "simge" or "symbol" => Sembol, _ => null };
        if (l is null) return null;
        return p.Length == 1 || p[1].Length == 0 ? [.. l.Take(enCok)] : [.. UygulamaArama.Ara(l, p[1], i => i.Ad).Take(enCok)];
    }

    private static Im[] Oku(string s) => [.. s.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(x => x.Split(' ', 2)).Select(x => new Im(x[0], x[1]))];
}
