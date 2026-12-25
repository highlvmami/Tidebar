using System.Numerics;
using System.Runtime.InteropServices;
using Windows.UI;
using Windows.UI.Composition;
using Windows.UI.Composition.Desktop;
using WinRT;

namespace Tidebar.Render;

/// <summary>
/// Arkasını bulanıklaştıran, serbest boyutlu yuvarlak köşeli cam. WPF penceresinin hemen altında duran,
/// tıklamaları geçiren ayrı bir penceredir. Yalnızca Windows 11'de çalışır.
/// </summary>
public sealed partial class CamKatmani : IDisposable
{
    private static Compositor? s_compositor;
    private static nint s_kuyruk;

    private readonly nint _pencere;
    private readonly DesktopWindowTarget _hedef;
    private readonly ContainerVisual _kok;
    /// <summary>İlki asıl gövde, sonrakiler yanındaki ayrı kapsüller. Hepsi aynı camı, gölgeyi ve kenarı taşır.</summary>
    private readonly List<Kapsul> _kapsuller = [];
    private readonly CompositionColorBrush _renk;
    private ContainerVisual? _bag;
    private CompositionRoundedRectangleGeometry? _bagSekli;

    public static bool Destekleniyor => OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000);

    public CamKatmani()
    {
        _pencere = BosPencere(out _kok, out _hedef);
        var c = _kok.Compositor;
        var acik = 1;
        Marshal.ThrowExceptionForHR(DwmSetWindowAttribute(_pencere, DWMWA_USE_HOSTBACKDROPBRUSH, ref acik, sizeof(int)));

        _renk = c.CreateColorBrush();
        KapsulEkle();
    }

    private sealed class Kapsul
    {
        public required CompositionRoundedRectangleGeometry Sekil { get; init; }
        public List<(CompositionRoundedRectangleGeometry Sekil, float Tasma)> Golge { get; } = [];
        public ShapeVisual? Kenar { get; set; }
    }

    private void KapsulEkle()
    {
        var c = _kok.Compositor;
        var k = new Kapsul { Sekil = c.CreateRoundedRectangleGeometry() };
        _kapsuller.Add(k);
        _kok.Children.InsertAtTop(Parca(c, k.Sekil));
        if (_golge is { } g) GolgeCiz(k, g.Bulanik, g.Koyuluk);
        if (_isik is { } i) KenarCiz(k, i.Kalinlik, i.Isik, i.Soluk);
    }
    private (double Bulanik, double Kayma, double Koyuluk)? _golge;
    private (double Kalinlik, Color Isik, Color Soluk)? _isik;

    /// <summary>Tıklamayı geçiren, içine çizim yapılacak boş pencere.</summary>
    internal static nint BosPencere(out ContainerVisual kok, out DesktopWindowTarget hedef)
    {
        var c = CompositorAl();
        var p = CreateWindowExW(
            WS_EX_NOREDIRECTIONBITMAP | WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW | WS_EX_TOPMOST,
            "Static", null, WS_POPUP, 0, 0, 1, 1, 0, 0, 0, 0);
        if (p == 0) throw new System.ComponentModel.Win32Exception(Marshal.GetLastPInvokeError());
        SetLayeredWindowAttributes(p, 0, 255, LWA_ALPHA);
        Marshal.ThrowExceptionForHR(c.As<ICompositorDesktopInterop>().CreateDesktopWindowTarget(p, false, out var ham));
        hedef = DesktopWindowTarget.FromAbi(ham);
        Marshal.Release(ham);
        kok = c.CreateContainerVisual();
        kok.RelativeSizeAdjustment = Vector2.One;
        hedef.Root = kok;
        return p;
    }

    internal static void PencereyiGoster(nint p, int x, int y, int genislik, int yukseklik)
    {
        SetWindowPos(p, 0, x, y, genislik, yukseklik, SWP_NOACTIVATE | SWP_NOZORDER);
        ShowWindow(p, SW_SHOWNA);
    }

    internal static void PencereyiKapat(nint p) => DestroyWindow(p);

    private const int GolgeKati = 14;

    /// <summary>Camın arkasına yumuşak gölge koyar. Cam opak bir yansıma çizdiği için gölge yalnızca dışarıda görünür.</summary>
    /// <remarks>İç içe, giderek soluklaşan şekillerden oluşur. Windows'un hazır gölgesi uzun ve hareketli camda yarıda kesiliyor, siyah iz bırakıyordu.</remarks>
    public void Golge(double bulanik, double kayma, double koyuluk)
    {
        if (_golge is not null) return;
        _golge = (bulanik, kayma, koyuluk);
        foreach (var k in _kapsuller) GolgeCiz(k, bulanik, koyuluk);
    }

    private void GolgeCiz(Kapsul k, double bulanik, double koyuluk)
    {
        var c = _kok.Compositor;
        var g = c.CreateShapeVisual();
        g.RelativeSizeAdjustment = Vector2.One;
        // En dıştaki kat en önce çizilir; her kat, kendi halkasındaki toplam koyuluğu tamamlar.
        double toplam = 0;
        for (var i = GolgeKati; i >= 1; i--)
        {
            var hedef = koyuluk * 0.6 * Math.Pow(1 - (i - 0.5) / GolgeKati, 2);
            var renk = Color.FromArgb((byte)Math.Round(255 * (1 - (1 - hedef) / (1 - toplam))), 0, 0, 0);
            if (renk.A == 0) continue;
            toplam = 1 - (1 - toplam) * (1 - renk.A / 255.0);
            var sekil = c.CreateRoundedRectangleGeometry();
            var dolgu = c.CreateSpriteShape(sekil);
            dolgu.FillBrush = c.CreateColorBrush(renk);
            g.Shapes.Add(dolgu);
            k.Golge.Add((sekil, (float)(bulanik * i / GolgeKati)));
        }
        // En altta durur, komşu kapsülün camını karartmaz.
        _kok.Children.InsertAtBottom(g);
        GolgeYerlestir(k);
    }

    private void GolgeYerlestir(Kapsul k)
    {
        var (yer, boy, kayma) = (k.Sekil.Offset, k.Sekil.Size, (float)(_golge?.Kayma ?? 0));
        foreach (var (s, t) in k.Golge)
        {
            // Cam gizliyken gölgesi de kalmaz.
            s.Size = boy.X <= 0 || boy.Y <= 0 ? Vector2.Zero : boy + new Vector2(2 * t);
            s.Offset = yer + new Vector2(-t, kayma - t);
            s.CornerRadius = k.Sekil.CornerRadius + new Vector2(t);
        }
    }

    /// <summary>Kenarda ışığın büküldüğü ince halka. Ekran kartında çizilir, durağanken iş yapmaz. null kaldırır.</summary>
    public void Kenar(double kalinlik, Color? isik, Color soluk)
    {
        _isik = isik is { } i ? (kalinlik, i, soluk) : null;
        foreach (var k in _kapsuller)
        {
            if (k.Kenar is not null) { _kok.Children.Remove(k.Kenar); k.Kenar.Dispose(); k.Kenar = null; }
            if (isik is { } r) KenarCiz(k, kalinlik, r, soluk);
        }
    }

    private void KenarCiz(Kapsul kapsul, double kalinlik, Color i, Color soluk)
    {
        var c = _kok.Compositor;
        var kenar = kapsul.Kenar = c.CreateShapeVisual();
        kenar.RelativeSizeAdjustment = Vector2.One;
        // Dıştaki geniş ve soluk, içteki ince ve parlak çizgi birlikte kalın bir cam kenarı gibi durur.
        foreach (var (k, renk) in ((double, Color)[])[(kalinlik * 6, soluk), (kalinlik * 3, soluk), (kalinlik * 2, i)])
        {
            var f = c.CreateLinearGradientBrush();
            (f.StartPoint, f.EndPoint) = (Vector2.Zero, Vector2.One);
            f.ColorStops.Add(c.CreateColorGradientStop(0, renk));
            f.ColorStops.Add(c.CreateColorGradientStop(0.35f, Color.FromArgb((byte)(renk.A / 5), renk.R, renk.G, renk.B)));
            f.ColorStops.Add(c.CreateColorGradientStop(0.65f, Color.FromArgb((byte)(renk.A / 8), renk.R, renk.G, renk.B)));
            f.ColorStops.Add(c.CreateColorGradientStop(1, Color.FromArgb((byte)(renk.A * 3 / 4), renk.R, renk.G, renk.B)));
            var s = c.CreateSpriteShape(kapsul.Sekil);
            (s.StrokeBrush, s.StrokeThickness) = (f, (float)k);
            kenar.Shapes.Add(s);
        }
        // Çizginin yarısı dışarı taşar; şeklin içine kırpılır.
        kenar.Clip = c.CreateGeometricClip(kapsul.Sekil);
        _kok.Children.InsertAtTop(kenar);
    }

    private Color? _sonRenk;
    /// <summary>İlkinden sonraki renkler yumuşakça geçer.</summary>
    public Color Renk
    {
        set
        {
            if (_sonRenk == value) return;
            if (_sonRenk is null) _renk.Color = value;
            else
            {
                var a = _kok.Compositor.CreateColorKeyFrameAnimation();
                a.InsertKeyFrame(1, value);
                a.Duration = TimeSpan.FromMilliseconds(260);
                _renk.StartAnimation("Color", a);
            }
            _sonRenk = value;
        }
    }

    /// <summary>İçeriği çizen pencerenin sahibi olarak verilir; böylece cam her zaman onun altında kalır.</summary>
    public nint Tutamac => _pencere;

    /// <summary>Camı fiziksel piksel olarak yerleştirir.</summary>
    public void Yerlestir(int x, int y, int genislik, int yukseklik) =>
        SetWindowPos(_pencere, 0, x, y, genislik, yukseklik, SWP_NOACTIVATE | SWP_NOZORDER);

    public void Goster(bool gorunur) => ShowWindow(_pencere, gorunur ? SW_SHOWNA : SW_HIDE);

    /// <summary>Şekli pencere içinde, fiziksel piksel olarak ayarlar.</summary>
    /// <param name="sira">0 asıl gövde, sonrakiler ek kapsüller. Ek kapsül ilk kullanıldığında oluşturulur.</param>
    public void Sekil(double x, double y, double genislik, double yukseklik, double kose, int sira = 0)
    {
        while (_kapsuller.Count <= sira) KapsulEkle();
        var k = _kapsuller[sira];
        k.Sekil.Offset = new Vector2((float)x, (float)y);
        k.Sekil.Size = new Vector2((float)Math.Max(0, genislik), (float)Math.Max(0, yukseklik));
        k.Sekil.CornerRadius = new Vector2((float)kose);
        GolgeYerlestir(k);
    }

    /// <summary>Verilen sıradan sonraki ek kapsülleri gizler.</summary>
    public void EkleriGizle(int ilk)
    {
        for (var i = ilk; i < _kapsuller.Count; i++) if (_kapsuller[i].Sekil.Size != Vector2.Zero) Sekil(0, 0, 0, 0, 0, i);
    }

    /// <summary>İkinci küçük cam parçası. Yalnızca ilk kullanıldığında oluşturulur.</summary>
    public void Bag(double x, double y, double genislik, double yukseklik)
    {
        if (_bag is null)
        {
            if (yukseklik <= 0) return;
            var c = _kok.Compositor;
            _bagSekli = c.CreateRoundedRectangleGeometry();
            _kok.Children.InsertAtBottom(_bag = Parca(c, _bagSekli));
        }
        _bag.IsVisible = yukseklik > 0;
        _bagSekli!.Offset = new Vector2((float)x, (float)y);
        _bagSekli.Size = new Vector2((float)genislik, (float)yukseklik);
    }

    private ContainerVisual Parca(Compositor c, CompositionGeometry sekil)
    {
        var cam = c.CreateSpriteVisual();
        cam.RelativeSizeAdjustment = Vector2.One;
        cam.Brush = c.CreateHostBackdropBrush();
        var boya = c.CreateSpriteVisual();
        boya.RelativeSizeAdjustment = Vector2.One;
        boya.Brush = _renk;
        var p = c.CreateContainerVisual();
        p.RelativeSizeAdjustment = Vector2.One;
        p.Clip = c.CreateGeometricClip(sekil);
        p.Children.InsertAtTop(cam);
        p.Children.InsertAtTop(boya);
        return p;
    }

    public void Dispose()
    {
        _hedef.Dispose();
        _kok.Dispose();
        DestroyWindow(_pencere);
    }

    private static Compositor CompositorAl()
    {
        if (s_compositor is not null) return s_compositor;
        if (Windows.System.DispatcherQueue.GetForCurrentThread() is null)
        {
            var secenek = new DispatcherQueueOptions { dwSize = Marshal.SizeOf<DispatcherQueueOptions>(), threadType = 2, apartmentType = 2 };
            Marshal.ThrowExceptionForHR(CreateDispatcherQueueController(secenek, out s_kuyruk));
        }
        return s_compositor = new Compositor();
    }

    [ComImport, Guid("29E691FA-4567-4DCA-B319-D0F207EB6807"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ICompositorDesktopInterop
    {
        [PreserveSig] int CreateDesktopWindowTarget(nint pencere, [MarshalAs(UnmanagedType.Bool)] bool enUstte, out nint hedef);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DispatcherQueueOptions { public int dwSize, threadType, apartmentType; }

    private const uint WS_POPUP = 0x80000000, WS_EX_TOPMOST = 8, WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80,
        WS_EX_LAYERED = 0x80000, WS_EX_NOREDIRECTIONBITMAP = 0x200000, WS_EX_NOACTIVATE = 0x8000000;
    private const uint SWP_NOACTIVATE = 0x10, SWP_NOZORDER = 4, LWA_ALPHA = 2;
    private const int DWMWA_USE_HOSTBACKDROPBRUSH = 17, SW_HIDE = 0, SW_SHOWNA = 8;

    [LibraryImport("user32.dll", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint CreateWindowExW(uint ex, string sinif, string? ad, uint stil, int x, int y, int g, int b, nint ust, nint menu, nint ornek, nint veri);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool DestroyWindow(nint p);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool ShowWindow(nint p, int komut);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool SetWindowPos(nint p, nint sonra, int x, int y, int g, int b, uint bayrak);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool SetLayeredWindowAttributes(nint p, uint renk, byte alfa, uint bayrak);
    [LibraryImport("dwmapi.dll")] private static partial int DwmSetWindowAttribute(nint p, int oznitelik, ref int deger, int boyut);
    [LibraryImport("coremessaging.dll")] private static partial int CreateDispatcherQueueController(DispatcherQueueOptions secenek, out nint kuyruk);
}
