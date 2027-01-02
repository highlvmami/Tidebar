using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Tidebar.App.Gorsel;
using Tidebar.Native;
using Tidebar.Render;

namespace Tidebar.App.Ortam;

/// <summary>
/// Masaüstünün üstünde duran saydam pencere. İçeriği WPF çizer, arkasındaki cam ayrı bir katmandır.
/// Gövde dışındaki alan tıklamaları alttaki pencereye geçirir.
/// </summary>
public abstract class KatmanPenceresi : Window
{
    // Tamamen saydam piksel tıklamayı almaz; cam açıkken gövde neredeyse saydam çizilir.
    private static readonly Brush CamUstu = Dondur(new SolidColorBrush(Color.FromArgb(2, 0, 0, 0)));
    private static readonly Brush CamKenari = Palet.OrtuFircasi(46);
    private readonly KatmanSusu _sus = new();

    private readonly Gorunum _gorunum;
    private CamKatmani? _cam;
    private bool _gizli;
    private bool _camBekliyor;
    private Rect _sekil;
    private double _kose, _sonKose;
    private Rect _bagSekli = Rect.Empty;
    private readonly Border _bag = new() { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Visibility = Visibility.Collapsed };

    protected KatmanPenceresi(Ekran ekran, Gorunum gorunum)
    {
        Ekran = ekran;
        _gorunum = gorunum;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        UseLayoutRounding = true;
        SetBinding(FontFamilyProperty, new System.Windows.Data.Binding(nameof(Palet.Yazi)) { Source = Palet.Tek });
        WindowStartupLocation = WindowStartupLocation.Manual;
        Govde = new Border { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, BorderThickness = new Thickness(1) };
        Content = new Grid { Children = { _bag, Govde, _sus } };
        _gorunum.Degisti += GorunumUygula;
        _gorunum.SusDegisti += SusUygula;
        _gorunum.ParcaDegisti += ParcaUygula;
        _gorunum.OdakDegisti += SolmaUygula;
        MouseEnter += (_, _) => SolmaUygula();
        MouseLeave += (_, _) => SolmaUygula();
        Loaded += (_, _) => SolmaUygula();
        Palet.Tek.Degisti += PaletDegisti;
        SusUygula();
        MouseMove += (_, e) => HerSus(s => s.Imlec(e.GetPosition(s)));
        MouseLeave += (_, _) => HerSus(s => s.Imlec(null));
        PreviewMouseLeftButtonDown += (_, e) =>
        {
            HerSus(s => s.Tikla(e.GetPosition(s)));
            var x = (Ekran.Alan.Sol + Ekran.Alan.Sag) / 2.0;
            _gorunum.SesCal(Core.SesTuru.Tik, (PointToScreen(e.GetPosition(this)).X - x) / (Ekran.Alan.Genislik / 2.0));
        };
    }

    public Ekran Ekran { get; }

    /// <summary>Pencerenin ekrandaki yeri, fiziksel piksel.</summary>
    protected abstract Dikdortgen Yer { get; }

    /// <summary>Gölgenin yayılması, kayması ve koyuluğu. Üç basamak vardır: ada ve dock, paneller, küçük kutular.</summary>
    private protected virtual (double Bulanik, double Kayma, double Koyuluk) Derinlik => (18, 4, 0.34);
    private protected static readonly (double, double, double) PanelDerinligi = (30, 8, 0.42), KucukDerinlik = (10, 2, 0.28);

    /// <summary>Kendi rengi olabilen parçanın kimliği: ada, dock, panel veya menu.</summary>
    protected abstract string Parca { get; }

    /// <summary>Klavye odağı alan pencerelerde true.</summary>
    protected virtual bool Odaklanir => false;

    protected Border Govde { get; }
    internal FrameworkElement DonenKisim => Govde;

    public bool Gizli
    {
        get => _gizli;
        set
        {
            if (_gizli == value) return;
            _gizli = value;
            Visibility = value ? Visibility.Hidden : Visibility.Visible;
            _cam?.Goster(!value);
            if (!value) IsikOlc();
        }
    }

    /// <summary>Pencereyi ve camı <see cref="Yer"/> değişince taşır.</summary>
    protected void Tasi()
    {
        var p = new WindowInteropHelper(this).Handle;
        if (p == 0) return;
        var y = Yer;
        Pencere.EnUsteYerlestir(p, y.Sol, y.Ust, y.Genislik, y.Yukseklik);
        _cam?.Yerlestir(y.Sol, y.Ust, y.Genislik, y.Yukseklik);
    }

    /// <summary>Gövdenin yerini ve köşesini ayarlar. Cam da aynı karede aynı şekle geçer.</summary>
    protected void SekilAyarla(double x, double y, double genislik, double yukseklik, double kose)
    {
        _sonKose = kose;
        kose *= Palet.Tek.Tema.Kose;
        _sekil = new Rect(x, y, genislik, yukseklik);
        _kose = kose;
        Govde.Margin = new Thickness(x, y, 0, 0);
        Govde.Width = genislik;
        Govde.Height = yukseklik;
        Govde.CornerRadius = new CornerRadius(kose);
        _sus.Sekil(_sekil, kose);
        // Cam hemen, WPF ise bir sonraki karede ekrana gelir. Camı çizimden sonraya bırakmak kenarları eşler.
        if (_camBekliyor) return;
        _camBekliyor = true;
        Dispatcher.InvokeAsync(() => { _camBekliyor = false; CamSekli(); }, System.Windows.Threading.DispatcherPriority.Loaded);
    }

    /// <summary>Asıl gövdenin yanındaki ayrı kapsüller; hepsi onun rengini, camını ve süsünü taşır.</summary>
    protected void EkSekiller(IReadOnlyList<Rect> yerler, double kose)
    {
        _ekSonKose = kose;
        kose *= Palet.Tek.Tema.Kose;
        while (_ekler.Count < yerler.Count) EkOlustur();
        _ekSekilleri = [.. yerler];
        // Kısa kapsülde köşe yarım boyu geçmez, yoksa uçları sivrilir.
        _ekKoseler = [.. yerler.Select(r => Math.Min(kose, Math.Min(r.Width, r.Height) / 2))];
        for (var i = 0; i < _ekler.Count; i++)
        {
            var (b, s) = _ekler[i];
            b.Visibility = s.Visibility = i < yerler.Count ? Visibility.Visible : Visibility.Collapsed;
            if (i >= yerler.Count) continue;
            (b.Margin, b.Width, b.Height, b.CornerRadius) = (new Thickness(yerler[i].X, yerler[i].Y, 0, 0), yerler[i].Width, yerler[i].Height, new CornerRadius(_ekKoseler[i]));
            s.Sekil(yerler[i], _ekKoseler[i]);
        }
    }
    private readonly List<(Border Govde, KatmanSusu Sus)> _ekler = [];
    private Rect[] _ekSekilleri = [];
    private double[] _ekKoseler = [];
    private double _ekSonKose;

    private void EkOlustur()
    {
        var b = new Border { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, BorderThickness = new Thickness(1), Background = Govde.Background, BorderBrush = Govde.BorderBrush };
        var s = new KatmanSusu();
        s.BayraklariUygula(_gorunum.Bayrak);
        // Süsün hemen altına girer, içerik hepsinin üstünde kalır.
        var l = ((Grid)Content).Children;
        l.Insert(l.IndexOf(_sus), b);
        l.Insert(l.IndexOf(_sus), s);
        _ekler.Add((b, s));
    }

    private void HerSus(Action<KatmanSusu> yap)
    {
        yap(_sus);
        foreach (var (_, s) in _ekler) yap(s);
    }

    /// <summary>Gövdeyi komşusuna bağlayan ince boyun. Boş dikdörtgen bağı kaldırır.</summary>
    protected void BagAyarla(Rect r)
    {
        if (r == _bagSekli) return;
        _bagSekli = r;
        _bag.Visibility = r.IsEmpty ? Visibility.Collapsed : Visibility.Visible;
        if (r.IsEmpty) return;
        _bag.Margin = new Thickness(r.X, r.Y, 0, 0);
        (_bag.Width, _bag.Height) = (r.Width, r.Height);
        // Cam açıkken rengi cam verir.
        _bag.Background = _cam is null ? Govde.Background : null;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var p = new WindowInteropHelper(this).Handle;
        Pencere.KatmanYap(p, Odaklanir);
        var y = Yer;
        // İki kez: ilki pencereyi doğru monitöre taşır, DPI değişimi boyutu bozarsa ikincisi düzeltir.
        Pencere.EnUsteYerlestir(p, y.Sol, y.Ust, y.Genislik, y.Yukseklik);
        Pencere.EnUsteYerlestir(p, y.Sol, y.Ust, y.Genislik, y.Yukseklik);
        GorunumUygula();
        _gorunum.OrtamDegisti += IsikOlc;
        Dispatcher.InvokeAsync(IsikOlc, System.Windows.Threading.DispatcherPriority.Background);
    }

    protected override void OnClosed(EventArgs e)
    {
        _gorunum.Degisti -= GorunumUygula;
        _gorunum.SusDegisti -= SusUygula;
        _gorunum.ParcaDegisti -= ParcaUygula;
        _gorunum.OdakDegisti -= SolmaUygula;
        _gorunum.OrtamDegisti -= IsikOlc;
        Palet.Tek.Degisti -= PaletDegisti;
        base.OnClosed(e);
        _cam?.Dispose();
        _cam = null;
    }

    /// <summary>Odak süresinde geri çekilsin mi. İmleç gelince eski hâline döner.</summary>
    protected virtual bool OdaktaSoluk => false;
    /// <summary>Pencerenin kendi saydamlığı, 0-1. İmleç üstüne gelince tam görünür.</summary>
    protected virtual double Saydamlik => 1;
    private const double SolukOran = 0.42;
    private double _solma = 1;

    protected void SolmaUygula()
    {
        var odakta = _gorunum.Odak && OdaktaSoluk;
        var hedef = IsMouseOver ? 1 : Saydamlik * (odakta ? SolukOran : 1);
        if (_solma == hedef) return;
        _solma = hedef;
        if (_cam is not null) _cam.Renk = CamRengi;
        ((UIElement)Content).BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(hedef, AnimasyonMotoru.HareketAzalt ? TimeSpan.Zero : TimeSpan.FromMilliseconds(hedef == 1 ? 160 : odakta ? 900 : 260)));
    }

    private void SusUygula()
    {
        HerSus(s => s.BayraklariUygula(_gorunum.Bayrak));
        KenarUygula();
        IsikOlc();
    }

    /// <summary>Kenarda bir tur dönen ışık: yeni bir şey geldi.</summary>
    protected void IsikDondur() { if (_gorunum.Bayrak("isik-donus") && !AnimasyonMotoru.HareketAzalt && !_gizli) _sus.IsikDondur(); }

    private void KenarUygula()
    {
        if (_cam is null) return;
        var v = Palet.Tek.Vurgu;
        _cam.Kenar(Ekran.Olcek, _gorunum.Bayrak("gorsel-kirilma") ? Windows.UI.Color.FromArgb(150, 255, 255, 255) : null, Windows.UI.Color.FromArgb(38, v.R, v.G, v.B));
    }

    /// <summary>Camın doluluğunu arkadaki parlaklığa göre ayarlar.</summary>
    private void IsikOlc()
    {
        if (_cam is null || _sekil.Width <= 0 || !IsLoaded) return;
        double? isik = null;
        if (_gorunum.Bayrak("cam-okunur"))
        {
            var (y, o) = (Yer, Ekran.Olcek);
            var (sol, ust) = (y.Sol + (int)(_sekil.X * o), y.Ust + (int)(_sekil.Y * o));
            isik = ArkaIsik.Bak(new Dikdortgen(sol, ust, sol + (int)(_sekil.Width * o), ust + (int)(_sekil.Height * o)), Ekran.Alan, Palet.Tek.Tema.AcikMi);
        }
        if (_isik == isik) return;
        _isik = isik;
        _cam.Renk = CamRengi;
    }
    private double? _isik;

    private void ParcaUygula()
    {
        if (_cam is not null) _cam.Renk = CamRengi;
        GorunumUygula();
    }

    private void PaletDegisti()
    {
        if (_cam is not null) { _cam.Renk = CamRengi; KenarUygula(); }
        if (!_sekil.IsEmpty && _sekil.Width > 0) SekilAyarla(_sekil.X, _sekil.Y, _sekil.Width, _sekil.Height, _sonKose);
        if (_ekSekilleri.Length > 0) EkSekiller(_ekSekilleri, _ekSonKose);
        GorunumUygula();
    }

    /// <summary>Camın inemeyeceği doluluk. Kullanıcı bu parçanın doluluğunu kendisi seçtiyse geçmez.</summary>
    protected virtual double EnAzDoluluk => 0;
    protected void CamYenile() { if (_cam is not null) _cam.Renk = CamRengi; }

    private Windows.UI.Color CamRengi
    {
        get
        {
            var t = Palet.Tek.Tema;
            var p = _gorunum.Parca(Parca);
            var (r, g, b) = p.Zemin(t);
            var cam = p.Cam is null ? Math.Max(p.Doluluk(t), EnAzDoluluk) : p.Doluluk(t);
            return Windows.UI.Color.FromArgb((byte)((_isik is { } i ? t.GerekenCam(i, (r, g, b), cam) : cam) * 255 * _solma), r, g, b);
        }
    }

    private void GorunumUygula()
    {
        var p = new WindowInteropHelper(this);
        if (p.Handle == 0) return;

        if (_gorunum.CamAcik && _cam is null)
        {
            _cam = new CamKatmani { Renk = CamRengi };
            var (bulanik, kayma, koyuluk) = Derinlik;
            _cam.Golge(bulanik * Ekran.Olcek, kayma * Ekran.Olcek, koyuluk);
            KenarUygula();
            // Sahip olunan pencere her zaman sahibinin üstünde durur, böylece cam hep altta kalır.
            p.Owner = _cam.Tutamac;
            var y = Yer;
            _cam.Yerlestir(y.Sol, y.Ust, y.Genislik, y.Yukseklik);
            CamSekli();
            _cam.Goster(!_gizli);
        }
        else if (!_gorunum.CamAcik && _cam is not null)
        {
            p.Owner = 0;
            _cam.Dispose();
            _cam = null;
        }

        Govde.Background = _gorunum.YuksekKontrast ? SystemColors.WindowBrush : _cam is null ? new SolidColorBrush(DuzRenk) : CamUstu;
        Govde.BorderBrush = _gorunum.YuksekKontrast ? SystemColors.WindowTextBrush : CamKenari;
        foreach (var (b, _) in _ekler) (b.Background, b.BorderBrush) = (Govde.Background, Govde.BorderBrush);
        Foreground = _gorunum.YuksekKontrast ? SystemColors.WindowTextBrush : (Brush)FindResource("Metin");
    }

    /// <summary>Cam yokken (pilde, saydamlık kapalıyken) zemin.</summary>
    private Color DuzRenk
    {
        get
        {
            var p = _gorunum.Parca(Parca);
            if (p.Renk.Length == 0) return Color.FromArgb(242, Palet.Tek.Zemin.R, Palet.Tek.Zemin.G, Palet.Tek.Zemin.B);
            var (r, g, b) = p.Zemin(Palet.Tek.Tema);
            return Color.FromArgb(242, r, g, b);
        }
    }

    private void CamSekli()
    {
        var o = Ekran.Olcek;
        _cam?.Sekil(_sekil.X * o, _sekil.Y * o, _sekil.Width * o, _sekil.Height * o, _kose * o);
        for (var i = 0; i < _ekSekilleri.Length; i++) _cam?.Sekil(_ekSekilleri[i].X * o, _ekSekilleri[i].Y * o, _ekSekilleri[i].Width * o, _ekSekilleri[i].Height * o, _ekKoseler[i] * o, i + 1);
        _cam?.EkleriGizle(_ekSekilleri.Length + 1);
        if (_bagSekli.IsEmpty) _cam?.Bag(0, 0, 0, 0);
        else _cam?.Bag(_bagSekli.X * o, _bagSekli.Y * o, _bagSekli.Width * o, _bagSekli.Height * o);
    }

    private static Brush Dondur(Brush b) { b.Freeze(); return b; }
}
