using Cekirdek;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Testler;

public sealed class RaporTestleri
{
    private readonly SahteSaat _saat = new(new DateOnly(2026, 12, 24));
    private readonly BellekDepo<Rezervasyon> _rezervasyonDeposu = new();
    private readonly BellekDepo<Oda> _odaDeposu = new();
    private readonly BellekDepo<Misafir> _misafirDeposu = new();

    private RezervasyonServisi ServisKur(OtelAyarlari? ayar = null)
    {
        var secenekler = Options.Create(ayar ?? new OtelAyarlari());
        var tarihDenetleyicisi = new TarihDenetleyicisi(_saat, secenekler);
        return new RezervasyonServisi(
            _rezervasyonDeposu,
            _odaDeposu,
            _misafirDeposu,
            tarihDenetleyicisi,
            secenekler,
            NullLogger<RezervasyonServisi>.Instance);
    }

    [Fact]
    public async Task Musait_oda_arama_dolu_bakimda_ve_dusuk_kapasiteli_odalari_eler_fiyata_gore_siralar()
    {
        var servis = ServisKur();
        await _odaDeposu.YazAsync(
        [
            new Oda(101, OdaSinifi.Standart, ManzaraTipi.Sehir, kapasite: 1, tabanUcret: 1200m),
            new Oda(102, OdaSinifi.Standart, ManzaraTipi.Deniz, kapasite: 2, tabanUcret: 2000m),
            new Oda(201, OdaSinifi.Luks, ManzaraTipi.Sehir, kapasite: 2, tabanUcret: 1500m),
            new Oda(204, OdaSinifi.Luks, ManzaraTipi.Deniz, kapasite: 3, tabanUcret: 2000m),
            new Oda(302, OdaSinifi.Suit, ManzaraTipi.Sehir, kapasite: 4, tabanUcret: 3000m, OdaDurumu.Bakimda),
        ]);
        await _rezervasyonDeposu.YazAsync(
        [
            new Rezervasyon(
                "RZ-1001",
                204,
                "12345678901",
                2,
                new DateOnly(2026, 12, 26),
                new DateOnly(2026, 12, 29),
                9120m,
                RezervasyonDurumu.Onaylandi),
        ]);

        var sonuc = await servis.MusaitOdalariAraAsync(
            new DateOnly(2026, 12, 26),
            new DateOnly(2026, 12, 28),
            enAzKapasite: 2);

        var liste = Assert.IsType<Basarili<IReadOnlyList<MusaitOdaSecenegi>>>(sonuc).Deger;
        Assert.Equal([201, 102], liste.Select(s => s.Oda.Numara));
        Assert.Equal([4050.00m, 4800.00m], liste.Select(s => s.ToplamTutar));
    }

    [Fact]
    public async Task Musait_oda_arama_sinif_ve_manzara_filtresini_uygular()
    {
        var servis = ServisKur();
        await _odaDeposu.YazAsync(
        [
            new Oda(101, OdaSinifi.Standart, ManzaraTipi.Deniz, kapasite: 2, tabanUcret: 1800m),
            new Oda(201, OdaSinifi.Luks, ManzaraTipi.Sehir, kapasite: 2, tabanUcret: 2000m),
            new Oda(204, OdaSinifi.Luks, ManzaraTipi.Deniz, kapasite: 2, tabanUcret: 2200m),
        ]);

        var sonuc = await servis.MusaitOdalariAraAsync(
            new DateOnly(2026, 12, 25),
            new DateOnly(2026, 12, 27),
            enAzKapasite: 2,
            sinifFiltresi: OdaSinifi.Luks,
            manzaraFiltresi: ManzaraTipi.Deniz);

        var liste = Assert.IsType<Basarili<IReadOnlyList<MusaitOdaSecenegi>>>(sonuc).Deger;
        var tekSecenek = Assert.Single(liste);
        Assert.Equal(204, tekSecenek.Oda.Numara);
    }

    [Fact]
    public async Task Musait_oda_arama_gecersiz_tarih_icin_hatali_negatif_kapasite_icin_istisna_uretir()
    {
        var servis = ServisKur();

        var gecmisTarihSonucu = await servis.MusaitOdalariAraAsync(
            new DateOnly(2026, 12, 20),
            new DateOnly(2026, 12, 22));

        Assert.IsType<Hatali<IReadOnlyList<MusaitOdaSecenegi>>>(gecmisTarihSonucu);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            servis.MusaitOdalariAraAsync(
                new DateOnly(2026, 12, 25),
                new DateOnly(2026, 12, 27),
                enAzKapasite: 0));
    }

    [Fact]
    public async Task Gelir_ozeti_iptalleri_haric_tutar_sinif_ve_manzaraya_gore_gruplayip_gelire_gore_azalan_siralar()
    {
        var servis = ServisKur();
        await _odaDeposu.YazAsync(
        [
            new Oda(101, OdaSinifi.Standart, ManzaraTipi.Sehir, 2, 1500m),
            new Oda(102, OdaSinifi.Standart, ManzaraTipi.Sehir, 2, 1600m),
            new Oda(301, OdaSinifi.Suit, ManzaraTipi.Deniz, 4, 3500m),
        ]);
        await _rezervasyonDeposu.YazAsync(
        [
            new Rezervasyon("RZ-1001", 101, "111", 2, new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 22), 3000m, RezervasyonDurumu.Tamamlandi),
            new Rezervasyon("RZ-1002", 102, "222", 2, new DateOnly(2026, 12, 24), new DateOnly(2026, 12, 27), 4560m, RezervasyonDurumu.Onaylandi),
            new Rezervasyon("RZ-1003", 301, "333", 3, new DateOnly(2026, 12, 25), new DateOnly(2026, 12, 27), 14000m, RezervasyonDurumu.GirisYapildi),
            new Rezervasyon("RZ-1004", 301, "444", 2, new DateOnly(2026, 12, 28), new DateOnly(2026, 12, 30), 14000m, RezervasyonDurumu.IptalEdildi),
        ]);

        var ozet = await servis.SinifVeManzaraGelirOzetiAsync();

        Assert.Equal(2, ozet.Count);
        Assert.Equal(OdaSinifi.Suit, ozet[0].Sinif);
        Assert.Equal(1, ozet[0].RezervasyonSayisi);
        Assert.Equal(14000m, ozet[0].ToplamGelir);

        Assert.Equal(OdaSinifi.Standart, ozet[1].Sinif);
        Assert.Equal(2, ozet[1].RezervasyonSayisi);
        Assert.Equal(5, ozet[1].ToplamGece);
        Assert.Equal(7560m, ozet[1].ToplamGelir);
    }

    [Fact]
    public async Task Gunluk_giris_cikis_raporu_secilen_gunun_hareketlerini_misafir_bilgisiyle_siralar()
    {
        var servis = ServisKur();
        var hedefGun = new DateOnly(2026, 12, 24);

        await _misafirDeposu.YazAsync(
        [
            new Misafir("111", "Ahmet Yılmaz", "05321112233"),
            new Misafir("222", "Çiğdem Çelik", "05332223344"),
            new Misafir("333", "Mehmet Kaya", "05443334455"),
        ]);
        await _rezervasyonDeposu.YazAsync(
        [
            new Rezervasyon("RZ-1001", 102, "222", 2, new DateOnly(2026, 12, 22), hedefGun, 4320m, RezervasyonDurumu.GirisYapildi),
            new Rezervasyon("RZ-1002", 204, "333", 2, hedefGun, new DateOnly(2026, 12, 27), 9120m, RezervasyonDurumu.Onaylandi),
            new Rezervasyon("RZ-1003", 101, "111", 1, hedefGun, new DateOnly(2026, 12, 26), 3000m, RezervasyonDurumu.IptalEdildi),
        ]);

        var rapor = await servis.GunlukGirisCikisRaporuAsync();

        Assert.Equal(2, rapor.Count);
        Assert.Equal(GunlukHareketTipi.Giris, rapor[0].HareketTipi);
        Assert.Equal("Mehmet Kaya", rapor[0].MisafirAdSoyad);
        Assert.Equal(204, rapor[0].OdaNumarasi);

        Assert.Equal(GunlukHareketTipi.Cikis, rapor[1].HareketTipi);
        Assert.Equal("Çiğdem Çelik", rapor[1].MisafirAdSoyad);
        Assert.Equal(102, rapor[1].OdaNumarasi);
    }

    [Fact]
    public async Task Hic_rezervasyon_yokken_gelir_ve_gunluk_hareket_raporlari_bos_liste_doner()
    {
        var servis = ServisKur();

        Assert.Empty(await servis.SinifVeManzaraGelirOzetiAsync());
        Assert.Empty(await servis.GunlukGirisCikisRaporuAsync());
    }
}
