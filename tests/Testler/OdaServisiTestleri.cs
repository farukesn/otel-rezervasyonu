using Cekirdek;
using Microsoft.Extensions.Logging.Abstractions;

namespace Testler;

public sealed class OdaServisiTestleri
{
    private readonly BellekDepo<Oda> _odaDeposu = new();
    private readonly BellekDepo<Rezervasyon> _rezervasyonDeposu = new();

    private OdaServisi ServisKur()
        => new(_odaDeposu, _rezervasyonDeposu, NullLogger<OdaServisi>.Instance);

    [Fact]
    public async Task Yeni_oda_basariyla_eklenir_ve_depoya_kaydedilir()
    {
        var servis = ServisKur();

        var sonuc = await servis.EkleAsync(204, OdaSinifi.Luks, ManzaraTipi.Deniz, kapasite: 2, tabanUcret: 3500m);

        var eklenen = Assert.IsType<Basarili<Oda>>(sonuc).Deger;
        Assert.Equal(204, eklenen.Numara);
        Assert.Equal(OdaDurumu.Aktif, eklenen.Durum);
        Assert.Single(await _odaDeposu.OkuAsync());
    }

    [Fact]
    public async Task Ayni_numarali_ikinci_oda_eklenmek_istendiginde_hatali_sonuc_doner()
    {
        var servis = ServisKur();
        await servis.EkleAsync(101, OdaSinifi.Standart, ManzaraTipi.Sehir, kapasite: 2, tabanUcret: 1800m);

        var ikinciSonuc = await servis.EkleAsync(101, OdaSinifi.Suit, ManzaraTipi.Deniz, kapasite: 4, tabanUcret: 6000m);

        Assert.IsType<Hatali<Oda>>(ikinciSonuc);
        Assert.Single(await _odaDeposu.OkuAsync());
    }

    [Fact]
    public async Task Odalar_eklenme_sirasina_bakilmaksizin_numaraya_gore_sirali_listelenir()
    {
        var servis = ServisKur();
        await servis.EkleAsync(302, OdaSinifi.Suit, ManzaraTipi.Deniz, kapasite: 4, tabanUcret: 5500m);
        await servis.EkleAsync(101, OdaSinifi.Standart, ManzaraTipi.Sehir, kapasite: 1, tabanUcret: 1500m);
        await servis.EkleAsync(205, OdaSinifi.Luks, ManzaraTipi.Sehir, kapasite: 2, tabanUcret: 2800m);

        var liste = await servis.ListeleAsync();

        Assert.Equal([101, 205, 302], liste.Select(o => o.Numara));
    }

    [Fact]
    public async Task Rezervasyonu_olmayan_aktif_oda_bakima_alinabilir_ve_tekrar_acilabilir()
    {
        var servis = ServisKur();
        await servis.EkleAsync(102, OdaSinifi.Standart, ManzaraTipi.Deniz, kapasite: 2, tabanUcret: 2200m);

        var bakimSonucu = await servis.DurumDegistirAsync(102, OdaDurumu.Bakimda);

        var bakimdakiOda = Assert.IsType<Basarili<Oda>>(bakimSonucu).Deger;
        Assert.Equal(OdaDurumu.Bakimda, bakimdakiOda.Durum);

        var aktifSonucu = await servis.DurumDegistirAsync(102, OdaDurumu.Aktif);

        var acilanOda = Assert.IsType<Basarili<Oda>>(aktifSonucu).Deger;
        Assert.Equal(OdaDurumu.Aktif, acilanOda.Durum);
    }

    [Theory]
    [InlineData(RezervasyonDurumu.Onaylandi)]
    [InlineData(RezervasyonDurumu.GirisYapildi)]
    public async Task Aktif_veya_onayli_rezervasyonu_olan_oda_bakima_alinamaz(RezervasyonDurumu engelleyenDurum)
    {
        var servis = ServisKur();
        await servis.EkleAsync(201, OdaSinifi.Luks, ManzaraTipi.Deniz, kapasite: 2, tabanUcret: 3200m);
        await _rezervasyonDeposu.YazAsync(
        [
            new Rezervasyon(
                "RZ-1001",
                201,
                "12345678901",
                2,
                new DateOnly(2026, 12, 20),
                new DateOnly(2026, 12, 23),
                9600m,
                engelleyenDurum),
        ]);

        var sonuc = await servis.DurumDegistirAsync(201, OdaDurumu.Bakimda);

        Assert.IsType<Hatali<Oda>>(sonuc);
        var depodakiOda = Assert.Single(await _odaDeposu.OkuAsync());
        Assert.Equal(OdaDurumu.Aktif, depodakiOda.Durum);
    }

    [Theory]
    [InlineData(RezervasyonDurumu.IptalEdildi)]
    [InlineData(RezervasyonDurumu.Tamamlandi)]
    public async Task Iptal_edilmis_veya_tamamlanmis_rezervasyonu_olan_oda_bakima_alinabilir(RezervasyonDurumu gecmisDurum)
    {
        var servis = ServisKur();
        await servis.EkleAsync(202, OdaSinifi.Standart, ManzaraTipi.Sehir, kapasite: 2, tabanUcret: 1900m);
        await _rezervasyonDeposu.YazAsync(
        [
            new Rezervasyon(
                "RZ-1002",
                202,
                "12345678901",
                2,
                new DateOnly(2026, 12, 10),
                new DateOnly(2026, 12, 12),
                3800m,
                gecmisDurum),
        ]);

        var sonuc = await servis.DurumDegistirAsync(202, OdaDurumu.Bakimda);

        var guncelOda = Assert.IsType<Basarili<Oda>>(sonuc).Deger;
        Assert.Equal(OdaDurumu.Bakimda, guncelOda.Durum);
    }

    [Fact]
    public async Task Olmayan_veya_zaten_ayni_durumdaki_oda_icin_hatali_sonuc_doner()
    {
        var servis = ServisKur();
        await servis.EkleAsync(105, OdaSinifi.Standart, ManzaraTipi.Sehir, kapasite: 2, tabanUcret: 1700m);

        var olmayanSonuc = await servis.DurumDegistirAsync(999, OdaDurumu.Bakimda);
        Assert.IsType<Hatali<Oda>>(olmayanSonuc);

        var ayniDurumSonuc = await servis.DurumDegistirAsync(105, OdaDurumu.Aktif);
        Assert.IsType<Hatali<Oda>>(ayniDurumSonuc);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public async Task Gecersiz_oda_numarasi_ile_durum_degistirme_koruma_cumlesiyle_reddedilir(int gecersizNumara)
    {
        var servis = ServisKur();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            servis.DurumDegistirAsync(gecersizNumara, OdaDurumu.Bakimda));
    }
}
