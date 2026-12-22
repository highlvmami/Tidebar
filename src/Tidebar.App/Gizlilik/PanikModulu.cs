using System.Windows;
using System.Windows.Interop;
using Tidebar.App.DockAlani;
using Tidebar.App.Masaustu;
using Tidebar.App.Ortam;
using Tidebar.Core.Modul;
using Tidebar.Native;

namespace Tidebar.App.Gizlilik;

/// <summary>Windows+Alt+X: pencereleri küçültür, sesi kapatır, notları gizler ve seçilen dosyayı açar. İkinci basış geri getirir.</summary>
internal sealed class PanikModulu(Baglam baglam) : IModul
{
    private const int KisayolKimligi = 0x7B03;
    private KisayolTusu? _kisayol;
    private List<nint>? _kucultulen;
    private bool _sesAcikti;
    private Func<IEnumerable<Komut.Komut>>? _komutlar;

    public void Baslat()
    {
        _kisayol = KisayolTusu.WinAlt(KisayolKimligi, 'X');
        if (_kisayol is null) baglam.AdadaGoster("Windows+Alt+X başka bir uygulamada, panik tuşu alınamadı");
        ComponentDispatcher.ThreadFilterMessage += Geldi;
        baglam.KomutKaynaklari.Add(_komutlar = () => [new("panik", _kucultulen is null ? "Panik: her şeyi gizle" : "Panikten çık", "\uE7BA", Cevir)]);
    }

    public void Durdur()
    {
        ComponentDispatcher.ThreadFilterMessage -= Geldi;
        _kisayol?.Dispose();
        baglam.KomutKaynaklari.Remove(_komutlar!);
        if (_kucultulen is not null) Cevir();
    }

    private void Geldi(ref MSG i, ref bool islendi)
    {
        if (i.message != KisayolTusu.Ileti || i.wParam != KisayolKimligi) return;
        islendi = true;
        Cevir();
    }

    private void Cevir()
    {
        if (_kucultulen is { } l)
        {
            _kucultulen = null;
            // En üstteki pencere en son döner ve yine üstte kalır.
            foreach (var p in Enumerable.Reverse(l)) if (PencereDuzeni.Al(p) is { Kucuk: true }) PencereDuzeni.GeriYukle(p);
            if (_sesAcikti) Ses.SessizYaz(false);
            baglam.BayrakYaz("gizle", false);
            return;
        }
        _kucultulen = [.. IzgaraModulu.Pencereler(baglam).Select(p => p.Tutamac).Where(p => PencereDuzeni.Al(p) is { Kucuk: false })];
        baglam.BayrakYaz("gizle", true);
        foreach (var p in _kucultulen) AcikPencereler.Kucult(p);
        _sesAcikti = Ses.Oku() is { Sessiz: false };
        if (_sesAcikti) Ses.SessizYaz(true);
        if (baglam.Ayarlar.Simdiki.PanikDosyasi is { Length: > 0 } d) DockEkleri.Ac(d);
    }
}

/// <summary>Tidebar'ın pencerelerini ekran görüntüsü, kayıt ve paylaşımdan Windows'un kendi ayarıyla çıkarır.</summary>
internal sealed class GorunmezModulu : IModul
{
    private static bool s_acik;
    private static bool s_kuruldu;

    public void Baslat()
    {
        s_acik = true;
        if (!s_kuruldu)
        {
            s_kuruldu = true;
            EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent, new RoutedEventHandler((_, _) => { if (s_acik) Native.Masaustu.YakalamadanGizle(true); }));
        }
        Native.Masaustu.YakalamadanGizle(true);
    }

    public void Durdur()
    {
        s_acik = false;
        Native.Masaustu.YakalamadanGizle(false);
    }
}
