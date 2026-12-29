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
            new("arama", Dil.C("Arama ve komut kutusu"), Dil.C("Başlat menüsünün arama kutusunda çalışır, kısayolu da var (ilk hâli Windows+Alt+A). Uygulama, dosya adı, komut, hesap ve döviz arar. Dosyaların içine bakmaz."), true, ModulEtiketi.OyundaKapan, () => new Komut.AramaModulu(b)),
            new("pencere-izgara", Dil.C("Pencere ızgarası"), Dil.C("Pencereyi sürüklerken Shift'e basınca alanlar görünür, bıraktığın alana yerleşir."), true, ModulEtiketi.OyundaKapan, () => new IzgaraModulu(b)),
            new("pencere-salla", Dil.C("Sallayınca diğerlerini küçült"), Dil.C("Başlığından tutup salladığın pencere kalır, diğerleri küçülür. Yeniden sallayınca geri gelir."), false, ModulEtiketi.OyundaKapan, () => new BayrakModulu(b, "pencere-salla")),
            new("pencere-kutu", Dil.C("Canlı pencere kutusu ve istif"), Dil.C("Öndeki pencereyi köşede canlı küçük kutuya çevirir veya pencereleri kenara dizer. Arama kutusundan çalıştırılır."), true, ModulEtiketi.OyundaKapan, () => new CanliPencereler(b)),
            new("pencere-duzen", Dil.C("Pencere düzenleri"), Dil.C("Açık pencerelerin yerini kaydeder ve geri kurar. Arama kutusundan çalıştırılır."), true, ModulEtiketi.OyundaKapan, () => new DuzenModulu(b)),
            new("pencere-secici", Dil.C("Canlı pencere seçici"), Dil.C("Kısayoluyla (ilk hâli Windows+Alt+W) açık pencerelerin canlı görüntülerini gösterir. Alt+Tab'a dokunmaz."), true, ModulEtiketi.OyundaKapan, () => new PencereSeciciModulu(b)),
            new("pencere-cift", Dil.C("Pencere çiftleri"), Dil.C("Yan yana duran iki pencereyi çift olarak kaydeder, sonra ikisini birlikte açıp yerine koyar. Arama kutusundan ve sol paneldeki çalışma alanlarından çalışır."), true, ModulEtiketi.OyundaKapan, () => new CiftModulu(b)),
            new("masaustu-ad", Dil.C("Sanal masaüstü adları"), Dil.C("Masaüstlerine Tidebar içinde ad ve renk verirsin. Geçiş yapınca ada adını söyler, vurgu rengi değişir."), true, ModulEtiketi.OyundaKapan, () => new MasaustuAdlariModulu(b)),
            new("pencere-durum", Dil.C("Hep üstte tutma ve saydamlık"), Dil.C("Dock'ta açık uygulamaya sağ tıklayınca çıkar. Modül kapanınca pencereler eski hâline döner."), true, ModulEtiketi.OyundaKapan, () => new PencereDurumModulu(b)),
            new("pencere-sahne", Dil.C("Tek tuşla sahne"), Dil.C("Uygulamaları açar, pencereleri dizer, temayı ve sesi değiştirir. Ctrl+Alt+Shift+1 ile 9 arası."), true, ModulEtiketi.OyundaKapan, () => new SahneModulu(b)),
            new("odak-rapor", Dil.C("Odak raporu"), Dil.C("Pomodoro sürerken hangi uygulamada ne kadar kaldığını bu bilgisayarda sayar. Pencere başlığı kaydedilmez."), true, ModulEtiketi.OyundaKapan, () => new Istatistik.OdakTakibi(b)),
            Bayrak("odak-bekci", Dil.C("Odak bekçisi"), Dil.C("Odak raporu açıkken, seçtiğin uygulamayı odak süresinde açarsan ada hafifçe hatırlatır. Uygulamayı dock'ta sağ tıklayıp seç."), true),
            new("kose", Dil.C("Köşe kısayolları"), Dil.C("İmleci ekranın köşesine götürünce seçtiğin komut çalışır. Komutları Görünüm ayarlarından seç."), false, ModulEtiketi.OyundaKapan, () => new KoseModulu(b)),
            new("arac-menusu", Dil.C("Araç menüsü"), Dil.C("İmleç ekranın sol üst köşesinde kısa bir an durunca açılır: ekran, bakım, gizlilik ve geliştirici araçları."), true, ModulEtiketi.OyundaKapan, () => new KoseMenusuModulu(b, sag: false, "araclar", Dil.C("Araç menüsü"), "\uE90F", e => new AracMenusu(e, b))),
            new("sag-ust-menu", Dil.C("Sağ üstte kaçırdıkların"), Dil.C("İmleç ekranın sağ üst köşesinde yarım saniye durunca adadan geçen son iletiler açılır. Windows'un bildirim listesine de buradan gidilir."), true, ModulEtiketi.OyundaKapan, () => new KoseMenusuModulu(b, sag: true, "kacirdiklarim", Dil.C("Kaçırdıkların"), "\uE81C", e => new KacirdiklarimMenusu(e, b))),
            new("cember", Dil.C("Çember menü"), Dil.C("Kısayolunu (ilk hâli Windows+Alt+Q) basılı tutunca farenin çevresinde sekiz dilim açılır; imleci birine götürüp bırakınca çalışır. Dilimleri kendin seçersin."), true, ModulEtiketi.OyundaKapan, () => new CemberModulu(b)),
            new("masaustu-dugmesi", Dil.C("Masaüstü düğmesi"), Dil.C("İmleç ekranın sağ alt köşesine yaklaşınca masaüstünü gösteren düğme çıkar. Yeniden basınca pencereler geri gelir. Basılı tutarsan bıraktığın an pencereler döner."), true, ModulEtiketi.OyundaKapan, () => new MasaustuDugmesiModulu(b)),
            new("odak", Dil.C("Odak modu"), Dil.C("Öndeki pencere dışındaki her yeri karartır."), false, ModulEtiketi.OyundaKapan, () => new OdakModulu(b)),
            new("bekleme", Dil.C("Bekleme ekranı"), Dil.C("Bilgisayar boştayken saatli bir ekran gösterir. Video, görüşme ve tam ekranda açılmaz."), false, ModulEtiketi.OyundaKapan, () => new BeklemeModulu(b)),
            new("masaustu-ikon", Dil.C("Masaüstü ikonlarını gizle"), Dil.C("Dosyalara dokunmaz. Tidebar kapanınca ikonlar geri gelir."), false, ModulEtiketi.Yok, () => new IkonGizleModulu()),
            new("masaustu-kutu", Dil.C("Masaüstü kutuları"), Dil.C("Masaüstündeki öğeleri türüne göre kutularda gösterir. Dosyaları taşımaz."), false, ModulEtiketi.Yok, () => new KutuModulu()),
            new("masaustu-widget", Dil.C("Masaüstü widget'ları"), Dil.C("Saat, takvim, hava ve yapılacaklar gibi kutular masaüstünde istediğin yerde durur. Arama kutusundan Widget galerisi ile eklenir."), true, ModulEtiketi.Yok, () => new WidgetModulu(b)),
            Bayrak("tema-saat", Dil.C("Saate göre açık ve koyu tema"), Dil.C("Gündüz açık tema, gece seçtiğin tema."), false),
            Bayrak("tema-duvar", Dil.C("Renk duvar kâğıdından"), Dil.C("Vurgu rengini duvar kâğıdından alır."), false),
            Bayrak("tema-duvar-tam", Dil.C("Bütün tema duvar kâğıdından"), Dil.C("Zemin, kart ve yazı renklerini de duvar kâğıdından üretir. Seçtiğin tema açıksa açık, koyuysa koyu olur."), false),
            Bayrak("tema-dalga", Dil.C("Tema dalgası"), Dil.C("Tema değişince adadan bütün ekrana bir dalga yayılır."), true),
            Bayrak("cam-okunur", Dil.C("Okunaklı cam"), Dil.C("Arkası parlakken cam kendini koyulaştırır, yazılar hep okunur. Ekran görüntüsü almaz."), true),
            Bayrak("isik-donus", Dil.C("Haber ışığı"), Dil.C("Adaya yeni bir haber gelince kenarında bir ışık döner."), true),
            Bayrak("renk-koru", Dil.C("Renk körü dostu renkler"), Dil.C("Başarı ve hata yeşil kırmızı yerine mavi turuncu olur."), false),
            Bayrak("tema-pencere", Dil.C("Renk öndeki pencereden"), Dil.C("Vurgu rengini öndeki uygulamanın ikonundan alır."), false),
            Bayrak("tema-mevsim", Dil.C("Mevsim ve özel gün renkleri"), Dil.C("Vurgu rengi mevsime ve bayramlara göre değişir."), false),
            Bayrak("tema-mevsim-tam", Dil.C("Bütün tema mevsimden"), Dil.C("Zemin, kart ve yazılar da mevsimin veya özel günün renginden üretilir."), false),
            new("ozel-gun", Dil.C("Özel gün selamı"), Dil.C("29 Ekim, Öğretmenler Günü ve bayramlar gibi günlerde ada günü bir kez söyler. Dini bayramlar hesapla bulunur, bir gün oynayabilir."), true, ModulEtiketi.Yok, () => new OzelGunModulu(b)),
            Bayrak("gorsel-leke", Dil.C("İmlecin altında ışık"), Dil.C("Cam yüzeylerde imleci izleyen hafif ışık."), true),
            Bayrak("gorsel-kirilma", Dil.C("Cam kenarında kırılma"), Dil.C("Camın kenarında ışık renklere ayrılır."), true),
            Bayrak("gorsel-dalga", Dil.C("Tıklama dalgası"), Dil.C("Tıkladığın noktadan halka yayılır."), true),
            Bayrak("gorsel-golge", Dil.C("Saate göre gölge"), Dil.C("Dock ikonlarının gölgesi güneşe göre uzar."), true),
            Bayrak("gorsel-gren", Dil.C("Film greni"), Dil.C("Yüzeylerde çok hafif kum dokusu."), false),
            Bayrak("gorsel-crt", Dil.C("CRT modu"), Dil.C("Eski tüplü ekranlar gibi çizgiler."), false),
            new("imlec-iz", Dil.C("İmleç izi"), Dil.C("İmlecin arkasından gelen noktalar."), false, ModulEtiketi.OyundaKapan, () => new ImlecIziModulu(b)),
            new("imlec-paketi", Dil.C("İmleç paketi"), Dil.C("İmleci temanın rengine, siyaha veya büyük beyaza çevirir. Kapatınca kendi imlecin döner."), false, ModulEtiketi.Yok, () => new ImlecPaketiModulu(b)),
            Bayrak("sesler", Dil.C("Etkileşim sesleri"), Dil.C("Tıklama, açılma ve bildirim için kısa sesler. Sesler Tidebar'ın kendi ürettiği seslerdir."), false),
            Bayrak("ses-yon", Dil.C("Sesin yönü"), Dil.C("Soldaki düğmenin sesi soldan, sağdakininki sağdan gelir."), true),
            Bayrak("ses-gece", Dil.C("Gece sesleri kıs"), Dil.C("Gece saatlerinde Tidebar'ın sesleri kısılır."), true),
            new("ses-acilis", Dil.C("Açılış ve kapanış melodisi"), Dil.C("Tidebar açılırken ve kapanırken kısa bir melodi çalar."), false, ModulEtiketi.Yok, () => new MelodiModulu(b)),
            new("bellek-diyeti", Dil.C("Bellek diyeti"), Dil.C("Panelleri işlemciyle çizer ve boşta belleği geri verir. Büyük ekranda animasyon takılırsa kapat."), true, ModulEtiketi.Yok, () => new Moduller.BellekDiyeti()),
            Bayrak("dusuk-kaynak", Dil.C("Düşük kaynak modu"), Dil.C("Cam kapanır, uzun süren süsler saniyede 30 kareye iner. Menüler akıcı açılmaya devam eder."), false),
            new("oyun-modu", Dil.C("Oyunda düşük kaynak"), Dil.C("Tam ekran bir uygulama açıkken düşük kaynak modu kendiliğinden açılır."), true, ModulEtiketi.Yok, () => new OyunModuModulu(b)),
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
        p.Content = new StackPanel { Margin = new Thickness(18), Children = { new TextBlock { Text = soru, Margin = new Thickness(0, 0, 0, 10) }, kutu, Sarmal(Dugme(Dil.C("Tamam"), () => Tamam(kutu)), Dugme(Dil.C("Vazgeç"), p.Close)) } };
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
