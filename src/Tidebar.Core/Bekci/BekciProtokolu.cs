namespace Tidebar.Core.Bekci;

/// <summary>Uygulama ile bekçi arasındaki satır tabanlı iletişim. Kanal yalnızca aynı kullanıcıya açıktır.</summary>
public static class BekciProtokolu
{
    // Uygulamadan bekçiye
    public const string Nabiz = "NABIZ";
    public const string Gizle = "GIZLE";
    public const string Goster = "GOSTER";
    public const string Kapaniyor = "KAPANIYOR";

    // Bekçiden uygulamaya
    public const string Hazir = "HAZIR";
    /// <summary>Acil çıkış kısayolu alınamadı; bu durumda görev çubuğu gizlenmez.</summary>
    public const string KisayolYok = "KISAYOL_YOK";

    public static readonly TimeSpan NabizAraligi = TimeSpan.FromSeconds(3);
    /// <summary>Bu kadar nabız kaçarsa arayüz donmuş sayılır.</summary>
    public const int EnFazlaKacanNabiz = 4;

    private static readonly string Ek = $"{Environment.UserName}.{System.Diagnostics.Process.GetCurrentProcess().SessionId}{Yollar.OrnekEki}";
    public static readonly string KanalAdi = $"Tidebar.Bekci.{Ek}";
    public static readonly string BekciKilidi = $@"Local\Tidebar.Bekci.{Ek}";
    public static readonly string UygulamaKilidi = $@"Local\Tidebar.App.{Ek}";
    /// <summary>Kaldırma sırasında çalışan uygulamadan düzgün kapanmasını ister.</summary>
    public static readonly string KapanOlayi = $@"Local\Tidebar.Kapan.{Ek}";
    public static readonly string AyarlariAcOlayi = $@"Local\Tidebar.AyarlariAc.{Ek}";
}
