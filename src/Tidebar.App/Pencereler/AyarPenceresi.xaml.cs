using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Tidebar.Core;
using Tidebar.Native;

namespace Tidebar.App.Pencereler;

public partial class AyarPenceresi : Window
{
    public AyarPenceresi(AyarModeli model)
    {
        InitializeComponent();
        DataContext = model;
        Gorsel.BaslikCubugu.Bagla(this);
        Closed += (_, _) => model.Dispose();
        Galeri.Bagla(model.Baglam);
        Bolumler.ItemsSource = _bolumler;
        TumuGoster(false);
        foreach (var b in Govde.Children.OfType<StackPanel>()) if (Moduller(b) is { } l) l.ItemsSource = model.Grup((string)b.Tag);
        Bolumler.SelectedIndex = 0;
        (Width, Height) = (Math.Min(Width, SystemParameters.WorkArea.Width - 40), Math.Min(Height, SystemParameters.WorkArea.Height - 20));
        Kaydirma.SizeChanged += (_, e) => Govde.Width = Math.Min(AyarSayfasi.EnGenis, Math.Max(0, e.NewSize.Width - 22));
        Closed += (_, _) => SayfayiBirak();
        Deactivated += (_, _) => (Sayfa.Content as AyarSayfasi)?.OdakGitti();
        PreviewKeyDown += (_, e) =>
        {
            (Sayfa.Content as AyarSayfasi)?.Tus(e);
            if (e.Handled) return;
            if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control) { Arama.Focus(); Arama.SelectAll(); e.Handled = true; }
            else if (e.Key == Key.Escape && Arama.Text.Length > 0) { Arama.Clear(); e.Handled = true; }
        };
    }

    public sealed record Bolum(string Kimlik, string Simge, string Ad)
    {
        /// <summary>Kendi düzeni olan sayfa. Yoksa bölüm bu pencerenin kartlarından oluşur.</summary>
        internal Func<Ortam.Baglam, AyarSayfasi>? Kur { get; init; }
    }
    /// <summary>Pencere bu kısa sayfayla açılır. Kartları öbür bölümlerdekilerin aynısıdır.</summary>
    private const string Kisa = "kisa";
    private bool _tumu;
    private static readonly Bolum[] _bolumler =
    [
        new(Kisa, "\uE734", Dil.C("Sık kullanılanlar")), new("genel", "\uE713", Dil.C("Genel")), new("yerlesim", "\uE70F", Dil.C("Yerleşim")) { Kur = b => new YerlesimSayfasi(b) }, new("gorunum", "\uE790", Dil.C("Görünüm")),
        new("ada", "\uEB42", Dil.C("Dinamik ada")), new("dock", "\uE7F4", "Dock"), new("panel", "\uE8A0", Dil.C("Yan paneller")), new("baslat", "\uE721", Dil.C("Başlat ve arama")),
        new("pencere", "\uE78A", Dil.C("Pencereler")), new("ekran", "\uE72E", Dil.C("Ekran ve gizlilik")), new("eglence", "\uE7FC", Dil.C("Sesler ve eğlence")),
        new("kisayol", "\uE765", Dil.C("Kısayol tuşları")) { Kur = b => new KisayolSayfasi(b) }, new("saglik", "\uE95E", Dil.C("Sağlık")) { Kur = b => new SaglikSayfasi(b) },
        new("guncelleme", "\uE896", Dil.C("Güncelleme")), new("gelismis", "\uE943", Dil.C("Gelişmiş")),
    ];

    private static ItemsControl? Moduller(StackPanel bolum) => bolum.Children.OfType<ItemsControl>().FirstOrDefault(i => i.Tag is "moduller");

    public void BolumAc(string kimlik)
    {
        var b = _bolumler.First(b => b.Kimlik == kimlik);
        if (!Bolumler.Items.Contains(b)) TumuGoster(true);
        Bolumler.SelectedItem = b;
    }

    private void Tumu_Click(object s, RoutedEventArgs e) => TumuGoster(!_tumu);

    private void TumuGoster(bool tumu)
    {
        _tumu = tumu;
        Bolumler.Items.Filter = tumu ? null : o => o is Bolum { Kimlik: Kisa or "yerlesim" };
        Tumu.Content = tumu ? Dil.C("Daha az göster") : Dil.C("Tüm ayarlar");
        // Seçili bölüm süzülüp gittiyse kısa sayfaya dönülür.
        if (Bolumler.SelectedItem is null) Bolumler.SelectedIndex = 0;
    }

    private void BolumSecildi(object s, SelectionChangedEventArgs e)
    {
        if (Bolumler.SelectedItem is not Bolum b) return;
        if (Arama.Text.Length > 0) { Arama.Clear(); return; } // Temizlenince seçili bölüm gösterilir.
        BolumuGoster(b);
    }

    private void SayfayiBirak()
    {
        (Sayfa.Content as AyarSayfasi)?.Birak();
        Sayfa.Content = null;
    }

    private void BolumuGoster(Bolum b)
    {
        SayfayiBirak();
        BulunanSayfalar.Children.Clear();
        (Sayfa.Visibility, Kaydirma.Visibility) = b.Kur is null ? (Visibility.Collapsed, Visibility.Visible) : (Visibility.Visible, Visibility.Collapsed);
        if (b.Kur is { } kur) { Sayfa.Content = kur(Model.Baglam); return; }
        // Yazı tipi listesi yavaş okunur; yalnızca bu bölüm açılınca kurulur.
        if (b.Kimlik == "gorunum") HazirGorunumler.Content ??= new GorunumSayfasi(Model.Baglam);
        foreach (var p in Govde.Children.OfType<StackPanel>().Where(p => p != Bulunamadi))
        {
            p.Visibility = (string)p.Tag == b.Kimlik ? Visibility.Visible : Visibility.Collapsed;
            if (p.Visibility == Visibility.Visible) { Kaydirma.ScrollToTop(); Gorsel.Hareket.SiraylaGetir(p); }
        }
        Bulunamadi.Visibility = Visibility.Collapsed;
    }

    private void AramayiTemizle(object? s, EventArgs e) => Arama.Clear();

    /// <summary>Bütün bölümlerdeki kartlara ve modüllere birlikte bakar.</summary>
    private void Ara(object s, TextChangedEventArgs e)
    {
        AramaIpucu.Visibility = Arama.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        var a = Arama.Text.Trim();
        SayfayiBirak();
        (Sayfa.Visibility, Kaydirma.Visibility) = (Visibility.Collapsed, Visibility.Visible);
        BulunanSayfalar.Children.Clear();
        if (a.Length > 0)
            foreach (var b in _bolumler.Where(b => b.Kimlik != Kisa && AyarArama.Uyar(a, b.Ad)))
                BulunanSayfalar.Children.Add(Yan.Arayuz.Dugme(b.Ad, () => { Bolumler.SelectedItem = null; BolumAc(b.Kimlik); }));
        var sonuc = BulunanSayfalar.Children.Count;
        foreach (var p in Govde.Children.OfType<StackPanel>().Where(p => p != Bulunamadi))
        {
            // Kısa sayfadakiler kendi bölümlerinde de bulunur, iki kez çıkmasın.
            if (a.Length > 0 && (string)p.Tag == Kisa) { p.Visibility = Visibility.Collapsed; continue; }
            var bulunan = 0;
            foreach (FrameworkElement k in p.Children)
            {
                if (k is ItemsControl { Tag: "moduller" } l)
                {
                    var hepsi = Model.Grup((string)p.Tag);
                    var uyan = a.Length == 0 ? hepsi : [.. hepsi.Where(m => AyarArama.Uyar(a, m.Ad, m.Aciklama))];
                    if (l.ItemsSource is not IReadOnlyList<ModulSatiri> eski || !eski.SequenceEqual(uyan)) l.ItemsSource = uyan;
                    bulunan += a.Length == 0 ? 0 : uyan.Count;
                }
                else if (k is TextBlock) continue;
                else
                {
                    var uyar = a.Length == 0 || AyarArama.Uyar(a, [.. Metinler(k)]);
                    k.Visibility = uyar ? Visibility.Visible : Visibility.Collapsed;
                    if (uyar) bulunan++;
                }
            }
            p.Visibility = a.Length > 0 && bulunan > 0 ? Visibility.Visible : Visibility.Collapsed;
            sonuc += bulunan;
        }
        if (a.Length == 0) { if (Bolumler.SelectedItem is Bolum b) BolumuGoster(b); return; }
        Bulunamadi.Metin = Dil.B($"\"{a}\" için bir ayar yok");
        Bulunamadi.Visibility = sonuc == 0 ? Visibility.Visible : Visibility.Collapsed;
        Kaydirma.ScrollToTop();
    }

    private static IEnumerable<string> Metinler(DependencyObject kok)
    {
        if (kok is TextBlock t) yield return t.Text;
        if (kok is ContentControl { Content: string m }) yield return m;
        if (System.Windows.Automation.AutomationProperties.GetName(kok) is { Length: > 0 } ad) yield return ad;
        foreach (var c in LogicalTreeHelper.GetChildren(kok).OfType<DependencyObject>()) foreach (var x in Metinler(c)) yield return x;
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
        new NotlarPenceresi(Dil.C("Sürüm geçmişi"), NotlarPenceresi.Notlar) { Owner = this }.ShowDialog();

    private void GecmiseDon_Click(object sender, RoutedEventArgs e)
    {
        if (Model.SeciliGecmis is not null && !Model.GecmiseDon())
            MessageBox.Show(this, Dil.C("Bu kayıt okunamadı, ayarların değişmedi."), "Tidebar", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private void Sozler_Click(object s, RoutedEventArgs e)
    {
        var k = Tidebar.Core.Yollar.Varsayilan.SarkiSozleri;
        System.IO.Directory.CreateDirectory(k);
        DockAlani.DockEkleri.Ac(k);
    }

    private void IzgaraCiz_Click(object s, RoutedEventArgs e) => Yan.AracPenceresi.Goster(() => new Masaustu.IzgaraCizPenceresi(Model.Baglam));
    private void Studyo_Click(object s, RoutedEventArgs e) => Gorsel.TemaStudyosu.Goster(Model.Baglam);

    private void PanikSec_Click(object s, RoutedEventArgs e)
    {
        var d = new Microsoft.Win32.OpenFileDialog { Title = Dil.C("Panik tuşunun açacağı dosya") };
        if (d.ShowDialog(this) == true) Model.PanikDosyasi = d.FileName;
    }

    private void Yedekle_Click(object s, RoutedEventArgs e)
    {
        var d = new Microsoft.Win32.SaveFileDialog { FileName = Dil.B($"Tidebar yedeği {DateTime.Now:yyyy-MM-dd}.tidebar"), Filter = Dil.C("Tidebar yedeği|*.tidebar") };
        if (d.ShowDialog(this) != true) return;
        try { Tidebar.Core.Yedek.Al(Model.Baglam.Ayarlar, Model.Baglam.Yan, d.FileName); }
        catch (Exception h) when (h is System.IO.IOException or UnauthorizedAccessException) { MessageBox.Show(this, Dil.C("Yedek yazılamadı."), "Tidebar"); }
    }

    private void YedekKur_Click(object s, RoutedEventArgs e)
    {
        var d = new Microsoft.Win32.OpenFileDialog { Filter = Dil.C("Tidebar yedeği|*.tidebar") };
        if (d.ShowDialog(this) != true) return;
        if (MessageBox.Show(this, Dil.C("Ayarların ve yan panellerdeki kayıtların bu yedekle değişsin mi? Şimdiki ayarların Ayar geçmişinde kalır, yan panel kayıtları geri alınamaz."), "Tidebar", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        var tamam = Tidebar.Core.Yedek.Kur(Model.Baglam.Ayarlar, Model.Baglam.Yan, d.FileName);
        Model.Baglam.Moduller?.Uygula();
        MessageBox.Show(this, tamam ? Dil.C("Yedek kuruldu. Yapışkan notlar için Tidebar'ı kapatıp aç.") : Dil.C("Bu dosya geçerli bir Tidebar yedeği değil, hiçbir şey değişmedi."), "Tidebar");
    }

    private void Kapat_Click(object sender, RoutedEventArgs e) => Application.Current.Shutdown();

    private void IkonKlasoru(object s, RoutedEventArgs e)
    {
        var k = Tidebar.Core.Yollar.Varsayilan.IkonPaketleri;
        System.IO.Directory.CreateDirectory(k);
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe") { ArgumentList = { k } })?.Dispose();
    }
}
