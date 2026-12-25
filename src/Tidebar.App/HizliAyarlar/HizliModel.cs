using System.Globalization;
using System.Runtime.InteropServices;
using Tidebar.App.Pencereler;
using Tidebar.Native;
using Windows.Devices.Radios;
using Windows.Networking.Connectivity;

namespace Tidebar.App.HizliAyarlar;

/// <summary>Wi-Fi veya Bluetooth düğmesi.</summary>
internal sealed class RadyoDugmesi(RadioKind tur, string ad) : Bildiren
{
    private Radio? _radyo;
    private string _hata = "";

    public string Ad => ad;
    public bool Var => _radyo is not null;
    public bool Acik => _radyo?.State == RadioState.On;
    public string Ayrinti { get; private set; } = "";

    public void Guncelle(IReadOnlyList<Radio> hepsi, string? bagli)
    {
        _radyo = hepsi.FirstOrDefault(r => r.Kind == tur);
        Ayrinti = _hata.Length > 0 ? _hata : _radyo?.State switch
        {
            RadioState.On => bagli ?? Dil.C("Açık"),
            RadioState.Off => Dil.C("Kapalı"),
            _ => Dil.C("Windows kapatmış"),
        };
        Bildir("");
    }

    public async Task Cevir()
    {
        if (_radyo is null) return;
        var yeni = Acik ? RadioState.Off : RadioState.On;
        _hata = "";
        try
        {
            if (await Radio.RequestAccessAsync() != RadioAccessStatus.Allowed || await _radyo.SetStateAsync(yeni) != RadioAccessStatus.Allowed)
                _hata = Dil.C("Windows izin vermedi");
        }
        catch (Exception h) when (h is COMException or UnauthorizedAccessException or InvalidOperationException) { _hata = Dil.C("Değiştirilemedi"); }
    }
}

/// <summary>Hafif mod düğmesi.</summary>
internal sealed class HafifDugmesi(Ortam.Baglam b) : Bildiren
{
    public string Ad => Dil.C("Hafif mod");
    public bool Acik => Core.HafifMod.Acik(b.Ayarlar.Simdiki);
    public string Ayrinti => Acik ? Dil.C("Açık, süsler durdu") : Dil.C("Kapalı");
    public void Cevir() { b.HafifModCevir(); Bildir(""); }
    public void Yenile() => Bildir("");
}

/// <summary>Öndeki pencere dışını karartan odak modu.</summary>
internal sealed class OdakDugmesi(Ortam.Baglam b) : Bildiren
{
    public string Ad => Dil.C("Odak modu");
    public bool Acik => b.ModulAcik("odak");
    public string Ayrinti => Acik ? Dil.C("Çevre karardı") : Dil.C("Kapalı");
    public void Cevir() { b.KomutCalistir(Acik ? "kapat:odak" : "ac:odak"); Bildir(""); }
    public void Yenile() => Bildir("");
}

internal sealed class HizliModel(Ortam.Baglam b) : Bildiren
{
    public HafifDugmesi Hafif { get; } = new(b);
    public OdakDugmesi Odak { get; } = new(b);
    private static readonly CultureInfo Tr = Dil.Kultur;
    private bool _yenileniyor;

    public RadyoDugmesi Wifi { get; } = new(RadioKind.WiFi, "Wi-Fi");
    public RadyoDugmesi Bluetooth { get; } = new(RadioKind.Bluetooth, "Bluetooth");

    public bool SesVar { get; private set; }
    public bool Sessiz { get; private set; }
    public string SesSimgesi => Sessiz ? "\uE74F" : "\uE767";
    public string SesIpucu => Sessiz ? Dil.C("Sesi aç") : Dil.C("Sesi kapat");
    private double _ses;
    public double SesDuzeyi
    {
        get => _ses;
        set
        {
            _ses = value;
            Ses.DuzeyYaz(value / 100);
            if (Sessiz && value > 0) { Ses.SessizYaz(false); Sessiz = false; }
            Bildir("");
        }
    }
    public string SesYazisi => Dil.B($"%{_ses:0}");

    public bool ParlaklikVar { get; private set; }
    private double _parlaklik;
    public double ParlaklikDuzeyi
    {
        get => _parlaklik;
        set { _parlaklik = value; Parlaklik.Yaz((int)Math.Round(value)); Bildir(""); }
    }
    public string ParlaklikYazisi => Dil.B($"%{_parlaklik:0}");

    public bool PilVar { get; private set; }
    public string PilYazisi { get; private set; } = "";
    public string? PilKisa { get; private set; }

    public void SessizCevir()
    {
        Ses.SessizYaz(!Sessiz);
        SesOku();
        Bildir("");
    }

    /// <param name="kaydirilan">Kullanıcı o an bir kaydırıcıyı tutuyorsa düzeyler ezilmez.</param>
    public async Task Yenile(bool kaydirilan)
    {
        if (_yenileniyor) return;
        _yenileniyor = true;
        try
        {
            if (!kaydirilan)
            {
                SesOku();
                var p = Parlaklik.Oku();
                ParlaklikVar = p is not null;
                _parlaklik = p ?? 0;
            }
            PilOku();
            Hafif.Yenile();
            Odak.Yenile();
            Bildir("");
            await RadyolariOku();
            await PilAyrintisiniOku();
        }
        finally { _yenileniyor = false; }
    }

    public async Task Cevir(RadyoDugmesi d)
    {
        await d.Cevir();
        await RadyolariOku();
    }

    private void SesOku()
    {
        var s = Ses.Oku();
        SesVar = s is not null;
        (_ses, Sessiz) = s is { } v ? (Math.Round(v.Duzey * 100), v.Sessiz) : (0, false);
    }

    private string _pilAyrintisi = "";
    private long _pilOkundu = -PilArasi;
    private const int PilArasi = 20000;

    private void PilOku()
    {
        PilYazisi = string.Join("\n", new[] { PilBilgisi.Bilgisayar(), _pilAyrintisi }.Where(y => !string.IsNullOrEmpty(y)));
        PilVar = PilYazisi.Length > 0;
        PilKisa = PilBilgisi.Kisa();
    }

    /// <summary>Aygıtları sormak yavaştır; düzeyler gibi iki saniyede bir okunmaz.</summary>
    private async Task PilAyrintisiniOku()
    {
        if (Environment.TickCount64 - _pilOkundu < PilArasi) return;
        _pilOkundu = Environment.TickCount64;
        _pilAyrintisi = await PilBilgisi.Ayrinti();
        PilOku();
        Bildir("");
    }

    private async Task RadyolariOku()
    {
        IReadOnlyList<Radio> hepsi;
        string? ag = null;
        try
        {
            hepsi = await Radio.GetRadiosAsync();
            var profil = NetworkInformation.GetInternetConnectionProfile();
            if (profil is { IsWlanConnectionProfile: true }) ag = profil.ProfileName;
        }
        catch (Exception h) when (h is COMException or UnauthorizedAccessException or InvalidOperationException) { hepsi = []; }
        Wifi.Guncelle(hepsi, ag);
        Bluetooth.Guncelle(hepsi, null);
    }
}
