using System.Net;
using System.Runtime.InteropServices;

namespace Tidebar.Native;

public readonly record struct AgBaglantisi(uint Pid, IPAddress Yerel, int YerelKapi, IPAddress Uzak, int UzakKapi, bool Dinliyor);

/// <summary>Bu bilgisayardaki TCP bağlantıları. Yalnızca listeyi okur, trafiğe bakmaz.</summary>
public static unsafe partial class Ag
{
    private const int Dinle = 2, Kurulu = 5;

    public static List<AgBaglantisi> Listele()
    {
        var l = new List<AgBaglantisi>();
        foreach (var aile in (int[])[2, 23])
        {
            uint boy = 0;
            _ = GetExtendedTcpTable(null, ref boy, 0, aile, 5, 0);
            for (var deneme = 0; deneme < 3; deneme++)
            {
                boy += 4096;
                var t = new byte[boy];
                fixed (byte* p = t)
                {
                    if (GetExtendedTcpTable(p, ref boy, 0, aile, 5, 0) != 0) continue;
                    Oku(p, aile, l);
                }
                break;
            }
        }
        return l;
    }

    private static void Oku(byte* p, int aile, List<AgBaglantisi> l)
    {
        var (n, satir) = (*(int*)p, aile == 2 ? 24 : 56);
        for (var i = 0; i < n; i++)
        {
            var s = p + 4 + i * satir;
            uint durum, pid;
            IPAddress yerel, uzak;
            int yk, uk;
            if (aile == 2) (durum, yerel, yk, uzak, uk, pid) = (*(uint*)s, new IPAddress(new ReadOnlySpan<byte>(s + 4, 4)), Kapi(s + 8), new IPAddress(new ReadOnlySpan<byte>(s + 12, 4)), Kapi(s + 16), *(uint*)(s + 20));
            else (yerel, yk, uzak, uk, durum, pid) = (new IPAddress(new ReadOnlySpan<byte>(s, 16)), Kapi(s + 20), new IPAddress(new ReadOnlySpan<byte>(s + 24, 16)), Kapi(s + 44), *(uint*)(s + 48), *(uint*)(s + 52));
            if (durum is Dinle or Kurulu) l.Add(new(pid, yerel, yk, uzak, uk, durum == Dinle));
        }
        static int Kapi(byte* k) => k[0] << 8 | k[1];
    }

    [LibraryImport("iphlpapi.dll")] private static partial uint GetExtendedTcpTable(byte* t, ref uint boy, int sirala, int aile, int sinif, uint ayrilmis);
}
