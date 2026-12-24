using System.Runtime.InteropServices;

namespace Tidebar.Native;

public enum EkranKenari { Sol = 0, Sag = 2, Alt = 3 }

/// <summary>
/// Ekranın kenarında bir şerit ayırır; büyütülen pencereler onun önünde biter. Windows'un uygulama çubukları için
/// belgelediği yol kullanılır: pencere kapanınca veya süreç çökünce Windows yeri kendiliğinden geri verir.
/// </summary>
public sealed partial class AyrilanYer(nint pencere, Ekran ekran) : IDisposable
{
    /// <summary>Kayıtlı pencereye uygulama çubuğu haberlerinin geldiği ileti.</summary>
    public const int Ileti = 0x8000 + 311;
    private const int YerDegisti = 1;

    private static readonly Dictionary<nint, (EkranKenari Kenar, Dikdortgen Yer)> Yerler = [];
    private (EkranKenari Kenar, int Kalinlik)? _istek;
    private bool _kayitli;

    /// <summary>Tidebar'ın kendi ayırdığı şerit çalışma alanına geri eklenir; dock ve paneller kendi şeridinden kaçmaz.</summary>
    internal static Dikdortgen Geri(nint ekran, Dikdortgen c)
    {
        lock (Yerler)
        {
            if (!Yerler.TryGetValue(ekran, out var a)) return c;
            return a.Kenar switch
            {
                EkranKenari.Sol when c.Sol == a.Yer.Sag => c with { Sol = a.Yer.Sol },
                EkranKenari.Sag when c.Sag == a.Yer.Sol => c with { Sag = a.Yer.Sag },
                EkranKenari.Alt when c.Alt == a.Yer.Ust => c with { Alt = a.Yer.Alt },
                _ => c,
            };
        }
    }

    /// <param name="kalinlik">Fiziksel piksel. 0 yeri geri verir.</param>
    public void Ayir(EkranKenari kenar, int kalinlik)
    {
        if (kalinlik <= 0) { Birak(); return; }
        if (_kayitli && _istek == (kenar, kalinlik)) return;
        _istek = (kenar, kalinlik);
        if (!_kayitli)
        {
            var yeni = Veri();
            yeni.uCallbackMessage = Ileti;
            _kayitli = SHAppBarMessage(ABM_NEW, ref yeni) != 0;
        }
        if (_kayitli) Yerlestir();
    }

    /// <summary>Başka bir çubuk yer değiştirdiyse şerit yeniden hesaplanır.</summary>
    public void Haber(nint ne)
    {
        if (_kayitli && ne == YerDegisti) Yerlestir();
    }

    /// <summary>Explorer yeniden başlayınca kayıtlar silinir.</summary>
    public void YenidenKaydet()
    {
        if (_istek is not var (kenar, kalinlik)) return;
        Birak();
        Ayir(kenar, kalinlik);
    }

    public void Dispose() => Birak();

    private void Birak()
    {
        _istek = null;
        if (!_kayitli) return;
        _kayitli = false;
        var v = Veri();
        SHAppBarMessage(ABM_REMOVE, ref v);
        lock (Yerler) Yerler.Remove(ekran.Tutamac);
    }

    private void Yerlestir()
    {
        var (kenar, k) = _istek!.Value;
        var v = Veri();
        v.uEdge = (uint)kenar;
        v.rc = Kes(ekran.Alan);
        SHAppBarMessage(ABM_QUERYPOS, ref v);
        v.rc = Kes(v.rc);
        lock (Yerler)
        {
            if (Yerler.TryGetValue(ekran.Tutamac, out var eski) && eski == (kenar, v.rc)) return;
            Yerler[ekran.Tutamac] = (kenar, v.rc);
        }
        SHAppBarMessage(ABM_SETPOS, ref v);

        Dikdortgen Kes(Dikdortgen r) => kenar switch
        {
            EkranKenari.Sol => r with { Sag = r.Sol + k },
            EkranKenari.Sag => r with { Sol = r.Sag - k },
            _ => r with { Ust = r.Alt - k },
        };
    }

    private APPBARDATA Veri() => new() { cbSize = Marshal.SizeOf<APPBARDATA>(), hWnd = pencere };

    private const uint ABM_NEW = 0, ABM_REMOVE = 1, ABM_QUERYPOS = 2, ABM_SETPOS = 3;

    [StructLayout(LayoutKind.Sequential)]
    private struct APPBARDATA
    {
        public int cbSize;
        public nint hWnd;
        public uint uCallbackMessage, uEdge;
        public Dikdortgen rc;
        public nint lParam;
    }

    [LibraryImport("shell32.dll")] private static partial nint SHAppBarMessage(uint ileti, ref APPBARDATA veri);
}
