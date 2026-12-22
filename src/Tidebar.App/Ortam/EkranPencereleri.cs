using System.Windows;
using Microsoft.Win32;
using Tidebar.Native;

namespace Tidebar.App.Ortam;

/// <summary>Seçilen her ekran için bir pencere açar. Ekran takılıp çıkarılınca veya ölçek değişince yeniden kurar.</summary>
public sealed class EkranPencereleri<T>(Baglam baglam, Func<Ekran, T> olustur) : IDisposable where T : KatmanPenceresi
{
    private readonly List<T> _pencereler = [];
    private bool _tumEkranlar;
    private IReadOnlyList<Ekran> _ekranlar = [];

    public IReadOnlyList<T> Pencereler => _pencereler;

    public void Baslat()
    {
        SystemEvents.DisplaySettingsChanged += EkranDegisti;
        baglam.Ayarlar.Degisti += AyarDegisti;
        baglam.Izleyici.Degisti += TamEkranUygula;
        baglam.Izleyici.Tiklandi += EkranlariDenetle;
        Kur();
    }

    public void Dispose()
    {
        SystemEvents.DisplaySettingsChanged -= EkranDegisti;
        baglam.Ayarlar.Degisti -= AyarDegisti;
        baglam.Izleyici.Degisti -= TamEkranUygula;
        baglam.Izleyici.Tiklandi -= EkranlariDenetle;
        Kapat();
    }

    private void EkranDegisti(object? s, EventArgs e) => Application.Current?.Dispatcher.InvokeAsync(Kur);

    /// <summary>Görev çubuğunun gizlenmesi veya ölçek değişimi her zaman olay göndermez.</summary>
    private void EkranlariDenetle()
    {
        if (!_ekranlar.SequenceEqual(Ekran.Hepsi())) Kur();
    }

    private void AyarDegisti()
    {
        if (_tumEkranlar != baglam.Ayarlar.Simdiki.TumEkranlar) Kur();
    }

    /// <summary>Pencereleri kapatıp yeniden açar.</summary>
    public void Kur()
    {
        Kapat();
        _tumEkranlar = baglam.Ayarlar.Simdiki.TumEkranlar;
        _ekranlar = Ekran.Hepsi();
        foreach (var e in _ekranlar.Where(e => e.Ana || _tumEkranlar))
        {
            var p = olustur(e);
            _pencereler.Add(p);
            p.Show();
        }
        TamEkranUygula();
    }

    private void Kapat()
    {
        foreach (var p in _pencereler) p.Close();
        _pencereler.Clear();
    }

    private void TamEkranUygula()
    {
        foreach (var p in _pencereler) p.Gizli = p.Ekran.Tutamac == baglam.Izleyici.TamEkran;
    }
}
