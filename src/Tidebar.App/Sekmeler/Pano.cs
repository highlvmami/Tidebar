using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Tidebar.Core;
using Tidebar.Native;

namespace Tidebar.App.Sekmeler;

/// <summary>Panoya yazma. Pano başka bir uygulamada kilitliyken hata vermez.</summary>
internal static class Pano
{
    public static bool Yaz(string metin) => Dene(() => Clipboard.SetDataObject(metin, copy: true));
    public static bool Yaz(BitmapSource resim) => Dene(() => Clipboard.SetImage(resim));

    /// <summary>Panodaki metin. Parola yöneticisinin gizlediği veya parolaya benzeyen metinde null.</summary>
    public static string? Oku(bool parolaAtla)
    {
        try
        {
            if (Clipboard.GetDataObject() is not { } v || PanoIzleyici.Gizli(v) || !v.GetDataPresent(DataFormats.UnicodeText)) return null;
            return v.GetData(DataFormats.UnicodeText) is string { Length: > 0 } m && !(parolaAtla && PanoGecmisi.ParolayaBenzer(m)) ? m : null;
        }
        catch (Exception h) when (h is ExternalException or OutOfMemoryException) { return null; }
    }

    private static bool Dene(Action i)
    {
        try { i(); return true; }
        catch (ExternalException) { return false; }
    }
}

/// <summary>Kopyalanan metinleri Windows'un bildirimiyle izler; klavyeyi dinlemez, sürekli bakmaz.</summary>
internal sealed class PanoIzleyici : IDisposable
{
    private readonly HwndSource _pencere;
    private readonly DispatcherTimer _gecikme = new() { Interval = TimeSpan.FromMilliseconds(120) };
    private int _deneme;

    public PanoIzleyici()
    {
        _pencere = new HwndSource(new HwndSourceParameters("Tidebar pano") { ParentWindow = PanoBildirimi.YalnizcaIletiPenceresi, WindowStyle = 0, Width = 0, Height = 0 });
        _pencere.AddHook(Ileti);
        // Kopyalayan uygulama panoyu hâlâ tutuyor olabilir; biraz beklenir, olmazsa birkaç kez denenir.
        _gecikme.Tick += (_, _) => { if (Oku() || ++_deneme >= 8) _gecikme.Stop(); };
        PanoBildirimi.Baslat(_pencere.Handle);
    }

    public PanoGecmisi Gecmis { get; } = new();

    /// <summary>Parolaya benzeyen metin geçmişe alınmasın mı.</summary>
    public Func<bool> ParolaAtla { get; init; } = () => false;

    public void Dispose()
    {
        _gecikme.Stop();
        PanoBildirimi.Durdur(_pencere.Handle);
        _pencere.Dispose();
    }

    private nint Ileti(nint p, int ileti, nint w, nint l, ref bool islendi)
    {
        if (ileti != PanoBildirimi.Ileti) return 0;
        _deneme = 0;
        _gecikme.Stop();
        _gecikme.Start();
        return 0;
    }

    private bool Oku()
    {
        try
        {
            // Pano o an başka uygulamadaysa nesne veya metin boş gelebilir; yeniden denenir.
            if (Clipboard.GetDataObject() is not { } v) return false;
            if (Gizli(v) || !v.GetDataPresent(DataFormats.UnicodeText)) return true;
            if (v.GetData(DataFormats.UnicodeText) is not string metin) return false;
            if (!ParolaAtla() || !PanoGecmisi.ParolayaBenzer(metin)) Gecmis.Ekle(metin);
            return true;
        }
        catch (Exception h) when (h is ExternalException or OutOfMemoryException) { return false; }
    }

    /// <summary>Parola yöneticileri kopyaladıkları metni bu işaretlerle geçmişe kapatır.</summary>
    internal static bool Gizli(IDataObject v) =>
        v.GetDataPresent("ExcludeClipboardContentFromMonitorProcessing")
        || v.GetDataPresent("CanIncludeInClipboardHistory") && v.GetData("CanIncludeInClipboardHistory") is MemoryStream m && m.ReadByte() == 0;
}
