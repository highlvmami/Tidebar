using System.Runtime.InteropServices;

namespace Tidebar.Native;

public static unsafe partial class Iliskilendirme
{
    /// <summary>".pdf" gibi bir uzantıyı açan programın yolu. Mağaza uygulaması veya bilinmeyen uzantıda null.</summary>
    public static string? Program(string uzanti)
    {
        var t = stackalloc char[1024];
        var boy = 1024u;
        return AssocQueryStringW(0x40 /* doğrulanmış */, 2 /* exe */, uzanti, null, t, ref boy) == 0 && boy > 1 ? new string(t, 0, (int)boy - 1) : null;
    }

    [LibraryImport("shlwapi.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int AssocQueryStringW(uint bayrak, int tur, string uzanti, string? ek, char* cikti, ref uint boy);
}
