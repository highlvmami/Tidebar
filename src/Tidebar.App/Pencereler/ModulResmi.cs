using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Tidebar.App.Gorsel;
using Tidebar.Core.Modul;
using Tidebar.Render;

namespace Tidebar.App.Pencereler;

/// <summary>Modül kartının canlı simgesi. Fare kartın üstündeyken özelliğin ne yaptığını anlatan küçük bir hareket oynar, sonra durur.</summary>
public sealed class ModulResmi : Border
{
    private enum Tur { Nabiz, Zipla, Don, Kay, Buyu, Salla }

    // Ön ekle biten kural uzunluğuna göre seçilir; ilk uyan geçerlidir.
    private static readonly (string Kural, string Simge, Tur Hareket)[] Kurallar =
    [
        ("ada-nokta", "\uEB42", Tur.Buyu), ("ada-grup", "\uE8FD", Tur.Buyu), ("ada-metin", "\uE8C9", Tur.Zipla), ("ozet", "\uE80F", Tur.Buyu), ("ders-zili", "\uEA8F", Tur.Salla), ("sag-ust-menu", "\uE81C", Tur.Don), ("cember", "\uEA3A", Tur.Don), ("dunya", "\uE774", Tur.Don), ("ada-hareket", "\uEB42", Tur.Zipla), ("ada", "\uEB42", Tur.Buyu), ("muzik", "\uE8D6", Tur.Salla), ("dalga", "\uE8D6", Tur.Zipla), ("hava", "\uE753", Tur.Kay),
        ("pil", "\uE83F", Tur.Nabiz), ("takvim", "\uE787", Tur.Zipla), ("notlar", "\uE70B", Tur.Salla), ("sayac", "\uE823", Tur.Don), ("hesap", "\uE8EF", Tur.Nabiz), ("ceviri", "\uE8C1", Tur.Kay),
        ("qr", "\uED14", Tur.Nabiz), ("kamera", "\uE722", Tur.Nabiz), ("mikrofon", "\uE720", Tur.Nabiz), ("kullanim", "\uE722", Tur.Nabiz), ("pano", "\uE77F", Tur.Zipla), ("raf", "\uE8B7", Tur.Zipla), ("sistem", "\uE9D9", Tur.Nabiz),
        ("usb", "\uE88E", Tur.Kay), ("indir", "\uE896", Tur.Zipla), ("klavye", "\uE765", Tur.Zipla), ("mola", "\uE823", Tur.Salla), ("baglanti", "\uE701", Tur.Nabiz), ("bellek-diyeti", "\uE950", Tur.Nabiz), ("bellek", "\uE9D9", Tur.Nabiz),
        ("arama-onizleme", "\uE7B3", Tur.Zipla), ("arama-ogren", "\uE81C", Tur.Don), ("dock-cop", "\uE74D", Tur.Salla), ("dock-hafif", "\uE945", Tur.Zipla), ("dock-w-akilli", "\uE945", Tur.Zipla), ("dock-w-durum", "\uE9E9", Tur.Zipla), ("dock-ayarlar", "\uE713", Tur.Don), ("dock-arka", "\uE70E", Tur.Zipla), ("dock-koyu", "\uE790", Tur.Nabiz), ("dock-kutu", "\uE71A", Tur.Buyu), ("dock-bolum", "\uE745", Tur.Zipla), ("dock-sirali", "\uE76C", Tur.Zipla), ("kopya", "\uE8C8", Tur.Zipla), ("kulaklik", "\uE7F6", Tur.Salla), ("hizli-not", "\uE932", Tur.Zipla), ("ada-ikili", "\uE89F", Tur.Nabiz), ("pencere-secici", "\uE7C4", Tur.Buyu), ("pencere-cift", "\uE89F", Tur.Buyu), ("masaustu-ad", "\uE7F4", Tur.Zipla), ("tema-mevsim-tam", "\uE706", Tur.Don), ("ozel-gun", "\uE787", Tur.Zipla), ("esitleme", "\uE895", Tur.Don), ("acilis", "\uE7E8", Tur.Nabiz), ("ajanda", "\uE787", Tur.Zipla), ("odak-gorunum", "\uE708", Tur.Nabiz), ("tema-sarki", "\uE8D6", Tur.Nabiz), ("ritim", "\uE95E", Tur.Nabiz), ("dock-birakma", "\uE896", Tur.Zipla), ("dock-ince", "\uE921", Tur.Zipla), ("telefon-pano", "\uE77F", Tur.Zipla), ("telefon-not", "\uE70B", Tur.Zipla), ("dock-etiket", "\uE8EC", Tur.Zipla), ("dock-vurgu", "\uE7E6", Tur.Zipla), ("dock-esit", "\uE80A", Tur.Zipla), ("dock-indirilen", "\uE896", Tur.Zipla), ("dock-muzik", "\uE8D6", Tur.Salla), ("dock-saat", "\uE823", Tur.Don), ("dock-ses", "\uE767", Tur.Salla), ("dock-w-saat", "\uE823", Tur.Don), ("dock-w-hava", "\uE753", Tur.Salla), ("dock-w-pil", "\uE83F", Tur.Zipla), ("dock-w-sarki", "\uE8D6", Tur.Salla), ("dock-tekrenk", "\uE790", Tur.Don), ("dock-su", "\uEB42", Tur.Zipla), ("dock", "\uE7F4", Tur.Zipla),
        ("kutu-sayac", "\uE823", Tur.Don), ("kutu-is", "\uE73E", Tur.Zipla), ("kutu-not", "\uE70B", Tur.Salla), ("kutu-indirme", "\uE896", Tur.Zipla), ("kutu-limit", "\uE9F5", Tur.Don), ("kutu-", "\uE718", Tur.Kay),
        ("muzik-sabit", "\uE718", Tur.Zipla), ("sag-ses", "\uE767", Tur.Nabiz), ("sag-not", "\uE70B", Tur.Salla), ("sag-sohbet", "\uE8BD", Tur.Zipla), ("sag-", "\uE8A0", Tur.Kay), ("sol-github", "\uE774", Tur.Don), ("sol-liste", "\uE8FD", Tur.Zipla), ("masaustu-dugmesi", "\uE7F4", Tur.Zipla), ("masaustu-widget", "\uF246", Tur.Buyu), ("sol-kod", "\uE943", Tur.Nabiz), ("sol-dosya", "\uE8B7", Tur.Zipla), ("sol-", "\uE8A0", Tur.Kay),
        ("yapay", "\uE8BD", Tur.Nabiz), ("arama", "\uE721", Tur.Salla), ("baslat", "\uE8FC", Tur.Buyu), ("harfler", "\uE765", Tur.Zipla), ("pencere-durum", "\uE718", Tur.Zipla), ("pencere-sahne", "\uE7F4", Tur.Buyu), ("odak-", "\uE823", Tur.Don), ("pencere", "\uE78A", Tur.Kay), ("kose", "\uE78A", Tur.Buyu), ("odak", "\uE9F5", Tur.Nabiz),
        ("ses", "\uE767", Tur.Nabiz), ("ekran-goruntu", "\uE722", Tur.Nabiz), ("ekran-kayit", "\uE722", Tur.Nabiz), ("ekran-renk", "\uE790", Tur.Don), ("ekran", "\uE7F4", Tur.Buyu), ("gorunmez", "\uE72E", Tur.Nabiz), ("panik", "\uE72E", Tur.Salla),
        ("tema", "\uE790", Tur.Don), ("gorsel", "\uE790", Tur.Nabiz), ("cam", "\uE790", Tur.Nabiz), ("isik", "\uEA80", Tur.Nabiz), ("renk", "\uE790", Tur.Don), ("imlec", "\uE8B0", Tur.Kay), ("fare", "\uE8B0", Tur.Kay), ("masaustu", "\uE7F4", Tur.Buyu),
        ("oyun", "\uE7FC", Tur.Salla), ("yercekimi", "\uE74B", Tur.Zipla), ("konami", "\uE7FC", Tur.Zipla), ("kusme", "\uE76E", Tur.Salla), ("ruh", "\uE76E", Tur.Zipla), ("rozet", "\uE734", Tur.Don), ("github", "\uE943", Tur.Don),
        ("telefon", "\uE8EA", Tur.Salla), ("gorev", "\uE7F4", Tur.Kay), ("bekleme", "\uE823", Tur.Nabiz), ("istatistik", "\uE9D9", Tur.Zipla), ("sunucular", "\uE943", Tur.Nabiz), ("oneri", "\uEA80", Tur.Nabiz), ("dusuk", "\uE83F", Tur.Nabiz),
        ("", "\uE713", Tur.Don),
    ];

    private readonly TextBlock _simge = new() { FontSize = 17, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, RenderTransformOrigin = new Point(0.5, 0.5) };
    private Tur _tur;
    private FrameworkElement? _kart;

    public ModulResmi()
    {
        (Width, Height, VerticalAlignment, CornerRadius, ClipToBounds) = (36, 36, VerticalAlignment.Center, new CornerRadius(10), true);
        SetResourceReference(BackgroundProperty, "Ortu1A");
        _simge.SetResourceReference(TextBlock.FontFamilyProperty, "Simgeler");
        _simge.SetResourceReference(TextBlock.ForegroundProperty, "Vurgu");
        Child = _simge;
        Loaded += (_, _) =>
        {
            // Fare simgenin değil bütün kartın üstüne gelince oynasın.
            _kart = Parent is FrameworkElement { Parent: FrameworkElement k } ? k : this;
            _kart.MouseEnter -= Oyna;
            _kart.MouseEnter += Oyna;
        };
        Unloaded += (_, _) => { if (_kart is not null) _kart.MouseEnter -= Oyna; };
    }

    public static readonly DependencyProperty KimlikProperty = DependencyProperty.Register(nameof(Kimlik), typeof(string), typeof(ModulResmi), new PropertyMetadata("", (d, e) => ((ModulResmi)d).Sec((string)e.NewValue)));
    public string Kimlik { get => (string)GetValue(KimlikProperty); set => SetValue(KimlikProperty, value); }

    public static string SimgeBul(string kimlik) => Kurallar.First(x => kimlik.StartsWith(x.Kural, StringComparison.Ordinal)).Simge;

    private void Sec(string k)
    {
        var (_, simge, tur) = Kurallar.First(x => k.StartsWith(x.Kural, StringComparison.Ordinal));
        (_simge.Text, _tur) = (simge, tur);
    }

    private void Oyna(object? s, EventArgs e)
    {
        if (AnimasyonMotoru.HareketAzalt || !Oynayabilir) return;
        var (olcek, don, kay) = (new ScaleTransform(1, 1), new RotateTransform(), new TranslateTransform());
        _simge.RenderTransform = new TransformGroup { Children = { olcek, don, kay } };
        switch (_tur)
        {
            case Tur.Don: don.BeginAnimation(RotateTransform.AngleProperty, Kare(700, 0, 360)); break;
            case Tur.Salla: don.BeginAnimation(RotateTransform.AngleProperty, Kare(620, 0, 16, -13, 8, -4, 0)); break;
            case Tur.Zipla: kay.BeginAnimation(TranslateTransform.YProperty, Kare(620, 0, -7, 0, -3, 0)); break;
            case Tur.Kay: kay.BeginAnimation(TranslateTransform.XProperty, Kare(620, 0, 8, -6, 0)); break;
            default:
                var a = _tur == Tur.Buyu ? Kare(560, 1, 0.55, 1.18, 1) : Kare(700, 1, 1.2, 1, 1.12, 1);
                olcek.BeginAnimation(ScaleTransform.ScaleXProperty, a);
                olcek.BeginAnimation(ScaleTransform.ScaleYProperty, a);
                break;
        }
    }

    private DateTime _son;
    private bool Oynayabilir { get { var s = DateTime.UtcNow; if (s - _son < TimeSpan.FromMilliseconds(700)) return false; _son = s; return true; } }

    private static DoubleAnimationUsingKeyFrames Kare(int ms, params double[] degerler)
    {
        var a = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(ms), FillBehavior = FillBehavior.Stop };
        for (var i = 0; i < degerler.Length; i++) a.KeyFrames.Add(new EasingDoubleKeyFrame(degerler[i], KeyTime.FromPercent((double)i / (degerler.Length - 1)), Hareket.Gelis));
        return a;
    }
}
