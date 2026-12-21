using System.Reflection;

namespace Tidebar.Core;

/// <summary>Uygulamanın adı ve sürümü. Sürüm Directory.Build.props dosyasından gelir.</summary>
public static class UygulamaBilgisi
{
    public const string Ad = "Tidebar";

    public static string Surum { get; } =
        typeof(UygulamaBilgisi).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
        ?? throw new InvalidOperationException("Sürüm bilgisi derlemeye yazılmamış.");
}
