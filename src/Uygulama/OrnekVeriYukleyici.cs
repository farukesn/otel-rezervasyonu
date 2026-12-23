using Cekirdek;
using Microsoft.Extensions.Logging;

namespace Uygulama;

public sealed class OrnekVeriYukleyici(
    IDepo<Oda> odaDeposu,
    IDepo<Misafir> misafirDeposu,
    IDepo<Rezervasyon> rezervasyonDeposu,
    TarihDenetleyicisi tarihDenetleyicisi,
    ILogger<OrnekVeriYukleyici> gunluk)
{
    public async Task BosIseYukleAsync(CancellationToken iptal = default)
    {
        var mevcutOdalar = await odaDeposu.OkuAsync(iptal);
        var mevcutMisafirler = await misafirDeposu.OkuAsync(iptal);
        var mevcutRezervasyonlar = await rezervasyonDeposu.OkuAsync(iptal);

        if (mevcutOdalar.Count > 0 || mevcutMisafirler.Count > 0 || mevcutRezervasyonlar.Count > 0)
            return;

        Oda oda101 = new(101, OdaSinifi.Standart, ManzaraTipi.Sehir, kapasite: 1, tabanUcret: 1500m);
        Oda oda102 = new(102, OdaSinifi.Standart, ManzaraTipi.Deniz, kapasite: 2, tabanUcret: 1800m);
        Oda oda201 = new(201, OdaSinifi.Luks, ManzaraTipi.Sehir, kapasite: 2, tabanUcret: 2200m);
        Oda oda204 = new(204, OdaSinifi.Luks, ManzaraTipi.Deniz, kapasite: 3, tabanUcret: 2000m);
        Oda oda301 = new(301, OdaSinifi.Suit, ManzaraTipi.Deniz, kapasite: 4, tabanUcret: 3500m);
        Oda oda302 = new(302, OdaSinifi.Suit, ManzaraTipi.Sehir, kapasite: 4, tabanUcret: 3000m, OdaDurumu.Bakimda);

        Oda[] ornekOdalar = [oda101, oda102, oda201, oda204, oda301, oda302];

        Misafir[] ornekMisafirler =
        [
            new("12345678901", "Ahmet Yılmaz", "05321112233"),
            new("23456789012", "Çiğdem Çelik", "05332223344"),
            new("34567890123", "Mehmet Kaya", "05443334455"),
            new("TR987654", "Zeynep Arslan", "05554445566"),
            new("45678901234", "Can Demir", "05056667788"),
        ];

        DateOnly bugun = tarihDenetleyicisi.Bugun;

        Rezervasyon[] ornekRezervasyonlar =
        [
            new(
                "RZ-1001",
                oda101.Numara,
                "12345678901",
                kisiSayisi: 1,
                bugun.AddDays(-5),
                bugun.AddDays(-3),
                FiyatHesaplayici.ToplamTutarHesapla(oda101, geceSayisi: 2),
                RezervasyonDurumu.Tamamlandi),
            new(
                "RZ-1002",
                oda102.Numara,
                "23456789012",
                kisiSayisi: 2,
                bugun.AddDays(-1),
                bugun.AddDays(2),
                FiyatHesaplayici.ToplamTutarHesapla(oda102, geceSayisi: 3),
                RezervasyonDurumu.GirisYapildi),
            new(
                "RZ-1003",
                oda204.Numara,
                "34567890123",
                kisiSayisi: 2,
                bugun,
                bugun.AddDays(4),
                FiyatHesaplayici.ToplamTutarHesapla(oda204, geceSayisi: 4),
                RezervasyonDurumu.Onaylandi),
            new(
                "RZ-1004",
                oda201.Numara,
                "TR987654",
                kisiSayisi: 2,
                bugun.AddDays(3),
                bugun.AddDays(6),
                FiyatHesaplayici.ToplamTutarHesapla(oda201, geceSayisi: 3),
                RezervasyonDurumu.Onaylandi),
            new(
                "RZ-1005",
                oda301.Numara,
                "45678901234",
                kisiSayisi: 4,
                bugun.AddDays(3),
                bugun.AddDays(6),
                FiyatHesaplayici.ToplamTutarHesapla(oda301, geceSayisi: 3),
                RezervasyonDurumu.Onaylandi),
        ];

        await odaDeposu.YazAsync(ornekOdalar, iptal);
        await misafirDeposu.YazAsync(ornekMisafirler, iptal);
        await rezervasyonDeposu.YazAsync(ornekRezervasyonlar, iptal);

        gunluk.LogInformation(
            "Başlangıç örnek verileri oluşturuldu ({OdaSayisi} oda, {MisafirSayisi} misafir, {RezervasyonSayisi} rezervasyon)",
            ornekOdalar.Length,
            ornekMisafirler.Length,
            ornekRezervasyonlar.Length);
    }
}
