using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Threading;
using Tidebar.App.Ada;
using Tidebar.App.DockAlani;
using Tidebar.App.Ortam;
using Tidebar.App.Yan;
using Tidebar.Core;
using Tidebar.Core.Modul;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Eglence;

/// <summary>İzin verilmiş eklentilerin komutlarını ekler, süreli olanları çalıştırır.</summary>
internal sealed class EklentiModulu(Baglam baglam) : IModul
{
    private static readonly TimeSpan EnUzun = TimeSpan.FromSeconds(10);
    private const int EnUzunYazi = 60;
    private readonly List<(string Klasor, Eklenti E)> _acik = [];
    private readonly List<(DispatcherTimer T, string Hap)> _sureli = [];
    private Func<IEnumerable<Komut.Komut>>? _komutlar;

    public void Baslat()
    {
        baglam.KomutKaynaklari.Add(_komutlar = () => [new("eklentiler", Dil.C("Eklentiler"), "\uEA86", () => AracPenceresi.Goster(() => new EklentiPenceresi(baglam, Yenile))),
            .. _acik.SelectMany(a => a.E.Komutlar.Select((k, i) => new Komut.Komut($"eklenti:{Path.GetFileName(a.Klasor)}:{i}", $"{a.E.Ad}: {k.Ad}", k.Simge, () => _ = Calistir(a.Klasor, k, null))))]);
        Yenile();
    }

    public void Durdur() { baglam.KomutKaynaklari.Remove(_komutlar!); Bosalt(); }

    private void Bosalt()
    {
        foreach (var (t, h) in _sureli) { t.Stop(); baglam.HapYaz(h, null); }
        _sureli.Clear();
        _acik.Clear();
    }

    private void Yenile()
    {
        Bosalt();
        foreach (var k in Klasorler())
        {
            if (!Izinli(baglam, k) || EklentiOkuyucu.Oku(k).Eklenti is not { } e) continue;
            _acik.Add((k, e));
            foreach (var (c, i) in e.Komutlar.Select((c, i) => (c, i)).Where(x => x.c.Dakika > 0))
            {
                var hap = $"eklenti-{Path.GetFileName(k)}-{i}";
                var t = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMinutes(c.Dakika) };
                t.Tick += (_, _) => _ = Calistir(k, c, hap);
                _sureli.Add((t, hap));
                t.Start();
                _ = Calistir(k, c, hap);
            }
        }
    }

    public static IEnumerable<string> Klasorler() =>
        Directory.Exists(Yollar.Varsayilan.Eklentiler) ? Directory.GetDirectories(Yollar.Varsayilan.Eklentiler).Where(k => File.Exists(Path.Combine(k, EklentiOkuyucu.DosyaAdi))).Order() : [];

    public static bool Izinli(Baglam b, string klasor) =>
        b.EglenceDeposu.Veri.Eklentiler.TryGetValue(Path.GetFileName(klasor), out var o) && o == EklentiOkuyucu.Ozet(klasor);

    private async Task Calistir(string klasor, EklentiKomutu k, string? hap)
    {
        // Dosyalar izinden sonra değiştiyse çalışmaz.
        if (!Izinli(baglam, klasor)) { baglam.AdadaGoster(new AdaIletisi(Dil.B($"{Path.GetFileName(klasor)} eklentisi değişmiş, yeniden izin ver"), "\uE7BA", Eylem: () => baglam.KomutCalistir("eklentiler"))); Yenile(); return; }
        if (k.Komutlar.Count > 0) { foreach (var c in k.Komutlar) if (!c.StartsWith("eklenti:", StringComparison.Ordinal)) baglam.KomutCalistir(c); return; }
        if (EklentiOkuyucu.AdresMi(k.Program)) { DockEkleri.Ac(k.Program); return; }
        var yol = EklentiOkuyucu.ProgramYolu(klasor, k.Program);
        var oku = k.Adada || hap is not null;
        var bilgi = new ProcessStartInfo(yol) { WorkingDirectory = klasor, UseShellExecute = !oku, CreateNoWindow = oku, RedirectStandardOutput = oku };
        if (oku) bilgi.StandardOutputEncoding = Encoding.UTF8;
        foreach (var a in k.Argumanlar) bilgi.ArgumentList.Add(a);
        try
        {
            using var p = Process.Start(bilgi);
            if (p is null || !oku) return;
            using var sure = new CancellationTokenSource(EnUzun);
            string? satir = null;
            try
            {
                while (await p.StandardOutput.ReadLineAsync(sure.Token) is { } s) if ((satir = s.Trim()).Length > 0) break;
            }
            catch (OperationCanceledException) { p.Kill(entireProcessTree: true); satir = Dil.C("Eklenti on saniyede bitmedi"); }
            if (string.IsNullOrEmpty(satir)) return;
            if (satir.Length > EnUzunYazi) satir = satir[..EnUzunYazi];
            if (hap is null) baglam.AdadaGoster(new AdaIletisi(satir, k.Simge));
            else if (_sureli.Exists(x => x.Hap == hap)) baglam.HapYaz(hap, satir);
        }
        catch (Exception h) when (h is Win32Exception or InvalidOperationException or IOException) { baglam.AdadaGoster(new AdaIletisi(Dil.B($"{k.Ad} çalıştırılamadı"), "\uE783", Basarili: false)); }
    }
}

internal sealed class EklentiPenceresi : AracPenceresi
{
    private const string Ornek = """
        {
          "ad": "Örnek eklenti",
          "aciklama": "Kendi eklentini yazarken buradan başla.",
          "yazar": "Tidebar",
          "komutlar": [
            { "ad": "Sessiz çalışma", "komutlar": ["ses:20", "ac:odak"] },
            { "ad": "Windows sürümü", "program": "cmd.exe", "argumanlar": ["/c", "ver"], "adada": true }
          ]
        }
        """;
    private readonly Baglam _b;
    private readonly Action _yenile;

    public EklentiPenceresi(Baglam b, Action yenile) : base(Dil.C("Tidebar eklentileri"), 600, 620)
    {
        (_b, _yenile) = (b, yenile);
        Yaz();
        Activated += (_, _) => Yaz();
    }

    private void Yaz()
    {
        var kok = Yollar.Varsayilan.Eklentiler;
        Liste.Children.Clear();
        Liste.Children.Add(Yazi(Dil.C("Eklentiler"), 20, kalin: true));
        Liste.Children.Add(Uzun(Dil.C("Her eklenti, içinde eklenti.json olan bir klasördür. İzin verdiğin eklenti seninle aynı yetkiyle program çalıştırabilir, yalnızca güvendiğine izin ver."), soluk: true));
        Liste.Children.Add(Sarmal(Dugme(Dil.C("Klasörü aç"), () => { Directory.CreateDirectory(kok); DockEkleri.Ac(kok); }), Dugme(Dil.C("Örnek eklenti ekle"), () =>
        {
            var k = Path.Combine(kok, "ornek");
            if (Directory.Exists(k)) return;
            Directory.CreateDirectory(k);
            File.WriteAllText(Path.Combine(k, EklentiOkuyucu.DosyaAdi), Ornek);
            Yaz();
        })));
        var var_ = false;
        foreach (var k in EklentiModulu.Klasorler())
        {
            var_ = true;
            var (e, hata) = EklentiOkuyucu.Oku(k);
            var ad = Path.GetFileName(k);
            if (e is null) { Liste.Children.Add(Kart(Satir(ad, hata, null))); continue; }
            var izinli = EklentiModulu.Izinli(_b, k);
            var ozet = EklentiOkuyucu.Ozet(k);
            var dugme = Dugme(izinli ? Dil.C("İzni kaldır") : Dil.C("İzin ver"), () =>
            {
                if (izinli) _b.EglenceDeposu.Degistir(v => v.Eklentiler.Remove(ad));
                else
                {
                    if (MessageBox.Show(this, Dil.B($"{e.Ad} şunları yapabilecek:\n\n{string.Join('\n', e.Komutlar.Select(c => $"{c.Ad}. {EklentiOkuyucu.Anlat(c)}"))}\n\nİzin verilsin mi?"), "Tidebar", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
                    _b.EglenceDeposu.Degistir(v => v.Eklentiler[ad] = ozet!);
                }
                _yenile();
                Yaz();
            });
            dugme.IsEnabled = ozet is not null;
            Liste.Children.Add(Kart(Dikey(Satir(e.Ad, $"{e.Aciklama} {(e.Yazar.Length > 0 ? Dil.B($"Yazan: {e.Yazar}") : "")}".Trim(), null, null, dugme),
                Arayuz.Uzun(ozet is null ? Dil.C("Klasör okunamadı veya 20 MB'tan büyük.") : string.Join('\n', e.Komutlar.Select(c => $"{c.Ad}. {EklentiOkuyucu.Anlat(c)}")), 12, soluk: true))));
        }
        if (!var_) Liste.Children.Add(Uzun(Dil.C("Henüz eklenti yok."), 13));
    }
}
