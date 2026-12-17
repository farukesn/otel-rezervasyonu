using Cekirdek;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Testler;

public sealed class RezervasyonServisiTestleri
{
    private readonly SahteSaat _saat = new(new DateOnly(2026, 12, 17));
    private readonly BellekDepo<Rezervasyon> _rezervasyonDeposu = new();
    private readonly BellekDepo<Oda> _odaDeposu = new();
    private readonly BellekDepo<Misafir> _misafirDeposu = new();

    private RezervasyonServisi ServisKur(OtelAyarlari? ayar = null)
    {
        var tarihDenetleyicisi = new TarihDenetleyicisi(_saat, Options.Create(ayar ?? new OtelAyarlari()));
        return new RezervasyonServisi(
            _rezervasyonDeposu,
            _odaDeposu,
            _misafirDeposu,
            tarihDenetleyicisi,
            NullLogger<RezervasyonServisi>.Instance);
    }

    private async Task TemelOdaVeMisafirHazirlaAsync()
    {
        await _odaDeposu.YazAsync([new Oda(204, OdaSinifi.Luks, ManzaraTipi.Deniz, kapasite: 2, tabanUcret: 2000m)]);
        await _misafirDeposu.YazAsync([new Misafir("12345678901", "Faruk Esen", "05551112233")]);
    }

    [Fact]
    public async Task Gecerli_bilgilerle_rezervasyon_olusturulur_kod_ve_indirimli_tutar_atanir()
    {
        var servis = ServisKur();
        await TemelOdaVeMisafirHazirlaAsync();

        var sonuc = await servis.OlusturAsync(
            204,
            "12345678901",
            kisiSayisi: 2,
            new DateOnly(2026, 12, 20),
            new DateOnly(2026, 12, 24));

        var rezervasyon = Assert.IsType<Basarili<Rezervasyon>>(sonuc).Deger;
        Assert.Equal("RZ-1001", rezervasyon.Kod);
        Assert.Equal(RezervasyonDurumu.Onaylandi, rezervasyon.Durum);
        Assert.Equal(12160.00m, rezervasyon.ToplamTutar);
        Assert.Single(await _rezervasyonDeposu.OkuAsync());
    }

    [Theory]
    [InlineData(20, 24)]
    [InlineData(22, 26)]
    [InlineData(18, 21)]
    [InlineData(21, 23)]
    [InlineData(18, 27)]
    public async Task Ayni_odada_kesisen_tarih_araligina_ikinci_rezervasyon_reddedilir(int yeniGirisGun, int yeniCikisGun)
    {
        var servis = ServisKur();
        await TemelOdaVeMisafirHazirlaAsync();
        await servis.OlusturAsync(204, "12345678901", 2, new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 24));

        var cakisanSonuc = await servis.OlusturAsync(
            204,
            "12345678901",
            1,
            new DateOnly(2026, 12, yeniGirisGun),
            new DateOnly(2026, 12, yeniCikisGun));

        Assert.IsType<Hatali<Rezervasyon>>(cakisanSonuc);
        Assert.Single(await _rezervasyonDeposu.OkuAsync());
    }

    [Fact]
    public async Task Bir_misafirin_cikis_yaptigi_gun_baska_misafir_ayni_odaya_giris_yapabilir()
    {
        var servis = ServisKur();
        await TemelOdaVeMisafirHazirlaAsync();
        await servis.OlusturAsync(204, "12345678901", 2, new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 24));

        var sonrakiSonuc = await servis.OlusturAsync(
            204,
            "12345678901",
            2,
            new DateOnly(2026, 12, 24),
            new DateOnly(2026, 12, 27));

        var oncekiSonuc = await servis.OlusturAsync(
            204,
            "12345678901",
            2,
            new DateOnly(2026, 12, 18),
            new DateOnly(2026, 12, 20));

        Assert.Equal("RZ-1002", Assert.IsType<Basarili<Rezervasyon>>(sonrakiSonuc).Deger.Kod);
        Assert.Equal("RZ-1003", Assert.IsType<Basarili<Rezervasyon>>(oncekiSonuc).Deger.Kod);
        Assert.Equal(3, (await servis.ListeleAsync()).Count);
    }

    [Theory]
    [InlineData(RezervasyonDurumu.IptalEdildi)]
    [InlineData(RezervasyonDurumu.Tamamlandi)]
    public async Task Iptal_edilmis_veya_tamamlanmis_rezervasyon_yeni_rezervasyona_engel_olmaz(RezervasyonDurumu pasifDurum)
    {
        var servis = ServisKur();
        await TemelOdaVeMisafirHazirlaAsync();
        await _rezervasyonDeposu.YazAsync(
        [
            new Rezervasyon(
                "RZ-1001",
                204,
                "12345678901",
                2,
                new DateOnly(2026, 12, 20),
                new DateOnly(2026, 12, 23),
                9600m,
                pasifDurum),
        ]);

        var sonuc = await servis.OlusturAsync(204, "12345678901", 2, new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 23));

        var yeni = Assert.IsType<Basarili<Rezervasyon>>(sonuc).Deger;
        Assert.Equal("RZ-1002", yeni.Kod);
    }

    [Fact]
    public async Task Bakimdaki_veya_kayitli_olmayan_odaya_rezervasyon_yapilamaz()
    {
        var servis = ServisKur();
        await _odaDeposu.YazAsync([new Oda(101, OdaSinifi.Standart, ManzaraTipi.Sehir, 2, 1500m, OdaDurumu.Bakimda)]);
        await _misafirDeposu.YazAsync([new Misafir("12345678901", "Faruk Esen", "05551112233")]);

        var olmayanOdaSonucu = await servis.OlusturAsync(999, "12345678901", 1, new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 22));
        var bakimdaOdaSonucu = await servis.OlusturAsync(101, "12345678901", 1, new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 22));

        Assert.IsType<Hatali<Rezervasyon>>(olmayanOdaSonucu);
        Assert.IsType<Hatali<Rezervasyon>>(bakimdaOdaSonucu);
    }

    [Fact]
    public async Task Oda_kapasitesini_asan_kisi_sayisi_reddedilir_tam_kapasitede_kabul_edilir()
    {
        var servis = ServisKur();
        await TemelOdaVeMisafirHazirlaAsync();

        var asimSonucu = await servis.OlusturAsync(204, "12345678901", 3, new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 22));
        var sinirdaSonuc = await servis.OlusturAsync(204, "12345678901", 2, new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 22));

        Assert.IsType<Hatali<Rezervasyon>>(asimSonucu);
        Assert.IsType<Basarili<Rezervasyon>>(sinirdaSonuc);
    }

    [Fact]
    public async Task Kayitli_olmayan_misafir_icin_rezervasyon_olusturulamaz()
    {
        var servis = ServisKur();
        await _odaDeposu.YazAsync([new Oda(101, OdaSinifi.Standart, ManzaraTipi.Sehir, 2, 1500m)]);

        var sonuc = await servis.OlusturAsync(101, "99999999999", 1, new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 22));

        Assert.IsType<Hatali<Rezervasyon>>(sonuc);
    }

    [Fact]
    public async Task Gecmis_tarih_veya_ayar_sinirini_asan_rezervasyon_reddedilir()
    {
        var servis = ServisKur(new OtelAyarlari { MaksimumKonaklamaGecesi = 5 });
        await TemelOdaVeMisafirHazirlaAsync();

        var gecmisSonuc = await servis.OlusturAsync(204, "12345678901", 2, new DateOnly(2026, 12, 16), new DateOnly(2026, 12, 18));
        var uzunKonaklamaSonucu = await servis.OlusturAsync(204, "12345678901", 2, new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 26));

        Assert.IsType<Hatali<Rezervasyon>>(gecmisSonuc);
        Assert.IsType<Hatali<Rezervasyon>>(uzunKonaklamaSonucu);
    }
}
