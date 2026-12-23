using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Tidebar.App.Moduller;
using Tidebar.App.Ortam;
using Tidebar.Core.Modul;
using Tidebar.Native;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Masaustu;

/// <summary>Masaüstü, görünüm ve ses modülleri.</summary>
internal static class MasaustuModulleri
{
    public static IEnumerable<ModulTanimi> Liste(Baglam b)
    {
        ModulTanimi Bayrak(string k, string ad, string ne, bool acik) => new(k, ad, ne, acik, ModulEtiketi.Yok, () => new BayrakModulu(b, k));
        return
        [
            new("arama", "Arama ve komut kutusu", "Windows+Alt+A ile açılır. Uygulama, dosya adı, komut ve hesap arar. Dosyaların içine bakmaz.", true, ModulEtiketi.OyundaKapan, () => new Komut.AramaModulu(b)),
            new("pencere-izgara", "Pencere ızgarası", "Pencereyi sürüklerken Shift'e basınca alanlar görünür, bıraktığın alana yerleşir.", true, ModulEtiketi.OyundaKapan, () => new IzgaraModulu(b)),
            new("pencere-salla", "Sallayınca diğerlerini küçült", "Başlığından tutup salladığın pencere kalır, diğerleri küçülür. Yeniden sallayınca geri gelir.", false, ModulEtiketi.OyundaKapan, () => new BayrakModulu(b, "pencere-salla")),
            new("pencere-kutu", "Canlı pencere kutusu ve istif", "Öndeki pencereyi köşede canlı küçük kutuya çevirir veya pencereleri kenara dizer. Arama kutusundan çalıştırılır.", true, ModulEtiketi.OyundaKapan, () => new CanliPencereler(b)),
            new("pencere-duzen", "Pencere düzenleri", "Açık pencerelerin yerini kaydeder ve geri kurar. Arama kutusundan çalıştırılır.", true, ModulEtiketi.OyundaKapan, () => new DuzenModulu(b)),
            new("pencere-durum", "Hep üstte tutma ve saydamlık", "Dock'ta açık uygulamaya sağ tıklayınca çıkar. Modül kapanınca pencereler eski hâline döner.", true, ModulEtiketi.OyundaKapan, () => new PencereDurumModulu(b)),
            new("pencere-sahne", "Tek tuşla sahne", "Uygulamaları açar, pencereleri dizer, temayı ve sesi değiştirir. Ctrl+Alt+Shift+1 ile 9 arası.", true, ModulEtiketi.OyundaKapan, () => new SahneModulu(b)),
            new("odak-rapor", "Odak raporu", "Pomodoro sürerken hangi uygulamada ne kadar kaldığını bu bilgisayarda sayar. Pencere başlığı kaydedilmez.", true, ModulEtiketi.OyundaKapan, () => new Istatistik.OdakTakibi(b)),
            Bayrak("odak-bekci", "Odak bekçisi", "Odak raporu açıkken, seçtiğin uygulamayı odak süresinde açarsan ada hafifçe hatırlatır. Uygulamayı dock'ta sağ tıklayıp seç.", true),
            new("kose", "Köşe kısayolları", "İmleci ekranın köşesine götürünce seçtiğin komut çalışır. Komutları Görünüm ayarlarından seç.", false, ModulEtiketi.OyundaKapan, () => new KoseModulu(b)),
            new("odak", "Odak modu", "Öndeki pencere dışındaki her yeri karartır.", false, ModulEtiketi.OyundaKapan, () => new OdakModulu(b)),
            new("bekleme", "Bekleme ekranı", "Bilgisayar boştayken saatli bir ekran gösterir. Video, görüşme ve tam ekranda açılmaz.", false, ModulEtiketi.OyundaKapan, () => new BeklemeModulu(b)),
            new("masaustu-ikon", "Masaüstü ikonlarını gizle", "Dosyalara dokunmaz. Tidebar kapanınca ikonlar geri gelir.", false, ModulEtiketi.Yok, () => new IkonGizleModulu()),
            new("masaustu-kutu", "Masaüstü kutuları", "Masaüstündeki öğeleri türüne göre kutularda gösterir. Dosyaları taşımaz.", false, ModulEtiketi.Yok, () => new KutuModulu()),
            new("masaustu-widget", "Masaüstü widget'ları", "Saat, takvim, hava ve yapılacaklar gibi kutular masaüstünde istediğin yerde durur. Arama kutusundan Widget galerisi ile eklenir.", true, ModulEtiketi.Yok, () => new WidgetModulu(b)),
            Bayrak("tema-saat", "Saate göre açık ve koyu tema", "Gündüz açık tema, gece seçtiğin tema.", false),
            Bayrak("tema-duvar", "Renk duvar kâğıdından", "Vurgu rengini duvar kâğıdından alır.", false),
            Bayrak("tema-duvar-tam", "Bütün tema duvar kâğıdından", "Zemin, kart ve yazı renklerini de duvar kâğıdından üretir. Seçtiğin tema açıksa açık, koyuysa koyu olur.", false),
            Bayrak("tema-dalga", "Tema dalgası", "Tema değişince adadan bütün ekrana bir dalga yayılır.", true),
            Bayrak("cam-okunur", "Okunaklı cam", "Arkası parlakken cam kendini koyulaştırır, yazılar hep okunur. Ekran görüntüsü almaz.", true),
            Bayrak("isik-donus", "Haber ışığı", "Adaya yeni bir haber gelince kenarında bir ışık döner.", true),
            Bayrak("renk-koru", "Renk körü dostu renkler", "Başarı ve hata yeşil kırmızı yerine mavi turuncu olur.", false),
            Bayrak("tema-pencere", "Renk öndeki pencereden", "Vurgu rengini öndeki uygulamanın ikonundan alır.", false),
            Bayrak("tema-mevsim", "Mevsim ve özel gün renkleri", "Vurgu rengi mevsime ve bayramlara göre değişir.", false),
            Bayrak("gorsel-leke", "İmlecin altında ışık", "Cam yüzeylerde imleci izleyen hafif ışık.", true),
            Bayrak("gorsel-kirilma", "Cam kenarında kırılma", "Camın kenarında ışık renklere ayrılır.", true),
            Bayrak("gorsel-dalga", "Tıklama dalgası", "Tıkladığın noktadan halka yayılır.", true),
            Bayrak("gorsel-golge", "Saate göre gölge", "Dock ikonlarının gölgesi güneşe göre uzar.", true),
            Bayrak("gorsel-gren", "Film greni", "Yüzeylerde çok hafif kum dokusu.", false),
            Bayrak("gorsel-crt", "CRT modu", "Eski tüplü ekranlar gibi çizgiler.", false),
            new("imlec-iz", "İmleç izi", "İmlecin arkasından gelen noktalar.", false, ModulEtiketi.OyundaKapan, () => new ImlecIziModulu(b)),
            new("imlec-paketi", "İmleç paketi", "İmleci temanın rengine, siyaha veya büyük beyaza çevirir. Kapatınca kendi imlecin döner.", false, ModulEtiketi.Yok, () => new ImlecPaketiModulu(b)),
            Bayrak("sesler", "Etkileşim sesleri", "Tıklama, açılma ve bildirim için kısa sesler. Sesler Tidebar'ın kendi ürettiği seslerdir.", false),
            Bayrak("ses-yon", "Sesin yönü", "Soldaki düğmenin sesi soldan, sağdakininki sağdan gelir.", true),
            Bayrak("ses-gece", "Gece sesleri kıs", "Gece saatlerinde Tidebar'ın sesleri kısılır.", true),
            new("ses-acilis", "Açılış ve kapanış melodisi", "Tidebar açılırken ve kapanırken kısa bir melodi çalar.", false, ModulEtiketi.Yok, () => new MelodiModulu(b)),
            new("bellek-diyeti", "Bellek diyeti", "Panelleri işlemciyle çizer ve boşta belleği geri verir. Büyük ekranda animasyon takılırsa kapat.", true, ModulEtiketi.Yok, () => new Moduller.BellekDiyeti()),
            Bayrak("dusuk-kaynak", "Düşük kaynak modu", "Cam kapanır, animasyonlar saniyede 30 kareye iner.", false),
            new("oyun-modu", "Oyunda düşük kaynak", "Tam ekran bir uygulama açıkken düşük kaynak modu kendiliğinden açılır.", true, ModulEtiketi.Yok, () => new OyunModuModulu(b)),
        ];
    }

    /// <summary>Ekranı kaplayan, tıklamayı geçiren saydam pencere.</summary>
    public static Window Ortu(Dikdortgen alan, double olcek, UIElement icerik, bool ustte)
    {
        var p = new Window
        {
            WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, AllowsTransparency = true, Background = Brushes.Transparent, ShowInTaskbar = false, ShowActivated = false,
            Topmost = ustte, WindowStartupLocation = WindowStartupLocation.Manual, Left = alan.Sol / olcek, Top = alan.Ust / olcek, Width = alan.Genislik / olcek, Height = alan.Yukseklik / olcek, Content = icerik, IsHitTestVisible = false,
        };
        p.SourceInitialized += (_, _) => Native.Masaustu.GecirgenYap(new System.Windows.Interop.WindowInteropHelper(p).Handle);
        return p;
    }

    /// <summary>Kısa bir ad sorar. Vazgeçilirse null.</summary>
    public static string? Sor(string soru, string ilk = "")
    {
        string? sonuc = null;
        var p = new Window { Title = "Tidebar", SizeToContent = SizeToContent.Height, Width = 360, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterScreen, Topmost = true, Background = Kaynak<Brush>("Zemin"), Foreground = Kaynak<Brush>("Metin") };
        Gorsel.BaslikCubugu.Bagla(p);
        void Tamam(TextBox k) { if (k.Text.Trim().Length > 0) { sonuc = k.Text.Trim(); p.Close(); } }
        var kutu = Kutu(soru, Tamam);
        (kutu.Text, kutu.MaxLength) = (ilk, 40);
        p.Content = new StackPanel { Margin = new Thickness(18), Children = { new TextBlock { Text = soru, Margin = new Thickness(0, 0, 0, 10) }, kutu, Sarmal(Dugme("Tamam", () => Tamam(kutu)), Dugme("Vazgeç", p.Close)) } };
        p.Loaded += (_, _) => { p.Activate(); kutu.Focus(); kutu.SelectAll(); };
        p.PreviewKeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Escape) p.Close(); };
        p.ShowDialog();
        return sonuc;
    }
}

internal sealed class IkonGizleModulu : IModul
{
    public void Baslat() => Native.Masaustu.IkonlariGizle(Core.Yollar.Varsayilan.GeciciDurum);
    public void Durdur() => Native.Masaustu.GeriAl(Core.Yollar.Varsayilan.GeciciDurum, "ikon");
}

internal sealed class MelodiModulu(Baglam baglam) : IModul
{
    private static bool s_caldi;
    public void Baslat()
    {
        // Oyun veya güvenli mod dönüşünde yeniden çalmasın.
        if (s_caldi) return;
        s_caldi = true;
        Sesler.Cal(Core.SesTuru.Acilis, Duzey);
    }
    public void Durdur()
    {
        Sesler.Cal(Core.SesTuru.Kapanis, Duzey);
        if (Application.Current?.Dispatcher.HasShutdownStarted != false || baglam.Kapaniyor) Thread.Sleep(700);
    }
    private double Duzey => Core.Zamanli.Arada(DateTime.Now.Hour, baglam.Ayarlar.Simdiki.GeceBas, baglam.Ayarlar.Simdiki.GeceBit) && baglam.Bayrak("ses-gece") ? 0.15 : 0.4;
}

/// <summary>Tam ekran uygulama varken düşük kaynak bayrağını açar. Kullanıcı kendisi açtıysa kapatmaz.</summary>
internal sealed class OyunModuModulu(Baglam baglam) : IModul
{
    private bool _benActim;
    public void Baslat() { baglam.Izleyici.Degisti += Bak; Bak(); }
    public void Durdur() { baglam.Izleyici.Degisti -= Bak; if (_benActim) baglam.BayrakYaz("dusuk-kaynak", false); _benActim = false; }
    private void Bak()
    {
        var tam = baglam.Izleyici.TamEkran != 0 || baglam.Izleyici.OyunVar;
        if (tam && !baglam.Bayrak("dusuk-kaynak")) { _benActim = true; baglam.BayrakYaz("dusuk-kaynak", true); }
        else if (!tam && _benActim) { _benActim = false; baglam.BayrakYaz("dusuk-kaynak", baglam.ModulAcik("dusuk-kaynak")); }
    }
}
