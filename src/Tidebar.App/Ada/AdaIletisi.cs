namespace Tidebar.App.Ada;

/// <summary>Kapalı adada kısa süre görünen ileti.</summary>
/// <param name="Eylem">Verilirse ileti tıklanabilir ve o sırada ada büyümez.</param>
/// <param name="Basarili">Sonuç iletisi: başarı yeşil, hata kırmızı görünür ve ada titrer.</param>
/// <param name="Oran">0-1 arası; verilirse yazının yanında çubuk çizilir ve ileti daha çabuk kapanır.</param>
/// <param name="Kalici">Tıklanabilir ileti kaçırdıkların arasında da kalır. Kullanıcının metnini taşıyan iletide verilmez.</param>
public sealed record AdaIletisi(string Metin, string? Simge = null, double? Oran = null, Action? Eylem = null, bool? Basarili = null, bool Kalici = false);
