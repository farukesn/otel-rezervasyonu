using System.Globalization;
using Microsoft.Extensions.Logging;

namespace Cekirdek;

public sealed class RezervasyonServisi(
    IDepo<Rezervasyon> rezervasyonDeposu,
    IDepo<Oda> odaDeposu,
    IDepo<Misafir> misafirDeposu,
    TarihDenetleyicisi tarihDenetleyicisi,
    ILogger<RezervasyonServisi> gunluk)
{
    public static bool TarihlerCakisiyorMu(
        DateOnly ilkGiris,
        DateOnly ilkCikis,
        DateOnly ikinciGiris,
        DateOnly ikinciCikis)
        => ilkGiris < ikinciCikis && ilkCikis > ikinciGiris;

    public async Task<Sonuc<Rezervasyon>> OlusturAsync(
        int odaNumarasi,
        string misafirKimlikNo,
        int kisiSayisi,
        DateOnly girisTarihi,
        DateOnly cikisTarihi,
        CancellationToken iptal = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(odaNumarasi);
        ArgumentException.ThrowIfNullOrWhiteSpace(misafirKimlikNo);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(kisiSayisi);

        Sonuc<int> tarihSonucu = tarihDenetleyicisi.RezervasyonTarihleriniDogrula(girisTarihi, cikisTarihi);
        if (tarihSonucu is Hatali<int>(var tarihHatasi))
            return new Hatali<Rezervasyon>(tarihHatasi);

        int geceSayisi = ((Basarili<int>)tarihSonucu).Deger;

        var odalar = await odaDeposu.OkuAsync(iptal);
        var oda = odalar.FirstOrDefault(o => o.Numara == odaNumarasi);
        if (oda is null)
            return new Hatali<Rezervasyon>($"{odaNumarasi} numaralı oda bulunamadı.");

        if (oda.Durum == OdaDurumu.Bakimda)
            return new Hatali<Rezervasyon>($"{odaNumarasi} numaralı oda bakımda olduğu için rezervasyon yapılamaz.");

        if (kisiSayisi > oda.Kapasite)
            return new Hatali<Rezervasyon>($"Kişi sayısı ({kisiSayisi}), odanın kapasitesini ({oda.Kapasite}) aşıyor.");

        string temizKimlik = misafirKimlikNo.Trim();
        var misafirler = await misafirDeposu.OkuAsync(iptal);
        var misafir = misafirler.FirstOrDefault(m =>
            string.Equals(m.KimlikNo, temizKimlik, StringComparison.OrdinalIgnoreCase));

        if (misafir is null)
            return new Hatali<Rezervasyon>($"{temizKimlik} kimlik numaralı kayıtlı misafir bulunamadı.");

        var rezervasyonlar = await rezervasyonDeposu.OkuAsync(iptal);
        bool cakismaVar = rezervasyonlar.Any(r =>
            r.OdaNumarasi == odaNumarasi &&
            r.Durum is RezervasyonDurumu.Onaylandi or RezervasyonDurumu.GirisYapildi &&
            TarihlerCakisiyorMu(girisTarihi, cikisTarihi, r.GirisTarihi, r.CikisTarihi));

        if (cakismaVar)
        {
            gunluk.LogWarning(
                "Rezervasyon reddedildi: Oda {OdaNumarasi}, {Giris} - {Cikis} aralığında dolu",
                odaNumarasi,
                girisTarihi,
                cikisTarihi);
            return new Hatali<Rezervasyon>($"{odaNumarasi} numaralı oda seçilen tarih aralığında dolu.");
        }

        decimal toplamTutar = FiyatHesaplayici.ToplamTutarHesapla(oda, geceSayisi);
        string yeniKod = SonrakiRezervasyonKodu(rezervasyonlar);

        var yeniRezervasyon = new Rezervasyon(
            yeniKod,
            oda.Numara,
            misafir.KimlikNo,
            kisiSayisi,
            girisTarihi,
            cikisTarihi,
            toplamTutar);

        await rezervasyonDeposu.YazAsync([.. rezervasyonlar, yeniRezervasyon], iptal);

        gunluk.LogInformation(
            "Rezervasyon oluşturuldu: {Kod} | Oda {OdaNumarasi} | Misafir {MisafirKimlikNo} | {Giris} -> {Cikis} ({GeceSayisi} gece) | Tutar: {ToplamTutar}",
            yeniRezervasyon.Kod,
            yeniRezervasyon.OdaNumarasi,
            yeniRezervasyon.MisafirKimlikNo,
            yeniRezervasyon.GirisTarihi,
            yeniRezervasyon.CikisTarihi,
            yeniRezervasyon.GeceSayisi,
            yeniRezervasyon.ToplamTutar);

        return new Basarili<Rezervasyon>(yeniRezervasyon);
    }

    public async Task<IReadOnlyList<Rezervasyon>> ListeleAsync(CancellationToken iptal = default)
    {
        var rezervasyonlar = await rezervasyonDeposu.OkuAsync(iptal);

        return rezervasyonlar
            .OrderBy(r => r.GirisTarihi)
            .ThenBy(r => r.Kod, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string SonrakiRezervasyonKodu(IReadOnlyList<Rezervasyon> mevcutlar)
    {
        int enBuyukNo = 1000;

        foreach (var rezervasyon in mevcutlar)
        {
            if (rezervasyon.Kod.StartsWith("RZ-", StringComparison.OrdinalIgnoreCase) &&
                int.TryParse(rezervasyon.Kod.AsSpan(3), CultureInfo.InvariantCulture, out int numara) &&
                numara > enBuyukNo)
            {
                enBuyukNo = numara;
            }
        }

        return $"RZ-{enBuyukNo + 1}";
    }
}
