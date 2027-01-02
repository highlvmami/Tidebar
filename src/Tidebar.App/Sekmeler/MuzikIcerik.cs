using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Windows.Storage.Streams;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Sekmeler;

/// <summary>Windows'un bildirdiği çalan medya: Spotify, tarayıcı, oynatıcılar. Yalnızca sekme görünürken dinler.</summary>
internal sealed class MuzikIcerik : UserControl
{
    private const int KucukEn = 176;
    private const double GenisBoy = 220;
    private readonly Baglam _b;
    private readonly Border _renkli = new() { Opacity = 0, IsHitTestVisible = false };
    private readonly Grid _ic = new() { Margin = new Thickness(20, 12, 20, 4) };
    private Gorunus? _g;

    public MuzikIcerik(Baglam b)
    {
        _b = b;
        // Eski tek parça adada kartın altı sekmelerle sürer, yeni kartın dört köşesi de yuvarlaktır.
        _renkli.CornerRadius = b.Ayarlar.Simdiki.EskiGorunum.Contains("ada") ? new CornerRadius(29, 29, 0, 0) : new CornerRadius(29);
        Content = new Grid { Children = { _renkli, _ic } };
        IsVisibleChanged += (_, _) => { if (IsVisible) Dinle(); else Birak(); };
        Unloaded += (_, _) => Birak();
        SizeChanged += (_, _) => { if (_g is not null) _g.Soz.TekSatir = ActualHeight < GenisBoy; };
    }

    private void Dinle()
    {
        if (_g is not null) return;
        _g = new Gorunus(_b, this);
        _g.Soz.TekSatir = ActualHeight < GenisBoy;
        _g.Medya.Baslat();
    }

    private void Birak()
    {
        _g?.Kapat();
        _g = null;
    }

    private void Boya(ImageSource? kapak)
    {
        var renk = kapak is BitmapSource r ? Moduller.DalgaModulu.Canli(r) : null;
        if (_g is not null) _g.Cizgi.Renk = renk;
        if (renk is not null) _renkli.Background = new LinearGradientBrush(renk.Color, Color.FromArgb(0, renk.Color.R, renk.Color.G, renk.Color.B), 35);
        _renkli.BeginAnimation(OpacityProperty, new DoubleAnimation(renk is null ? 0 : 0.34, Hareket.Acilis));
    }

    /// <summary>Sekme her açıldığında kurulur, kapanınca bütün dinleyicileriyle bırakılır.</summary>
    private sealed class Gorunus
    {
        private readonly MuzikIcerik _sahip;
        private readonly Baglam _b;
        private readonly DispatcherTimer _tik = new(), _ses = new() { Interval = TimeSpan.FromSeconds(1.4) };
        private readonly PlakDugmesi _plak;
        private readonly KayanYazi _sarki;
        private readonly TextBlock _sanatci = Yazi("", 13);
        private readonly OynaticiDugmeleri _dugmeler;
        private readonly KaynakSatiri _kaynak;
        private readonly Button _sabit;
        private readonly Grid _dolu;
        private ImageSource? _boyanan;

        public Medya Medya { get; } = new() { KapakEni = KucukEn, Ayrinti = true };
        public OynaticiCizgisi Cizgi { get; }
        public SozYazisi Soz { get; } = new(13, HorizontalAlignment.Left);

        public Gorunus(Baglam b, MuzikIcerik sahip)
        {
            (_b, _sahip) = (b, sahip);
            _plak = new PlakDugmesi(b, Medya) { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 18, 0) };
            _plak.SesYazisi += SesiYaz;
            _sarki = new KayanYazi(new TextBlock { Boy = 20, FontWeight = FontWeights.SemiBold });
            _sanatci.Opacity = 0.82;
            _dugmeler = new OynaticiDugmeleri(Medya, 34) { Margin = new Thickness(-7, 8, 0, 0) };
            Cizgi = new OynaticiCizgisi(Medya);
            _kaynak = new KaynakSatiri(b);
            _sabit = Simge("", "", () => { b.MuzikSabitle(); SabitiYaz(); }, 26);
            var ust = new DockPanel { Margin = new Thickness(0, 0, 0, 4), LastChildFill = false };
            foreach (var d in (Button[])[Simge("\uE740", Dil.C("Büyük mod"), () => BuyukOynatici.Ac(b), 26), _sabit]) { DockPanel.SetDock(d, Dock.Right); ust.Children.Add(d); }
            ust.Children.Add(_kaynak);
            var sag = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { ust, _sarki, _sanatci, Soz, _dugmeler } };
            DockPanel.SetDock(Cizgi, Dock.Bottom);
            _dolu = new Grid { Visibility = Visibility.Collapsed, Children = { new DockPanel { Children = { Cizgi, _plak, sag } } } };
            sahip._ic.Children.Clear();
            sahip._ic.Children.Add(_dolu);
            SabitiYaz();
            Medya.Degisti += Yaz;
            Medya.KonumDegisti += Yer;
            _tik.Tick += (_, _) => Yer();
            _ses.Tick += (_, _) => { _ses.Stop(); _sanatci.Text = Medya.Sanatci; };
        }

        public void Kapat()
        {
            _tik.Stop();
            _ses.Stop();
            _plak.Sifirla();
            Medya.Dispose();
        }

        private void Yer()
        {
            Cizgi.Yaz(Medya);
            _plak.Yer(Medya);
            Soz.Yer(Medya);
        }

        private async void Yaz()
        {
            if (!Medya.Hazir) return;
            _dolu.Visibility = Medya.Var ? Visibility.Visible : Visibility.Collapsed;
            if (!Medya.Var)
            {
                _tik.Stop();
                if (_sahip._ic.Children.Count < 2) _sahip._ic.Children.Add(new Bos { Sikisik = true, Simge = "\uE8D6", Metin = Dil.C("Çalan bir şey yok. Bir şarkı veya video başlat, burada görünsün.") });
                _sahip.Boya(null);
                _boyanan = null;
                return;
            }
            if (_sahip._ic.Children.Count > 1) _sahip._ic.Children.RemoveAt(1);
            _sarki.Metin = string.IsNullOrWhiteSpace(Medya.Baslik) ? Dil.C("Adsız") : Medya.Baslik;
            if (!_ses.IsEnabled) _sanatci.Text = Medya.Sanatci;
            _plak.Yaz(Medya);
            _dugmeler.Yaz(Medya);
            _kaynak.Yaz(Medya, _plak.Uygulama);
            if (_boyanan != Medya.Kapak) _sahip.Boya(_boyanan = Medya.Kapak);
            Yer();
            await Soz.Yaz(Medya);
            _tik.Interval = TimeSpan.FromMilliseconds(Soz.Var ? 250 : 1000);
            _tik.IsEnabled = Medya.Caliyor && _sahip._g == this;
        }

        private void SesiYaz(string metin)
        {
            _sanatci.Text = metin;
            _ses.Stop();
            _ses.Start();
        }

        private void SabitiYaz()
        {
            var ad = _b.MuzikSabit ? Dil.C("Sabitlemeyi kaldır") : Dil.C("Müziği sabitle");
            ((TextBlock)_sabit.Content).Text = _b.MuzikSabit ? "\uE77A" : "\uE718";
            _sabit.ToolTip = ad;
            AutomationProperties.SetName(_sabit, ad);
        }
    }

    internal static async Task<BitmapImage?> KapakAl(IRandomAccessStreamReference kaynak, int en = KucukEn)
    {
        try
        {
            using var akis = await kaynak.OpenReadAsync();
            using var bellek = new MemoryStream();
            await akis.AsStreamForRead().CopyToAsync(bellek);
            bellek.Position = 0;
            var r = new BitmapImage();
            r.BeginInit();
            r.CacheOption = BitmapCacheOption.OnLoad;
            r.DecodePixelWidth = en;
            r.StreamSource = bellek;
            r.EndInit();
            r.Freeze();
            return r;
        }
        // Resmi başka uygulama veriyor: bozuk, boş veya tanınmayan biçimde olabilir. Kapaksız da çalışır.
        catch (Exception) { return null; }
    }
}
