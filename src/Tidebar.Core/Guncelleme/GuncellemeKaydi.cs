using System.Text.Encodings.Web;
using System.Text.Json;

namespace Tidebar.Core.Guncelleme;

/// <summary>Güncellemenin iki süreç arasında paylaşılan durumu. Yeni sürüm açılınca <see cref="Suruyor"/> kapanır.</summary>
public sealed class GuncellemeKaydi
{
    private static readonly JsonSerializerOptions Secenekler = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>Yeni sürüm kuruluyor ve henüz sağlam açıldığını bildirmedi.</summary>
    public bool Suruyor { get; set; }
    public string Eski { get; set; } = "";
    public string Yeni { get; set; } = "";

    /// <summary>Açılamadığı için bir daha kurulmayacak sürümler.</summary>
    public List<string> Engellenen { get; set; } = [];

    /// <summary>Kullanıcıya bir kez gösterilecek ileti.</summary>
    public string? Bildirim { get; set; }

    public void Engelle(string surum, string bildirim)
    {
        Suruyor = false;
        if (!Engellenen.Contains(surum)) Engellenen.Add(surum);
        Bildirim = bildirim;
    }

    public void Kaydet(string yol) => Dosya.AtomikYaz(yol, JsonSerializer.Serialize(this, Secenekler));

    public static GuncellemeKaydi Oku(string yol)
    {
        try { return File.Exists(yol) ? JsonSerializer.Deserialize<GuncellemeKaydi>(File.ReadAllText(yol)) ?? new() : new(); }
        catch (Exception h) when (h is JsonException or IOException or UnauthorizedAccessException) { return new(); }
    }
}
