namespace Tidebar.Core;

public enum OneriTuru { Baglanti, Sonuc }

/// <param name="Deger">Açılacak adres veya kopyalanacak sonuç.</param>
public sealed record Oneri(OneriTuru Tur, string Metin, string Deger);

/// <summary>Kopyalanan metne göre tek tıklık öneri. Metin bilgisayardan çıkmaz.</summary>
public static class KopyaOnerisi
{
    public static Oneri? Bul(string? metin)
    {
        metin = metin?.Trim();
        if (string.IsNullOrEmpty(metin) || metin.Length > 2000 || metin.Any(char.IsControl)) return null;
        if (Uri.TryCreate(metin, UriKind.Absolute, out var u) && (u.Scheme == Uri.UriSchemeHttp || u.Scheme == Uri.UriSchemeHttps)
            && u.UserInfo.Length == 0 && !metin.Contains(' '))
            return new Oneri(OneriTuru.Baglanti, Dil.B($"Aç: {u.IdnHost}"), u.AbsoluteUri);
        // Tarih, telefon ve kod numaraları (12/05/2026, 555-1234) işlem sanılmasın.
        if (metin.Length > 60 || !metin.Any(char.IsDigit) || !(metin.AsSpan().IndexOfAny("+*×÷") > 0 || metin.Contains(" - ") || metin.Contains(" / "))) return null;
        return Hesap.Coz(metin) is { } s ? new Oneri(OneriTuru.Sonuc, Dil.B($"= {s}, kopyala"), s) : null;
    }
}
