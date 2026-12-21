using System.Text.Json;

namespace Tidebar.Core.Bekci;

public enum YenidenBaslatma { Normal, GuvenliMod, Birak }

/// <summary>Üst üste çökmeleri sayar: ikincide güvenli mod, dördüncüde yeniden başlatmayı bırakır.</summary>
public sealed class CokmeSayaci(string yol)
{
    public static readonly TimeSpan SaglamSure = TimeSpan.FromMinutes(2);

    public int Sayi { get; private set; } = Oku(yol);

    /// <summary>Uygulama çöktü. Yeterince uzun çalıştıysa sayım baştan başlar.</summary>
    public YenidenBaslatma Coktu(TimeSpan calismaSuresi)
    {
        Sayi = calismaSuresi >= SaglamSure ? 1 : Sayi + 1;
        Yaz();
        return Sayi switch { 1 => YenidenBaslatma.Normal, < 4 => YenidenBaslatma.GuvenliMod, _ => YenidenBaslatma.Birak };
    }

    public void Sifirla()
    {
        if (Sayi == 0) return;
        Sayi = 0;
        Yaz();
    }

    private void Yaz()
    {
        try { Dosya.AtomikYaz(yol, JsonSerializer.Serialize(Sayi)); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private static int Oku(string yol)
    {
        try { return File.Exists(yol) ? JsonSerializer.Deserialize<int>(File.ReadAllText(yol)) : 0; }
        catch (Exception h) when (h is JsonException or IOException or UnauthorizedAccessException) { return 0; }
    }
}
