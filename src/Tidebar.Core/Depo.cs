using System.Text.Encodings.Web;
using System.Text.Json;

namespace Tidebar.Core;

/// <summary>Tek JSON dosyasında duran küçük veri. Bozuk dosyanın üstüne yazılmaz, yanında ".bozuk" olarak kalır.</summary>
public sealed class Depo<T> where T : class, new()
{
    private static readonly JsonSerializerOptions Secenekler = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private readonly string _dosya;

    public Depo(string dosya)
    {
        _dosya = dosya;
        Veri = Oku(dosya);
    }

    public T Veri { get; }
    public event Action? Degisti;

    /// <returns>Diske yazılamadıysa false.</returns>
    public bool Degistir(Action<T> i)
    {
        i(Veri);
        var tamam = true;
        try { Dosya.AtomikYaz(_dosya, JsonSerializer.Serialize(Veri, Secenekler)); }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { tamam = false; }
        Degisti?.Invoke();
        return tamam;
    }

    private static T Oku(string dosya)
    {
        try { return File.Exists(dosya) ? JsonSerializer.Deserialize<T>(File.ReadAllText(dosya)) ?? new T() : new T(); }
        catch (JsonException)
        {
            try { File.Move(dosya, dosya + ".bozuk", overwrite: true); }
            catch (Exception h) when (h is IOException or UnauthorizedAccessException) { }
            return new T();
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { return new T(); }
    }
}
