using System.IO;
using System.Windows;
using System.Windows.Controls;
using Tidebar.Core;
using Tidebar.Native;

namespace Tidebar.App.Sekmeler;

internal sealed partial class UsbIcerik : UserControl
{
    private sealed record Surucu(char Harf, string Ad, double Dolu, string Yazi);

    public UsbIcerik()
    {
        InitializeComponent();
        IsVisibleChanged += (_, _) => { if (IsVisible) { Durum.Text = ""; Yenile(); } };
    }

    private void Yenile()
    {
        var liste = new List<Surucu>();
        foreach (var d in UsbSurucu.Liste())
        {
            try
            {
                var ad = string.IsNullOrEmpty(d.VolumeLabel) ? Dil.C("USB sürücü") : d.VolumeLabel;
                liste.Add(new Surucu(d.Name[0], $"{ad} ({d.Name[..2]})", 1 - (double)d.TotalFreeSpace / d.TotalSize, Dil.B($"{Indirme.Boyut(d.TotalFreeSpace)} boş, toplam {Indirme.Boyut(d.TotalSize)}")));
            }
            catch (IOException) { } // Tam okurken çıkarıldı.
        }
        Liste.ItemsSource = liste;
    }

    private async void CikarTikla(object s, RoutedEventArgs e)
    {
        var surucu = (Surucu)((FrameworkElement)s).DataContext;
        IsEnabled = false;
        Durum.Text = Dil.C("Çıkarılıyor...");
        try { Durum.Text = await Task.Run(() => UsbSurucu.Cikar(surucu.Harf)) ?? Dil.B($"{surucu.Ad} çıkarıldı, sökebilirsin"); }
        finally { IsEnabled = true; }
        Yenile();
    }
}
