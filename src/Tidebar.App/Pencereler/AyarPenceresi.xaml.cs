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

    private void Studyo_Click(object s, RoutedEventArgs e) => Gorsel.TemaStudyosu.Goster(Model.Baglam);

    private void PanikSec_Click(object s, RoutedEventArgs e)
    {
        var d = new Microsoft.Win32.OpenFileDialog { Title = "Panik tuşunun açacağı dosya" };
        if (d.ShowDialog(this) == true) Model.PanikDosyasi = d.FileName;
    }

    private void Yedekle_Click(object s, RoutedEventArgs e)
    {
        var d = new Microsoft.Win32.SaveFileDialog { FileName = $"Tidebar yedeği {DateTime.Now:yyyy-MM-dd}.tidebar", Filter = "Tidebar yedeği|*.tidebar" };
        if (d.ShowDialog(this) != true) return;
        try { Tidebar.Core.Yedek.Al(Model.Baglam.Ayarlar, Model.Baglam.Yan, d.FileName); }
        catch (Exception h) when (h is System.IO.IOException or UnauthorizedAccessException) { MessageBox.Show(this, "Yedek yazılamadı.", "Tidebar"); }
    }

    private void YedekKur_Click(object s, RoutedEventArgs e)
    {
        var d = new Microsoft.Win32.OpenFileDialog { Filter = "Tidebar yedeği|*.tidebar" };
        if (d.ShowDialog(this) != true) return;
        if (MessageBox.Show(this, "Ayarların ve yan panellerdeki kayıtların bu yedekle değişsin mi? Şimdiki ayarların Ayar geçmişinde kalır, yan panel kayıtları geri alınamaz.", "Tidebar", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        var tamam = Tidebar.Core.Yedek.Kur(Model.Baglam.Ayarlar, Model.Baglam.Yan, d.FileName);
        Model.Baglam.Moduller?.Uygula();
        MessageBox.Show(this, tamam ? "Yedek kuruldu. Yapışkan notlar için Tidebar'ı kapatıp aç." : "Bu dosya geçerli bir Tidebar yedeği değil, hiçbir şey değişmedi.", "Tidebar");
    }

    private void Kapat_Click(object sender, RoutedEventArgs e) => Application.Current.Shutdown();

    private void IkonKlasoru(object s, RoutedEventArgs e)
    {
        var k = Tidebar.Core.Yollar.Varsayilan.IkonPaketleri;
        System.IO.Directory.CreateDirectory(k);
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe") { ArgumentList = { k } })?.Dispose();
    }
}
