using System.Windows;
using System.Windows.Controls;
using Tidebar.App.Ortam;
using Tidebar.App.Yan;
using Tidebar.Core;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Eglence;

internal sealed class RozetPenceresi : AracPenceresi
{
    private readonly Baglam _b;

    public RozetPenceresi(Baglam b) : base(Dil.C("Tidebar rozetleri"), 660, 640)
    {
        _b = b;
        Yaz();
        b.EglenceDeposu.Degisti += Yaz;
        Closed += (_, _) => b.EglenceDeposu.Degisti -= Yaz;
    }

    private void Yaz()
    {
        var v = _b.EglenceDeposu.Veri;
        Liste.Children.Clear();
        Liste.Children.Add(Yazi(v.Seri <= 1 ? Dil.C("Seri bugün başladı") : Dil.B($"{v.Seri} gündür üst üste"), 26, kalin: true));
        Liste.Children.Add(Uzun(Dil.B($"En uzun seri {v.EnUzunSeri} gün. {v.Rozetler.Count} rozet kazandın, {Rozetler.Hepsi.Count - v.Rozetler.Count} rozet kaldı. Yılan rekoru {v.YilanRekoru}, 2048 rekoru {v.Rekor2048}."), 13, soluk: true));
        var izgara = new WrapPanel();
        foreach (var r in Rozetler.Hepsi)
        {
            var var_ = v.Rozetler.TryGetValue(r.Kimlik, out var gun);
            var gizli = !var_ && Rozetler.Gizli(r);
            var simge = new TextBlock { Text = gizli ? "\uE9CE" : r.Simge, Style = Kaynak<Style>("Simge"), FontSize = 26, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 8) };
            if (var_) simge.SetResourceReference(TextBlock.ForegroundProperty, "Vurgu");
            var ad = Yazi(gizli ? Dil.C("Gizli rozet") : r.Ad, 13, kalin: true);
            var alt = Arayuz.Uzun(var_ ? $"{r.Aciklama}. {gun:d MMMM}" : gizli ? Dil.C("Kendin bulacaksın") : r.Aciklama + (r.Esik > 1 ? $" ({Math.Min(r.Esik, r.Olay == "seri" ? v.Seri : v.Sayaclar.GetValueOrDefault(r.Olay))}/{r.Esik})" : ""), 11.5, soluk: true);
            ad.HorizontalAlignment = HorizontalAlignment.Center;
            alt.TextAlignment = TextAlignment.Center;
            var kart = Kart(Dikey(simge, ad, alt));
            (kart.Width, kart.Height, kart.Margin, kart.Opacity) = (170, 126, new Thickness(0, 0, 8, 8), var_ ? 1 : 0.6);
            izgara.Children.Add(kart);
        }
        Liste.Children.Add(izgara);
    }
}
