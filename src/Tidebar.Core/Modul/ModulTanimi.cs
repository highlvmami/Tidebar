namespace Tidebar.Core.Modul;

[Flags]
public enum ModulEtiketi
{
    Yok = 0,
    /// <summary>Hile korumalı bir oyun açıkken tamamen durur.</summary>
    OyundaKapan = 1,
    Kamera = 2,
    Mikrofon = 4,
    EkranYakalama = 8,
    /// <summary>Güvenli modda da çalışır.</summary>
    GuvenliModdaCalis = 16,
}

public interface IModul
{
    void Baslat();
    /// <summary>Bütün kaynakları bırakır. Baslat yarıda kaldıysa da çağrılabilir.</summary>
    void Durdur();
}

/// <summary>Modül nesnesi yalnızca modül açılınca oluşturulur; kapalı modülün kodu çalışmaz.</summary>
public sealed record ModulTanimi(
    string Kimlik,
    string Ad,
    string Aciklama,
    bool VarsayilanAcik,
    ModulEtiketi Etiketler,
    Func<IModul> Olustur);
