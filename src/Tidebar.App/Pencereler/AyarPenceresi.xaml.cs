using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using Tidebar.Native;

namespace Tidebar.App.Pencereler;

public partial class AyarPenceresi : Window
{
    public AyarPenceresi(AyarModeli model)
    {
        InitializeComponent();
        DataContext = model;
        Closed += (_, _) => model.Dispose();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        Pencere.KoyuBaslik(new WindowInteropHelper(this).Handle);
    }

    /// <summary>Gizli geliştirici ekranı: sürüm yazısına beş kez tıklamak.</summary>
    private void Surum_Tiklandi(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 5) KareEkrani.AcKapat();
    }

    private void Kapat_Click(object sender, RoutedEventArgs e) => Application.Current.Shutdown();
}
