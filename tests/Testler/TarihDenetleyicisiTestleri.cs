using Cekirdek;
using Microsoft.Extensions.Options;

namespace Testler;

public sealed class TarihDenetleyicisiTestleri
{
    private readonly SahteSaat _saat = new(new DateOnly(2026, 12, 17));

    private TarihDenetleyicisi DenetleyiciKur(OtelAyarlari? ayar = null)
        => new(_saat, Options.Create(ayar ?? new OtelAyarlari()));

    [Fact]
    public void Bugun_baslayan_gecerli_tarih_araligi_gece_sayisiyla_onaylanir()
    {
        var denetleyici = DenetleyiciKur();

        var sonuc = denetleyici.RezervasyonTarihleriniDogrula(
            new DateOnly(2026, 12, 17),
            new DateOnly(2026, 12, 20));

        int geceSayisi = Assert.IsType<Basarili<int>>(sonuc).Deger;
        Assert.Equal(3, geceSayisi);
    }

    [Fact]
    public void Gecmis_tarihli_rezervasyon_reddedilir_saat_ilerleyince_eski_gun_de_reddedilir()
    {
        var denetleyici = DenetleyiciKur();

        var dunSonucu = denetleyici.RezervasyonTarihleriniDogrula(
            new DateOnly(2026, 12, 16),
            new DateOnly(2026, 12, 18));
        Assert.IsType<Hatali<int>>(dunSonucu);

        _saat.Ilerle(5);
        var eskiGelecekSonucu = denetleyici.RezervasyonTarihleriniDogrula(
            new DateOnly(2026, 12, 20),
            new DateOnly(2026, 12, 23));
        Assert.IsType<Hatali<int>>(eskiGelecekSonucu);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Cikis_tarihi_giris_tarihine_esit_veya_onceyse_hatali_sonuc_doner(int gunFarki)
    {
        var denetleyici = DenetleyiciKur();
        var giris = new DateOnly(2026, 12, 20);

        var sonuc = denetleyici.RezervasyonTarihleriniDogrula(giris, giris.AddDays(gunFarki));

        Assert.IsType<Hatali<int>>(sonuc);
    }

    [Fact]
    public void Maksimum_konaklama_gecesi_ayardan_okunur_sinirda_kabul_bir_fazlasinda_reddedilir()
    {
        var denetleyici = DenetleyiciKur(new OtelAyarlari { MaksimumKonaklamaGecesi = 7 });
        var giris = new DateOnly(2026, 12, 20);

        var sinirdaSonuc = denetleyici.RezervasyonTarihleriniDogrula(giris, giris.AddDays(7));
        var asimSonucu = denetleyici.RezervasyonTarihleriniDogrula(giris, giris.AddDays(8));

        Assert.Equal(new Basarili<int>(7), sinirdaSonuc);
        Assert.IsType<Hatali<int>>(asimSonucu);
    }

    [Fact]
    public void Maksimum_ileri_gun_siniri_ayardan_okunur_sinirda_kabul_bir_fazlasinda_reddedilir()
    {
        var denetleyici = DenetleyiciKur(new OtelAyarlari { MaksimumIleriGun = 30 });
        var tamSinirGiris = _saat.Bugun.AddDays(30);
        var sinirAsimiGiris = _saat.Bugun.AddDays(31);

        var sinirdaSonuc = denetleyici.RezervasyonTarihleriniDogrula(tamSinirGiris, tamSinirGiris.AddDays(2));
        var asimSonucu = denetleyici.RezervasyonTarihleriniDogrula(sinirAsimiGiris, sinirAsimiGiris.AddDays(2));

        Assert.IsType<Basarili<int>>(sinirdaSonuc);
        Assert.IsType<Hatali<int>>(asimSonucu);
    }

    [Fact]
    public void Giris_kontrolu_yalnizca_konaklama_araligindaki_gunlerde_onay_verir()
    {
        var denetleyici = DenetleyiciKur();
        var giris = new DateOnly(2026, 12, 18);
        var cikis = new DateOnly(2026, 12, 20);

        Assert.IsType<Hatali<DateOnly>>(denetleyici.GirisYapilabilirMi(giris, cikis));

        _saat.Ilerle(1);
        Assert.Equal(new Basarili<DateOnly>(new DateOnly(2026, 12, 18)), denetleyici.GirisYapilabilirMi(giris, cikis));

        _saat.Ilerle(2);
        Assert.IsType<Hatali<DateOnly>>(denetleyici.GirisYapilabilirMi(giris, cikis));
    }

    [Theory]
    [InlineData(0, 180, 80)]
    [InlineData(-5, 180, 80)]
    [InlineData(14, 0, 80)]
    [InlineData(14, 180, 0)]
    [InlineData(14, 180, 101)]
    public void Gecersiz_otel_ayarlari_koruma_cumlesiyle_reddedilir(int maksGece, int maksIleriGun, int dolulukYuzdesi)
    {
        var hataliAyar = new OtelAyarlari
        {
            MaksimumKonaklamaGecesi = maksGece,
            MaksimumIleriGun = maksIleriGun,
            DolulukUyariYuzdesi = dolulukYuzdesi,
        };

        Assert.Throws<ArgumentOutOfRangeException>(() => DenetleyiciKur(hataliAyar));
    }
}
