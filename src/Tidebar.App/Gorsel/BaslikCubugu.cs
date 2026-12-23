using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Tidebar.Native;

namespace Tidebar.App.Gorsel;

/// <summary>Normal pencerelerin başlık çubuğu da temanın renginde olur ve tema değişince değişir.</summary>
internal static class BaslikCubugu
{
    public static void Bagla(Window p)
    {
        void Boya()
        {
            if (new WindowInteropHelper(p).Handle is var t && t != 0)
                Pencere.BaslikRengi(t, !Palet.Tek.Tema.AcikMi, Renk(Palet.Tek.Zemin), Renk(Palet.Tek.Metin), Renk(Palet.Tek.Kenar));
        }
        p.SourceInitialized += (_, _) => Boya();
        Palet.Tek.Degisti += Boya;
        p.Closed += (_, _) => Palet.Tek.Degisti -= Boya;
        Boya();
        static int Renk(Color c) => c.R | c.G << 8 | c.B << 16;
    }
}
