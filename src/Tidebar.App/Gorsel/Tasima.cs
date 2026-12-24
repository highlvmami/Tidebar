using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace Tidebar.App.Gorsel;

/// <summary>Görev, not ve kopyalanan metni ada, dock ve paneller arasında taşımanın ortak yolu.
/// Kaynak, öğeyi yalnızca bırakılan yer kabul edip "taşındı" derse kendi listesinden çıkarır.</summary>
internal static class Tasima
{
    public const string Bicim = "tidebar-tasi";
    private const int EnUzun = 4000;

    /// <summary>Tidebar'ın kendi içinden sürüklenen öğe mi.</summary>
    public static bool Ic(IDataObject d) => d.GetDataPresent(Bicim);
    public static bool Metin(IDataObject d) => Ic(d) || !d.GetDataPresent(DataFormats.FileDrop) && d.GetDataPresent(DataFormats.UnicodeText);
    public static string? Al(IDataObject d) => (d.GetData(Bicim) ?? d.GetData(DataFormats.UnicodeText)) is string s && s.Trim() is { Length: > 0 } m ? m.Length > EnUzun ? m[..EnUzun] : m : null;

    public static DataObject Paket(string metin)
    {
        var d = new DataObject(DataFormats.UnicodeText, metin);
        d.SetData(Bicim, metin);
        return d;
    }

    /// <param name="tasindi">Öğe başka yere geçti, buradan çıkarılsın. null ise yalnızca kopyalanır.</param>
    public static void Basla(DependencyObject kaynak, DataObject paket, Action? tasindi)
    {
        if (DragDrop.DoDragDrop(kaynak, paket, tasindi is null ? DragDropEffects.Copy : DragDropEffects.Copy | DragDropEffects.Move) == DragDropEffects.Move) tasindi?.Invoke();
    }

    /// <summary>Öğeyi basılı tutup çekince sürüklenir yapar.</summary>
    public static void Kaynak(UIElement e, Func<string?> metin, Action? tasindi)
    {
        Point? bas = null;
        e.PreviewMouseLeftButtonDown += (_, a) => bas = a.GetPosition(e);
        e.PreviewMouseLeftButtonUp += (_, _) => bas = null;
        e.PreviewMouseMove += (_, a) =>
        {
            if (a.LeftButton != MouseButtonState.Pressed) { bas = null; return; }
            if (bas is not { } b || (a.GetPosition(e) - b).Length < 7 || metin() is not { Length: > 0 } m) return;
            bas = null;
            e.ReleaseMouseCapture();
            Basla(e, Paket(m), tasindi);
        };
    }

    /// <summary>Sürüklenen metni alır. Tidebar'ın kendi öğesiyse kaynağından çıkar, başka uygulamadan gelense kopyalanır.</summary>
    public static T Hedef<T>(T e, Func<string, bool> al) where T : UIElement
    {
        e.AllowDrop = true;
        void Bak(DragEventArgs a)
        {
            if (!Metin(a.Data)) return;
            (a.Handled, a.Effects) = (true, Etki(a));
        }
        e.DragEnter += (_, a) => Bak(a);
        e.DragOver += (_, a) => Bak(a);
        e.Drop += (_, a) =>
        {
            if (!Metin(a.Data)) return;
            (a.Handled, a.Effects) = (true, Al(a.Data) is { } m && al(m) ? Etki(a) : DragDropEffects.None);
        };
        return e;
    }

    public static DragDropEffects Etki(DragEventArgs a) => Ic(a.Data) && a.AllowedEffects.HasFlag(DragDropEffects.Move) ? DragDropEffects.Move : DragDropEffects.Copy & a.AllowedEffects;

    /// <summary>Üstünde biraz beklenince açılır: sürüklerken sekme veya panel değiştirmek için.</summary>
    public static void Bekleyince(UIElement e, Action ac, Func<IDataObject, bool>? uygun = null, int ms = 380)
    {
        e.AllowDrop = true;
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
        t.Tick += (_, _) => { t.Stop(); ac(); };
        e.PreviewDragEnter += (_, a) => { if ((uygun ?? Metin)(a.Data)) t.Start(); };
        e.PreviewDragLeave += (_, _) => t.Stop();
        e.PreviewDrop += (_, _) => t.Stop();
    }

    /// <summary>Bırakılacak yerin kenarını yakar.</summary>
    public static void Yak(Border b, string sonuk = "Ortu38")
    {
        b.PreviewDragEnter += (_, a) => { if (Metin(a.Data)) b.SetResourceReference(Border.BorderBrushProperty, "Vurgu"); };
        b.PreviewDragLeave += (_, _) => b.SetResourceReference(Border.BorderBrushProperty, sonuk);
        b.PreviewDrop += (_, _) => b.SetResourceReference(Border.BorderBrushProperty, sonuk);
    }
}
