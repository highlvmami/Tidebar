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
    private readonly CompositionRoundedRectangleGeometry _sekil;
    private readonly CompositionColorBrush _renk;
    private ContainerVisual? _bag;
    private CompositionRoundedRectangleGeometry? _bagSekli;

    public static bool Destekleniyor => OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000);

    public CamKatmani()
    {
        var c = CompositorAl();
        _pencere = CreateWindowExW(
            WS_EX_NOREDIRECTIONBITMAP | WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW | WS_EX_TOPMOST,
            "Static", null, WS_POPUP, 0, 0, 1, 1, 0, 0, 0, 0);
        if (_pencere == 0) throw new System.ComponentModel.Win32Exception(Marshal.GetLastPInvokeError());
        SetLayeredWindowAttributes(_pencere, 0, 255, LWA_ALPHA);
        var acik = 1;
        Marshal.ThrowExceptionForHR(DwmSetWindowAttribute(_pencere, DWMWA_USE_HOSTBACKDROPBRUSH, ref acik, sizeof(int)));

        var arayuz = c.As<ICompositorDesktopInterop>();
        Marshal.ThrowExceptionForHR(arayuz.CreateDesktopWindowTarget(_pencere, false, out var ham));
        _hedef = DesktopWindowTarget.FromAbi(ham);
        Marshal.Release(ham);

        _sekil = c.CreateRoundedRectangleGeometry();
        _renk = c.CreateColorBrush();
        _kok = c.CreateContainerVisual();
        _kok.RelativeSizeAdjustment = Vector2.One;
        _kok.Children.InsertAtTop(Parca(c, _sekil));
        _hedef.Root = _kok;
    }

    public Color Renk { set => _renk.Color = value; }

    /// <summary>İçeriği çizen pencerenin sahibi olarak verilir; böylece cam her zaman onun altında kalır.</summary>
    public nint Tutamac => _pencere;

    /// <summary>Camı fiziksel piksel olarak yerleştirir.</summary>
    public void Yerlestir(int x, int y, int genislik, int yukseklik) =>
        SetWindowPos(_pencere, 0, x, y, genislik, yukseklik, SWP_NOACTIVATE | SWP_NOZORDER);

    public void Goster(bool gorunur) => ShowWindow(_pencere, gorunur ? SW_SHOWNA : SW_HIDE);

    /// <summary>Şekli pencere içinde, fiziksel piksel olarak ayarlar.</summary>
    public void Sekil(double x, double y, double genislik, double yukseklik, double kose)
    {
        _sekil.Offset = new Vector2((float)x, (float)y);
        _sekil.Size = new Vector2((float)Math.Max(0, genislik), (float)Math.Max(0, yukseklik));
        _sekil.CornerRadius = new Vector2((float)kose);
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
