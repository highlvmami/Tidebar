using System.Diagnostics;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Tidebar.App.Ortam;
using Tidebar.App.Yan;
using Tidebar.Core;
using Tidebar.Core.Modul;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Pencereler;

/// <summary>Tidebar'ın kendi durumu: yük, sorunlu modüller, son kayıtlar ve onarım.</summary>
internal sealed class SaglikPenceresi : AracPenceresi
{
    private const int KayitSayisi = 12;
    private readonly Baglam _b;
    private readonly TextBlock _yuk = Yazi("", 13);
    private readonly DispatcherTimer _tik = new() { Interval = TimeSpan.FromSeconds(2) };
    private TimeSpan _cpu;
    private long _an;

    public SaglikPenceresi(Baglam b) : base(Dil.C("Tidebar sağlık"), 580, 700)
    {
        _b = b;
        Olc();
        _tik.Tick += (_, _) => Olc();
        _tik.Start();
        Closed += (_, _) => _tik.Stop();
        Yaz();
    }

    private void Olc()
    {
        using var s = Process.GetCurrentProcess();
        var simdi = Stopwatch.GetTimestamp();
        var pay = _an == 0 ? (double?)null : (s.TotalProcessorTime - _cpu).TotalSeconds / Stopwatch.GetElapsedTime(_an, simdi).TotalSeconds / Environment.ProcessorCount * 100;
        (_cpu, _an) = (s.TotalProcessorTime, simdi);
        _yuk.Text = Dil.B($"İşlemci {(pay is { } p ? Dil.B($"%{p:0.0}") : Dil.C("ölçülüyor"))}, bellek {s.PrivateMemorySize64 >> 20} MB, {Mesafe.Sure((int)(DateTime.Now - s.StartTime).TotalSeconds)} süredir açık");
    }

    private void Yaz()
    {
        Liste.Children.Clear();
        var y = _b.Moduller!;
        var sorunlu = Sorunlu(y);
        Liste.Children.Add(Yazi(sorunlu.Count == 0 ? Dil.C("Her şey yolunda") : Dil.B($"{sorunlu.Count} modülde sorun var"), 20, kalin: true));
        Liste.Children.Add(_yuk);
        Liste.Children.Add(Uzun(Dil.B($"{y.Tanimlar.Count(t => y.Durum(t) == ModulDurumu.Calisiyor)} modül çalışıyor. {(_b.BekciVar ? Dil.C("Bekçi ve acil çıkış tuşu hazır.") : Dil.C("Bekçi yanıt vermiyor veya Ctrl+Alt+Shift+Q başka bir uygulamada, bu yüzden görev çubuğu gizlenmez."))}"), soluk: true));

        foreach (var (t, ne) in sorunlu)
            Liste.Children.Add(Kart(Dikey(Satir(t.Ad, null, null, null, Dugme(Dil.C("Yeniden dene"), () => { y.Onar(t.Kimlik); Yaz(); })), Uzun(ne, 12, soluk: true))));

        var onar = Dugme(Dil.C("Onar"), () => { y.Onar(); Yaz(); });
        onar.ToolTip = Dil.C("Bütün modülleri kapatıp yeniden açar. Ayarların ve kayıtların silinmez.");
        var hafif = HafifMod.Acik(_b.Ayarlar.Simdiki);
        var dugmeler = Sarmal(onar, Dugme(hafif ? Dil.C("Hafif moddan çık") : Dil.C("Hafif moda geç"), () => { _b.HafifModCevir(); Yaz(); }), Dugme(Dil.C("Raporu kopyala"), () => { Clipboard.SetText(Rapor()); _b.AdadaGoster(Dil.C("Rapor kopyalandı")); }), Dugme(Dil.C("Yenile"), Yaz));
        dugmeler.Margin = new Thickness(0, 12, 0, 0);
        Liste.Children.Add(dugmeler);

        Liste.Children.Add(Baslik(Dil.C("Arayüzü en çok meşgul edenler")));
        var paylar = Paylar();
        if (paylar.Count == 0) Liste.Children.Add(Uzun(Dil.C("Son 30 saniyede animasyon çizen modül yok."), soluk: true));
        foreach (var (ad, pay) in paylar)
        {
            var c = new ProgressBar { Value = Math.Min(100, pay * 100 / ModulOlcer.VarsayilanPay), Height = 4, Margin = new Thickness(0, 4, 0, 0) };
            System.Windows.Automation.AutomationProperties.SetName(c, ad);
            Liste.Children.Add(Kart(Dikey(Satir(ad, null, null, null, Yazi(Dil.B($"%{pay * 100:0.0}"), 13)), c)));
        }
        Liste.Children.Add(Uzun(Dil.B($"Pay, modülün arayüzü meşgul ettiği süredir. %{ModulOlcer.VarsayilanPay * 100:0} payı aşan modül kendiliğinden uyutulur."), 12, soluk: true));

        Liste.Children.Add(Baslik(Dil.C("Son kayıtlar")));
        var l = Kayitlar();
        if (l.Count == 0) Liste.Children.Add(Uzun(Dil.C("Kayıt yok."), soluk: true));
        foreach (var k in l) Liste.Children.Add(Kart(Dikey(Yazi(k.An.ToString("d MMMM HH:mm"), 12, soluk: true), Uzun(k.Metin, 12.5))));
    }

    private static List<(ModulTanimi T, string Ne)> Sorunlu(ModulYoneticisi y) =>
        [.. y.Tanimlar.Select(t => (t, y.Durum(t) switch
        {
            ModulDurumu.Hatali => y.Hata(t) ?? Dil.C("Çalıştırılamadı."),
            ModulDurumu.Uyutuldu => Dil.C("Çok işlemci kullandığı için uyutuldu."),
            ModulDurumu.GuvenliModdaKapali => Dil.C("Güvenli modda kapalı."),
            _ => "",
        })).Where(x => x.Item2.Length > 0)];

    private List<(string Ad, double Pay)> Paylar() =>
        [.. (_b.Olcer?.SonDonem ?? new Dictionary<string, double>()).OrderByDescending(p => p.Value).Take(5).Select(p => (_b.Moduller!.Tanimlar.FirstOrDefault(t => t.Kimlik == p.Key)?.Ad ?? p.Key, p.Value))];

    private static List<GunlukKaydi> Kayitlar()
    {
        var ev = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return [.. ((string[])["uygulama", "bekci"]).SelectMany(s => GunlukOkuyucu.Oku(Yollar.Varsayilan.GunlukDosyasi(s), KayitSayisi, ev)).OrderByDescending(k => k.An).Take(KayitSayisi)];
    }

    private string Rapor()
    {
        var y = _b.Moduller!;
        var r = new StringBuilder($"Tidebar {UygulamaBilgisi.Surum}, Windows {Environment.OSVersion.Version}\n{_yuk.Text}\n");
        r.Append(Dil.B($"Çalışan modüller: {string.Join(", ", y.Tanimlar.Where(t => y.Durum(t) == ModulDurumu.Calisiyor).Select(t => t.Kimlik))}\n"));
        foreach (var (t, ne) in Sorunlu(y)) r.Append(Dil.B($"Sorun: {t.Kimlik}: {ne}\n"));
        foreach (var k in Kayitlar()) r.Append($"{k.An:yyyy-MM-dd HH:mm} {k.Metin}\n");
        return r.ToString();
    }
}
