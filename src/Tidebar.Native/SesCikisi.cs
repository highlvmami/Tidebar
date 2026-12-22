using System.Runtime.InteropServices;

namespace Tidebar.Native;

/// <summary>Bellekteki 16 bit stereo WAV'ı çalar. Her nesne ayrı akıştır, birbirini kesmez.</summary>
public sealed unsafe partial class SesCikisi : IDisposable
{
    private const int Baslik = 44;
    private readonly nint _aygit;
    private readonly byte* _veri;
    private readonly WAVEHDR* _hdr;
    private bool _kapali;

    private SesCikisi(nint aygit, byte[] wav, bool dongu)
    {
        _aygit = aygit;
        _veri = (byte*)NativeMemory.Alloc((nuint)(wav.Length - Baslik));
        wav.AsSpan(Baslik).CopyTo(new Span<byte>(_veri, wav.Length - Baslik));
        _hdr = (WAVEHDR*)NativeMemory.AllocZeroed((nuint)sizeof(WAVEHDR));
        _hdr->Veri = _veri;
        _hdr->Boy = (uint)(wav.Length - Baslik);
        waveOutPrepareHeader(aygit, _hdr, (uint)sizeof(WAVEHDR));
        if (dongu) (_hdr->Bayrak, _hdr->Tekrar) = (_hdr->Bayrak | 4 | 8, uint.MaxValue);
        waveOutWrite(aygit, _hdr, (uint)sizeof(WAVEHDR));
    }

    /// <returns>Ses çıkışı yoksa null.</returns>
    public static SesCikisi? Cal(byte[] wav, bool dongu = false)
    {
        var f = new WAVEFORMATEX { Tur = 1, Kanal = 2, Hz = 44100, Bayt = 44100 * 4, Blok = 4, Bit = 16 };
        return waveOutOpen(out var a, uint.MaxValue, ref f, 0, 0, 0) == 0 ? new SesCikisi(a, wav, dongu) : null;
    }

    public bool Bitti => _kapali || (_hdr->Bayrak & 1) != 0;

    /// <summary>0 ile 1 arası.</summary>
    public void Duzey(double d)
    {
        var v = (uint)(Math.Clamp(d, 0, 1) * 0xFFFF);
        if (!_kapali) _ = waveOutSetVolume(_aygit, v | v << 16);
    }

    public void Dispose()
    {
        if (_kapali) return;
        _kapali = true;
        waveOutReset(_aygit);
        waveOutUnprepareHeader(_aygit, _hdr, (uint)sizeof(WAVEHDR));
        waveOutClose(_aygit);
        NativeMemory.Free(_hdr);
        NativeMemory.Free(_veri);
    }

    [StructLayout(LayoutKind.Sequential)] private struct WAVEHDR { public byte* Veri; public uint Boy, Kayit; public nint Kullanici; public uint Bayrak, Tekrar; public nint Sonraki, Ayrik; }
    [StructLayout(LayoutKind.Sequential, Pack = 2)] private struct WAVEFORMATEX { public ushort Tur, Kanal; public uint Hz, Bayt; public ushort Blok, Bit, Ek; }
    [LibraryImport("winmm.dll")] private static partial uint waveOutOpen(out nint a, uint aygit, ref WAVEFORMATEX f, nint geri, nint veri, uint bayrak);
    [LibraryImport("winmm.dll")] private static partial uint waveOutPrepareHeader(nint a, WAVEHDR* h, uint boy);
    [LibraryImport("winmm.dll")] private static partial uint waveOutUnprepareHeader(nint a, WAVEHDR* h, uint boy);
    [LibraryImport("winmm.dll")] private static partial uint waveOutWrite(nint a, WAVEHDR* h, uint boy);
    [LibraryImport("winmm.dll")] private static partial uint waveOutReset(nint a);
    [LibraryImport("winmm.dll")] private static partial uint waveOutClose(nint a);
    [LibraryImport("winmm.dll")] private static partial uint waveOutSetVolume(nint a, uint d);
}
