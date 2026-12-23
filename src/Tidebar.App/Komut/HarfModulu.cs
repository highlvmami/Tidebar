using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Core.Modul;
using Tidebar.Native;
using Tidebar.App.Gorsel;

namespace Tidebar.App.Komut;

/// <summary>Windows+Alt+F: öndeki pencerenin düğmelerine harf koyar, harfi yazınca basar. Klavye yalnızca harfler ekrandayken ve Tidebar'ın kendi penceresinden okunur.</summary>
internal sealed class HarfModulu(Baglam baglam) : IModul
{
    private const int KisayolKimligi = 0x7B04;
    private static readonly TimeSpan Sure = TimeSpan.FromSeconds(4);
    private KisayolTusu? _kisayol;
    private Window? _pencere;
    private bool _ariyor;
    private Func<IEnumerable<Komut>>? _komutlar;

    public void Baslat()
    {
        _kisayol = KisayolTusu.WinAlt(KisayolKimligi, 'F');
        if (_kisayol is null) baglam.AdadaGoster(Dil.C("Windows+Alt+F başka bir uygulamada, harfler arama kutusundan açılır"));
        ComponentDispatcher.ThreadFilterMessage += Geldi;
        baglam.KomutKaynaklari.Add(_komutlar = () => [new("harfler", Dil.C("Düğmelere harf koy"), "\uE765", Ac)]);
    }

    public void Durdur()
    {
        ComponentDispatcher.ThreadFilterMessage -= Geldi;
        _kisayol?.Dispose();
        baglam.KomutKaynaklari.Remove(_komutlar!);
        _pencere?.Close();
    }

    private void Geldi(ref MSG i, ref bool islendi)
    {
        if (i.message != KisayolTusu.Ileti || i.wParam != KisayolKimligi) return;
        islendi = true;
        if (_pencere is not null) _pencere.Close(); else Ac();
    }

    private async void Ac()
    {
        var p = AcikPencereler.Ondeki();
        if (_ariyor || _pencere is not null || p == 0) return;
        _ariyor = true;
        // Bazı uygulamalar öğe listesini yavaş verir; arayüz beklemesin.
        var is_ = Task.Run(() => Bul(p));
        var bitti = await Task.WhenAny(is_, Task.Delay(Sure));
        _ariyor = false;
        var l = bitti == is_ && is_.IsCompletedSuccessfully ? is_.Result : [];
        if (l.Count == 0) { baglam.AdadaGoster(Dil.C("Bu pencerede harf konacak düğme bulunamadı")); return; }
        if (AcikPencereler.Ondeki() == p) Goster(p, l);
    }

    private static List<(AutomationElement E, Rect Yer)> Bul(nint p)
    {
        try
        {
            var tiklanir = new OrCondition(new PropertyCondition(AutomationElement.IsInvokePatternAvailableProperty, true), new PropertyCondition(AutomationElement.IsTogglePatternAvailableProperty, true),
                new PropertyCondition(AutomationElement.IsSelectionItemPatternAvailableProperty, true), new PropertyCondition(AutomationElement.IsExpandCollapsePatternAvailableProperty, true), new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Edit));
            var kosul = new AndCondition(new PropertyCondition(AutomationElement.IsEnabledProperty, true), new PropertyCondition(AutomationElement.IsOffscreenProperty, false), tiklanir);
            var onbellek = new CacheRequest();
            onbellek.Add(AutomationElement.BoundingRectangleProperty);
            using (onbellek.Activate())
                return [.. AutomationElement.FromHandle(p).FindAll(TreeScope.Descendants, kosul).Cast<AutomationElement>().Select(e => (e, e.Cached.BoundingRectangle))
                    .Where(x => !x.BoundingRectangle.IsEmpty && x.BoundingRectangle.Width > 4 && x.BoundingRectangle.Height > 4).DistinctBy(x => ((int)x.BoundingRectangle.X / 6, (int)x.BoundingRectangle.Y / 6)).Take(Ipucu.EnFazla)];
        }
        catch (Exception h) when (h is ElementNotAvailableException or System.Runtime.InteropServices.COMException or InvalidOperationException) { return []; }
    }

    private void Goster(nint kaynak, List<(AutomationElement E, Rect Yer)> l)
    {
        var ekran = Masaustu.IzgaraModulu.EkranBul(kaynak);
        var (a, o) = (ekran.Alan, ekran.Olcek);
        var tuval = new Canvas();
        var harfler = Ipucu.Uret(l.Count);
        var kutular = new List<Border>();
        foreach (var ((_, y), h) in l.Zip(harfler))
        {
            var yazi = new TextBlock { Text = h.ToUpperInvariant(), Boy = 12, FontWeight = FontWeights.Bold, Foreground = Brushes.Black };
            var b = new Border { Child = yazi, Background = new SolidColorBrush(Color.FromRgb(255, 214, 102)), Kose = 4, Padding = new Thickness(4, 0, 4, 1) };
            Canvas.SetLeft(b, (y.X - a.Sol) / o);
            Canvas.SetTop(b, (y.Y - a.Ust) / o);
            tuval.Children.Add(b);
            kutular.Add(b);
        }
        var p = new Window
        {
            Title = Dil.C("Tidebar harfler"), WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, AllowsTransparency = true, Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)), ShowInTaskbar = false, Topmost = true,
            WindowStartupLocation = WindowStartupLocation.Manual, Left = a.Sol / o, Top = a.Ust / o, Width = a.Genislik / o, Height = a.Yukseklik / o, Content = tuval,
        };
        var yazilan = "";
        p.PreviewKeyDown += (_, e) =>
        {
            e.Handled = true;
            if (e.Key == Key.Escape) { p.Close(); return; }
            if (e.Key == Key.Back) yazilan = yazilan.Length > 0 ? yazilan[..^1] : "";
            else if (e.Key is >= Key.A and <= Key.Z) yazilan += (char)('a' + (e.Key - Key.A));
            else return;
            var n = harfler.ToList().IndexOf(yazilan);
            if (n >= 0) { p.Close(); Bas(kaynak, l[n]); return; }
            if (!harfler.Any(h => h.StartsWith(yazilan, StringComparison.Ordinal))) { p.Close(); return; }
            for (var i = 0; i < kutular.Count; i++) kutular[i].Visibility = harfler[i].StartsWith(yazilan, StringComparison.Ordinal) ? Visibility.Visible : Visibility.Hidden;
        };
        p.PreviewMouseDown += (_, _) => p.Close();
        var kapaniyor = false;
        p.Closing += (_, _) => kapaniyor = true;
        p.Deactivated += (_, _) => { if (!kapaniyor) p.Close(); };
        p.Closed += (_, _) => _pencere = null;
        _pencere = p;
        p.Show();
        p.Activate();
    }

    private static void Bas(nint kaynak, (AutomationElement E, Rect Yer) o)
    {
        AcikPencereler.OneGetir(kaynak);
        Task.Run(() =>
        {
            try
            {
                if (o.E.TryGetCurrentPattern(InvokePattern.Pattern, out var i)) ((InvokePattern)i).Invoke();
                else if (o.E.TryGetCurrentPattern(TogglePattern.Pattern, out var t)) ((TogglePattern)t).Toggle();
                else if (o.E.TryGetCurrentPattern(SelectionItemPattern.Pattern, out var s)) ((SelectionItemPattern)s).Select();
                else if (o.E.TryGetCurrentPattern(ExpandCollapsePattern.Pattern, out var a)) { var g = (ExpandCollapsePattern)a; if (g.Current.ExpandCollapseState == ExpandCollapseState.Collapsed) g.Expand(); else g.Collapse(); }
                else o.E.SetFocus();
            }
            catch (Exception h) when (h is ElementNotAvailableException or ElementNotEnabledException or InvalidOperationException or System.Runtime.InteropServices.COMException) { }
        });
    }
}
