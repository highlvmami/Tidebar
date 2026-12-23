using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Tidebar.Native;

namespace Tidebar.App.BaslatMenusu;

/// <summary>Listedeki uygulama. İkonu ancak ekrana gelince istenir.</summary>
internal sealed class Uygulama(string ad, string yol, UygulamaDeposu depo) : INotifyPropertyChanged
{
    private ImageSource? _ikon;
    private bool _istendi;

    public string Ad { get; } = ad;
    public string Yol { get; } = yol;
    public string BasHarf => Ad.Length > 0 ? Ad[..1].ToUpper() : "?";
    public bool BaslikMi => false;
    public bool GrupMu => false;

    public ImageSource? Ikon
    {
        get
        {
            if (!_istendi) { _istendi = true; depo.IkonIste(this); }
            return _ikon;
        }
        set
        {
            _ikon = value;
            PropertyChanged?.Invoke(this, new(nameof(Ikon)));
            PropertyChanged?.Invoke(this, new(nameof(IkonYok)));
        }
    }

    public bool IkonYok => _ikon is null;

    public event PropertyChangedEventHandler? PropertyChanged;
}

/// <summary>Uygulama listesini ve ikonları arka planda okur, böylece menü beklemeden açılır.</summary>
internal sealed class UygulamaDeposu : IDisposable
{
    // Daha büyüğü istenince Windows küçük ikonların çevresine çerçeve çiziyor.
    private const int IkonBoyutu = 48;
    private static readonly TimeSpan YenilemeAraligi = TimeSpan.FromMinutes(1);
    private readonly Dispatcher _arayuz = Dispatcher.CurrentDispatcher;
    private readonly BlockingCollection<Action> _isler = [];
    private long _sonOkuma;

    public UygulamaDeposu()
    {
        // Kabuk nesneleri tek iş parçacıklı daire (STA) ister.
        var isci = new Thread(() => { foreach (var i in _isler.GetConsumingEnumerable()) i(); }) { IsBackground = true, Name = Dil.C("Başlat menüsü") };
        isci.SetApartmentState(ApartmentState.STA);
        isci.Start();
        Oku();
    }

    public IReadOnlyList<Uygulama> Uygulamalar { get; private set; } = [];

    public event Action? Degisti;

    public void Dispose() => _isler.CompleteAdding();

    /// <summary>Liste eskidiyse yeniden okur. Okuma işlemciyi yorduğu için her açılışta yapılmaz.</summary>
    public void Yenile()
    {
        if (Stopwatch.GetElapsedTime(_sonOkuma) > YenilemeAraligi) Oku();
    }

    private void Oku()
    {
        _sonOkuma = Stopwatch.GetTimestamp();
        Ekle(ListeyiOku);
    }

    private void ListeyiOku()
    {
        var yeni = Kabuk.Uygulamalar().OrderBy(u => u.Ad, StringComparer.CurrentCultureIgnoreCase).ToList();
        _arayuz.InvokeAsync(() =>
        {
            if (yeni.Select(u => (u.Ad, u.Yol)).SequenceEqual(Uygulamalar.Select(u => (u.Ad, u.Yol)))) return;
            var eski = Uygulamalar.ToLookup(u => (u.Ad, u.Yol));
            Uygulamalar = [.. yeni.Select(u => eski[(u.Ad, u.Yol)].FirstOrDefault() ?? new Uygulama(u.Ad, u.Yol, this))];
            Degisti?.Invoke();
        });
    }

    public void IkonIste(Uygulama u) => Ekle(() =>
    {
        var bmp = Kabuk.Ikon(u.Yol, IkonBoyutu);
        if (bmp == 0) return;
        try
        {
            var kaynak = Imaging.CreateBitmapSourceFromHBitmap(bmp, 0, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            kaynak.Freeze();
            _arayuz.InvokeAsync(() => u.Ikon = kaynak);
        }
        finally { Kabuk.DeleteObject(bmp); }
    });

    /// <summary>Kabuk isteyen işi ikon işçisinde çalıştırır.</summary>
    public void Iste(Action i) => Ekle(i);

    /// <returns>Açılamadıysa false.</returns>
    public static bool Ac(string dosya, string arguman = "")
    {
        try
        {
            Process.Start(new ProcessStartInfo(dosya, arguman) { UseShellExecute = true })?.Dispose();
            return true;
        }
        catch (Exception h) when (h is Win32Exception or FileNotFoundException) { return false; }
    }

    private void Ekle(Action i)
    {
        if (_isler.IsAddingCompleted) return;
        _isler.Add(() =>
        {
            // Bozuk bir kısayol bütün listeyi veya uygulamayı düşürmesin.
            try { i(); }
            catch (Exception h) { Debug.WriteLine(h); }
        });
    }
}
