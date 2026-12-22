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

    private AyarModeli Model => (AyarModeli)DataContext;

    private void KodUret_Click(object sender, RoutedEventArgs e) => Model.KodUret();

    private void EslesmeleriKaldir_Click(object sender, RoutedEventArgs e) => Model.EslesmeleriKaldir();

    private async void Kontrol_Click(object sender, RoutedEventArgs e) => await Model.GuncellemeKontrol();

    private void Kur_Click(object sender, RoutedEventArgs e) => Model.GuncellemeKur();

    private void Atla_Click(object sender, RoutedEventArgs e) => Model.GuncellemeAtla();

    private void Notlar_Click(object sender, RoutedEventArgs e) =>
        new NotlarPenceresi("Sürüm geçmişi", NotlarPenceresi.Notlar) { Owner = this }.ShowDialog();

    private void GecmiseDon_Click(object sender, RoutedEventArgs e)
    {
        if (Model.SeciliGecmis is not null && !Model.GecmiseDon())
            MessageBox.Show(this, "Bu kayıt okunamadı, ayarların değişmedi.", "Tidebar", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private void Kapat_Click(object sender, RoutedEventArgs e) => Application.Current.Shutdown();

    private void IkonKlasoru(object s, RoutedEventArgs e)
    {
        var k = Tidebar.Core.Yollar.Varsayilan.IkonPaketleri;
        System.IO.Directory.CreateDirectory(k);
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe") { ArgumentList = { k } })?.Dispose();
    }
}
