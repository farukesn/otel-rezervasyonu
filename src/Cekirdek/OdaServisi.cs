using Microsoft.Extensions.Logging;

namespace Cekirdek;

public sealed class OdaServisi(
    IDepo<Oda> odaDeposu,
    IDepo<Rezervasyon> rezervasyonDeposu,
    ILogger<OdaServisi> gunluk)
{
    public async Task<Sonuc<Oda>> EkleAsync(
        int numara,
        OdaSinifi sinif,
        ManzaraTipi manzara,
        int kapasite,
        decimal tabanUcret,
        CancellationToken iptal = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(numara);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(kapasite);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tabanUcret);

        var odalar = await odaDeposu.OkuAsync(iptal);

        if (odalar.Any(o => o.Numara == numara))
        {
            gunluk.LogWarning("Oda ekleme reddedildi: {Numara} numaralı oda zaten mevcut", numara);
            return new Hatali<Oda>($"{numara} numaralı oda zaten kayıtlı.");
        }

        var yeniOda = new Oda(numara, sinif, manzara, kapasite, tabanUcret);

        await odaDeposu.YazAsync([.. odalar, yeniOda], iptal);

        gunluk.LogInformation(
            "{Numara} numaralı oda eklendi ({Sinif}, {Manzara}, Kapasite: {Kapasite}, Taban Ücret: {TabanUcret})",
            numara,
            sinif,
            manzara,
            kapasite,
            tabanUcret);

        return new Basarili<Oda>(yeniOda);
    }

    public async Task<IReadOnlyList<Oda>> ListeleAsync(CancellationToken iptal = default)
    {
        var odalar = await odaDeposu.OkuAsync(iptal);
        return odalar.OrderBy(o => o.Numara).ToList();
    }

    public async Task<Sonuc<Oda>> DurumDegistirAsync(
        int numara,
        OdaDurumu yeniDurum,
        CancellationToken iptal = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(numara);

        var odalar = await odaDeposu.OkuAsync(iptal);

        var mevcutOda = odalar.FirstOrDefault(o => o.Numara == numara);
        if (mevcutOda is null)
            return new Hatali<Oda>($"{numara} numaralı oda bulunamadı.");

        if (mevcutOda.Durum == yeniDurum)
        {
            string durumAdi = yeniDurum == OdaDurumu.Bakimda ? "bakımda" : "aktif";
            return new Hatali<Oda>($"{numara} numaralı oda zaten {durumAdi} durumunda.");
        }

        if (yeniDurum == OdaDurumu.Bakimda)
        {
            var rezervasyonlar = await rezervasyonDeposu.OkuAsync(iptal);

            bool aktifRezervasyonVar = rezervasyonlar.Any(r =>
                r.OdaNumarasi == numara &&
                r.Durum is RezervasyonDurumu.Onaylandi or RezervasyonDurumu.GirisYapildi);

            if (aktifRezervasyonVar)
            {
                gunluk.LogWarning("{Numara} numaralı oda aktif rezervasyonu olduğu için bakıma alınamadı", numara);
                return new Hatali<Oda>("Aktif veya bekleyen rezervasyonu olan oda bakıma alınamaz.");
            }
        }

        var guncelOda = mevcutOda with { Durum = yeniDurum };
        var guncelListe = odalar.Select(o => o.Numara == numara ? guncelOda : o).ToList();

        await odaDeposu.YazAsync(guncelListe, iptal);

        gunluk.LogInformation("{Numara} numaralı odanın durumu {YeniDurum} olarak güncellendi", numara, yeniDurum);
        return new Basarili<Oda>(guncelOda);
    }
}
