using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Tidebar.App.Ortam;
using Tidebar.App.Yan;
using Tidebar.Core;
using Tidebar.Native;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Eglence;

/// <summary>İlk açılışta bir kez gelen dört adımlık kurulum. Her adım hemen uygulanır, atlanabilir.</summary>
internal sealed class KurulumPenceresi : AracPenceresi
{
    private static readonly string[] Secilenler = ["gorev-cubugu", "sesler", "tema-saat", "harfler", "panik", "ekran-suresi", "mola", "bekleme", "kose"];
    private readonly Baglam _b;
    private int _adim;

    public KurulumPenceresi(Baglam b) : base(Dil.C("Tidebar kurulumu"), 560, 640) { _b = b; Yaz(); }

    private string Tus(string kimlik) => Kisayol.Al(_b.Ayarlar.Simdiki.Kisayollar, kimlik).Gorunen;

    private void Yaz()
    {
        Liste.Children.Clear();
        Liste.Children.Add(Yazi(Dil.B($"Adım {_adim + 1} / 4"), 12, soluk: true));
        switch (_adim)
        {
            case 0:
                Baslik(Dil.C("Tidebar'a hoş geldin"), Dil.C("Birkaç seçim yapalım. Hepsini sonra ayarlardan değiştirebilirsin."));
                foreach (var (k, a) in ((string, string)[])[(Dil.C("Ekranın üstündeki ada"), Dil.C("Üstüne gelince sekmeler açılır")), (Tus("arama"), Dil.C("Arama ve komut kutusu")), (Tus("baslat"), Dil.C("Başlat menüsü")), (Tus("panik"), Dil.C("Panik tuşu, her şeyi gizler")), ("Ctrl+Alt+Shift+Q", Dil.C("Acil çıkış, Tidebar kapanır ve görev çubuğu geri gelir"))])
                    Liste.Children.Add(Kart(Satir(k, a, null)));
                break;
            case 1:
                Baslik(Dil.C("Tema seç"), Dil.C("Renkler hemen değişir. Kendi temanı tema stüdyosunda yapabilirsin."));
                foreach (var t in Tema.Hazir)
                {
                    var d = Dugme(_b.Ayarlar.Simdiki.Tema == t.Ad ? Dil.C("Seçili") : Dil.C("Seç"), () => { _b.KomutCalistir("tema:" + t.Ad); Yaz(); });
                    Liste.Children.Add(Kart(Satir(t.Gorunen, null, null, null, d)));
                }
                break;
            case 2:
                Baslik(Dil.C("İstersen aç"), Dil.C("Bunlar tercihe bağlı. Kamera, mikrofon ve ekran yakalama kullanan özellikler kapalı gelir."));
                foreach (var t in Secilenler.Select(k => _b.Moduller?.Tanimlar.FirstOrDefault(t => t.Kimlik == k)).OfType<Core.Modul.ModulTanimi>())
                    Liste.Children.Add(Kart(Secenek(t.Ad, t.Aciklama, _b.Moduller!.AcikMi(t), a => _b.Moduller!.AcKapat(t, a))));
                break;
            default:
                Baslik(Dil.C("Hazır"), Dil.C("Adanın üstüne gelerek başla."));
                Liste.Children.Add(Kart(Secenek(Dil.C("Windows ile başlat"), Dil.C("Oturum açınca Tidebar kendiliğinden gelir."), BaslangicKaydi.Acik, a => BaslangicKaydi.Acik = a)));
                break;
        }
        var ileri = Dugme(_adim == 3 ? Dil.C("Bitir") : Dil.C("İleri"), () => { if (_adim == 3) { Close(); return; } _adim++; Yaz(); });
        var geri = Dugme(Dil.C("Geri"), () => { _adim--; Yaz(); });
        geri.IsEnabled = _adim > 0;
        var alt = Sarmal(geri, ileri);
        alt.Margin = new Thickness(0, 8, 0, 0);
        Liste.Children.Add(alt);
        ileri.IsDefault = true;
    }

    private void Baslik(string ad, string alt)
    {
        Liste.Children.Add(Yazi(ad, 24, kalin: true));
        Liste.Children.Add(Uzun(alt, 13, soluk: true));
    }

    private static DockPanel Secenek(string ad, string aciklama, bool acik, Action<bool> yaz)
    {
        var c = new CheckBox { Style = Kaynak<Style>("Anahtar"), IsChecked = acik, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
        AutomationProperties.SetName(c, ad);
        c.Click += (_, _) => yaz(c.IsChecked == true);
        DockPanel.SetDock(c, Dock.Right);
        return new DockPanel { Children = { c, Dikey(Yazi(ad), Arayuz.Uzun(aciklama, 11.5, soluk: true)) } };
    }
}
