using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using QRCoder;

namespace Tidebar.App.Sekmeler;

/// <summary>Yazılan metni QR koda çevirir. İşlem bilgisayarda yapılır, internete bir şey gitmez.</summary>
internal sealed partial class QrIcerik : UserControl
{
    private BitmapSource? _kod;

    /// <summary>Sekme açılınca kutuya yazılacak metin, örneğin açık web sayfası.</summary>
    internal static string? Bekleyen { get; set; }

    public QrIcerik()
    {
        InitializeComponent();
        IsVisibleChanged += (_, _) => { if (IsVisible && Bekleyen is { } b) { Bekleyen = null; Yazi.Text = b; } };
        Yenile();
    }

    private void Yenile()
    {
        var metin = Yazi.Text.Trim();
        _kod = metin.Length == 0 ? null : Ciz(metin);
        Resim.Source = _kod;
        Kopyala.IsEnabled = _kod is not null;
        Durum.Text = Dil.C("Metin veya bağlantı yaz");
    }

    internal static BitmapSource Ciz(string metin)
    {
        const int kare = 8;
        using var veri = QRCodeGenerator.GenerateQrCode(metin, QRCodeGenerator.ECCLevel.M);
        // Kütüphanenin matrisi, okuyucuların istediği boş kenarı da içerir.
        var m = veri.ModuleMatrix;
        var boy = m.Count * kare;
        var piksel = new byte[boy * boy];
        for (var y = 0; y < boy; y++)
            for (var x = 0; x < boy; x++)
                piksel[y * boy + x] = m[y / kare][x / kare] ? (byte)0 : (byte)255;
        var b = BitmapSource.Create(boy, boy, 96, 96, PixelFormats.Gray8, null, piksel, boy);
        b.Freeze();
        return b;
    }

    private void YaziDegisti(object s, TextChangedEventArgs e) => Yenile();

    private void KopyalaTikla(object s, RoutedEventArgs e)
    {
        if (_kod is not null) Durum.Text = Pano.Yaz(_kod) ? Dil.C("Resim kopyalandı") : Dil.C("Pano meşgul, yeniden dene");
    }
}
