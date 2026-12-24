using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Tidebar.App.DockAlani;
using Tidebar.Core;

namespace Tidebar.App.Sekmeler;

internal sealed partial class RafIcerik : UserControl
{
    private sealed record Oge(string Yol, string Ad, ImageSource? Resim);

    private readonly DosyaRafi _raf;
    private Point? _basilan;

    private readonly Ortam.Baglam _baglam;

    public RafIcerik(DosyaRafi raf, Ortam.Baglam baglam)
    {
        InitializeComponent();
        _baglam = baglam;
        _raf = raf;
        IsVisibleChanged += (_, _) =>
        {
            _raf.Degisti -= Yaz;
            if (!IsVisible) return;
            _raf.Degisti += Yaz;
            Yaz();
        };
        Unloaded += (_, _) => _raf.Degisti -= Yaz;
    }

    private void Yaz()
    {
        Liste.ItemsSource = _raf.Yollar.Select(y => new Oge(y, Path.GetFileName(y) is { Length: > 0 } ad ? ad : y, IkonDeposu.Al(y))).ToList();
        Bosalt.IsEnabled = Telefona.IsEnabled = _raf.Yollar.Count > 0;
        Telefona.Visibility = _baglam.TelefonaYolla is null ? Visibility.Collapsed : Visibility.Visible;
        Durum.Text = _raf.Yollar.Count > 0 ? Dil.C("Dosyayı buradan istediğin yere sürükle") : Dil.C("Dosyaları buraya sürükleyip bırak");
    }

    private void Basildi(object s, MouseButtonEventArgs e) => _basilan = e.GetPosition(this);

    private void Oynadi(object s, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed) { _basilan = null; return; }
        if (_basilan is not { } b || (e.GetPosition(this) - b).Length < 8) return;
        _basilan = null;
        var oge = (Oge)((FrameworkElement)s).DataContext;
        if (!Var(oge)) return;
        ((UIElement)s).ReleaseMouseCapture();
        // Yalnızca kopyalama: raftan sürüklemek asıl dosyayı yerinden oynatmaz.
        DragDrop.DoDragDrop(this, new DataObject(DataFormats.FileDrop, new[] { oge.Yol }), DragDropEffects.Copy);
    }

    private bool Var(Oge o)
    {
        if (File.Exists(o.Yol) || Directory.Exists(o.Yol)) return true;
        Durum.Text = Dil.B($"{o.Ad} artık yerinde değil");
        return false;
    }

    private void Calistir(Oge o, ProcessStartInfo i)
    {
        if (!Var(o)) return;
        try { Process.Start(i)?.Dispose(); }
        catch (Win32Exception) { Durum.Text = Dil.B($"{o.Ad} açılamadı"); }
    }

    private void AcTikla(object s, RoutedEventArgs e)
    {
        var o = (Oge)((FrameworkElement)s).DataContext;
        Calistir(o, new ProcessStartInfo(o.Yol) { UseShellExecute = true });
    }

    private void KlasorTikla(object s, RoutedEventArgs e)
    {
        var o = (Oge)((FrameworkElement)s).DataContext;
        Calistir(o, new ProcessStartInfo("explorer.exe", $"/select,\"{o.Yol}\""));
    }

    private void CikarTikla(object s, RoutedEventArgs e) => _raf.Cikar(((Oge)((FrameworkElement)s).DataContext).Yol);
    private void TelefonaTikla(object s, RoutedEventArgs e) => _baglam.TelefonaYolla?.Invoke(_raf.Yollar);
    private void OgeTelefonaTikla(object s, RoutedEventArgs e) => _baglam.TelefonaYolla?.Invoke([((Oge)((FrameworkElement)s).DataContext).Yol]);
    private void BosaltTikla(object s, RoutedEventArgs e) => _raf.Bosalt();
}
