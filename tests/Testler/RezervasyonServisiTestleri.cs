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

    [Fact]
    public async Task Giris_gunu_geldiginde_onayli_rezervasyona_giris_ve_ardindan_cikis_yapilabilir()
    {
        var servis = ServisKur();
        await TemelOdaVeMisafirHazirlaAsync();
        await servis.OlusturAsync(204, "12345678901", 2, new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 23));

        _saat.Ilerle(3);
        var girisSonucu = await servis.GirisYapAsync("rz-1001");

        var girisYapilan = Assert.IsType<Basarili<Rezervasyon>>(girisSonucu).Deger;
        Assert.Equal(RezervasyonDurumu.GirisYapildi, girisYapilan.Durum);

        _saat.Ilerle(3);
        var cikisSonucu = await servis.CikisYapAsync("RZ-1001");

        var tamamlanan = Assert.IsType<Basarili<Rezervasyon>>(cikisSonucu).Deger;
        Assert.Equal(RezervasyonDurumu.Tamamlandi, tamamlanan.Durum);
        Assert.Equal(RezervasyonDurumu.Tamamlandi, Assert.Single(await _rezervasyonDeposu.OkuAsync()).Durum);
    }

    [Fact]
    public async Task Giris_gununden_once_veya_konaklama_suresi_gectikten_sonra_giris_yapilamaz()
    {
        var servis = ServisKur();
        await TemelOdaVeMisafirHazirlaAsync();
        await servis.OlusturAsync(204, "12345678901", 2, new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 22));

        var erkenSonuc = await servis.GirisYapAsync("RZ-1001");
        Assert.IsType<Hatali<Rezervasyon>>(erkenSonuc);

        _saat.Ilerle(5);
        var gecSonuc = await servis.GirisYapAsync("RZ-1001");
        Assert.IsType<Hatali<Rezervasyon>>(gecSonuc);
    }

    [Theory]
    [InlineData(RezervasyonDurumu.GirisYapildi)]
    [InlineData(RezervasyonDurumu.Tamamlandi)]
    [InlineData(RezervasyonDurumu.IptalEdildi)]
    public async Task Onayli_olmayan_rezervasyona_giris_yapilamaz(RezervasyonDurumu mevcutDurum)
    {
        var servis = ServisKur();
        await _rezervasyonDeposu.YazAsync(
        [
            new Rezervasyon(
                "RZ-1001",
                204,
                "12345678901",
                2,
                new DateOnly(2026, 12, 17),
                new DateOnly(2026, 12, 20),
                9600m,
                mevcutDurum),
        ]);

        var sonuc = await servis.GirisYapAsync("RZ-1001");
        Assert.IsType<Hatali<Rezervasyon>>(sonuc);
    }

    [Theory]
    [InlineData(RezervasyonDurumu.Onaylandi)]
    [InlineData(RezervasyonDurumu.Tamamlandi)]
    [InlineData(RezervasyonDurumu.IptalEdildi)]
    public async Task Giris_yapilmamis_veya_kapanmis_rezervasyona_cikis_yapilamaz(RezervasyonDurumu mevcutDurum)
    {
        var servis = ServisKur();
        await _rezervasyonDeposu.YazAsync(
        [
            new Rezervasyon(
                "RZ-1001",
                204,
                "12345678901",
                2,
                new DateOnly(2026, 12, 17),
                new DateOnly(2026, 12, 20),
                9600m,
                mevcutDurum),
        ]);

        var sonuc = await servis.CikisYapAsync("RZ-1001");
        Assert.IsType<Hatali<Rezervasyon>>(sonuc);
    }

    [Fact]
    public async Task Onayli_rezervasyon_iptal_edilebilir_ve_oda_ayni_tarihte_yeni_rezervasyona_acilir()
    {
        var servis = ServisKur();
        await TemelOdaVeMisafirHazirlaAsync();
        await servis.OlusturAsync(204, "12345678901", 2, new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 23));

        var iptalSonucu = await servis.IptalEtAsync("RZ-1001");

        Assert.Equal(RezervasyonDurumu.IptalEdildi, Assert.IsType<Basarili<Rezervasyon>>(iptalSonucu).Deger.Durum);

        var yeniSonuc = await servis.OlusturAsync(204, "12345678901", 2, new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 23));
        Assert.Equal("RZ-1002", Assert.IsType<Basarili<Rezervasyon>>(yeniSonuc).Deger.Kod);
    }

    [Theory]
    [InlineData(RezervasyonDurumu.GirisYapildi)]
    [InlineData(RezervasyonDurumu.Tamamlandi)]
    [InlineData(RezervasyonDurumu.IptalEdildi)]
    public async Task Giris_yapilmis_tamamlanmis_veya_iptal_edilmis_rezervasyon_iptal_edilemez(RezervasyonDurumu mevcutDurum)
    {
        var servis = ServisKur();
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
                mevcutDurum),
        ]);

        var sonuc = await servis.IptalEtAsync("RZ-1001");
        Assert.IsType<Hatali<Rezervasyon>>(sonuc);
    }

    [Fact]
    public async Task Olmayan_rezervasyon_kodu_hatali_sonuc_bos_kod_koruma_cumlesi_uretir()
    {
        var servis = ServisKur();

        Assert.IsType<Hatali<Rezervasyon>>(await servis.GirisYapAsync("RZ-9999"));
        Assert.IsType<Hatali<Rezervasyon>>(await servis.CikisYapAsync("RZ-9999"));
        Assert.IsType<Hatali<Rezervasyon>>(await servis.IptalEtAsync("RZ-9999"));

        await Assert.ThrowsAnyAsync<ArgumentException>(() => servis.GirisYapAsync(" "));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => servis.CikisYapAsync(""));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => servis.IptalEtAsync(null!));
    }

    [Fact]
    public async Task Doluluk_orani_esige_ulastiginda_DolulukEsigiAsildi_olayi_tetiklenir_bakimdaki_oda_sayilmaz()
    {
        var servis = ServisKur(new OtelAyarlari { DolulukUyariYuzdesi = 75 });
        await _odaDeposu.YazAsync(
        [
            new Oda(101, OdaSinifi.Standart, ManzaraTipi.Sehir, 2, 1000m),
            new Oda(102, OdaSinifi.Standart, ManzaraTipi.Sehir, 2, 1000m),
            new Oda(103, OdaSinifi.Standart, ManzaraTipi.Sehir, 2, 1000m),
            new Oda(104, OdaSinifi.Standart, ManzaraTipi.Sehir, 2, 1000m),
            new Oda(105, OdaSinifi.Standart, ManzaraTipi.Sehir, 2, 1000m, OdaDurumu.Bakimda),
        ]);
        await _misafirDeposu.YazAsync([new Misafir("12345678901", "Faruk Esen", "05551112233")]);

        DolulukUyarisi? yakalananUyari = null;
        servis.DolulukEsigiAsildi += uyari => yakalananUyari = uyari;

        var giris = new DateOnly(2026, 12, 20);
        var cikis = new DateOnly(2026, 12, 22);

        await servis.OlusturAsync(101, "12345678901", 1, giris, cikis);
        await servis.OlusturAsync(102, "12345678901", 1, giris, cikis);
        Assert.Null(yakalananUyari);

        await servis.OlusturAsync(103, "12345678901", 1, giris, cikis);

        Assert.NotNull(yakalananUyari);
        Assert.Equal(3, yakalananUyari.DoluOdaSayisi);
        Assert.Equal(4, yakalananUyari.AktifOdaSayisi);
        Assert.Equal(75, yakalananUyari.DolulukYuzdesi);
        Assert.Equal(75, yakalananUyari.EsikYuzdesi);
    }

    [Fact]
    public async Task Olaydan_ayrilan_abone_sonraki_rezervasyonlarda_cagrilmaz()
    {
        var servis = ServisKur(new OtelAyarlari { DolulukUyariYuzdesi = 50 });
        await _odaDeposu.YazAsync(
        [
            new Oda(101, OdaSinifi.Standart, ManzaraTipi.Sehir, 2, 1000m),
            new Oda(102, OdaSinifi.Standart, ManzaraTipi.Sehir, 2, 1000m),
        ]);
        await _misafirDeposu.YazAsync([new Misafir("12345678901", "Faruk Esen", "05551112233")]);

        int bildirimSayisi = 0;
        Action<DolulukUyarisi> dinleyici = _ => bildirimSayisi++;

        servis.DolulukEsigiAsildi += dinleyici;
        await servis.OlusturAsync(101, "12345678901", 1, new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 22));
        Assert.Equal(1, bildirimSayisi);

        servis.DolulukEsigiAsildi -= dinleyici;
        await servis.OlusturAsync(102, "12345678901", 1, new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 22));
        Assert.Equal(1, bildirimSayisi);
    }
}
