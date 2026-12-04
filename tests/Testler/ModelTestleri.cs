using Altyapi;
using Cekirdek;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Testler;

public sealed class ModelTestleri
{
    [Fact]
    public void Ayni_bilgilere_sahip_iki_oda_deger_esitligiyle_esittir()
    {
        var oda1 = new Oda(101, OdaSinifi.Luks, ManzaraTipi.Deniz, kapasite: 2, tabanUcret: 3000m);
        var oda2 = new Oda(101, OdaSinifi.Luks, ManzaraTipi.Deniz, kapasite: 2, tabanUcret: 3000m);

        Assert.Equal(oda1, oda2);
        Assert.False(ReferenceEquals(oda1, oda2));
    }

    [Fact]
    public void Oda_with_ifadesiyle_guncellendiginde_eski_kayit_degismez()
    {
        var aktifOda = new Oda(301, OdaSinifi.Suit, ManzaraTipi.Deniz, kapasite: 4, tabanUcret: 5000m);

        var bakimdakiOda = aktifOda with { Durum = OdaDurumu.Bakimda };

        Assert.Equal(OdaDurumu.Aktif, aktifOda.Durum);
        Assert.Equal(OdaDurumu.Bakimda, bakimdakiOda.Durum);
        Assert.Equal(aktifOda.Numara, bakimdakiOda.Numara);
    }

    [Theory]
    [InlineData(0, 2, 1500)]
    [InlineData(-101, 2, 1500)]
    [InlineData(101, 0, 1500)]
    [InlineData(101, 2, 0)]
    [InlineData(101, 2, -500)]
    public void Gecersiz_oda_argumanlari_koruma_cumlesiyle_reddedilir(int numara, int kapasite, decimal ucret)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Oda(numara, OdaSinifi.Standart, ManzaraTipi.Sehir, kapasite, ucret));
    }

    [Theory]
    [InlineData(null, "Ahmet Yılmaz", "05551112233")]
    [InlineData("", "Ahmet Yılmaz", "05551112233")]
    [InlineData("   ", "Ahmet Yılmaz", "05551112233")]
    [InlineData("12345678901", " ", "05551112233")]
    [InlineData("12345678901", "Ahmet Yılmaz", "")]
    public void Bos_misafir_bilgisi_koruma_cumlesiyle_reddedilir(string? kimlikNo, string adSoyad, string telefon)
    {
        Assert.ThrowsAny<ArgumentException>(() => new Misafir(kimlikNo!, adSoyad, telefon));
    }

    [Fact]
    public void Cikis_tarihi_giris_tarihinden_once_veya_ayni_olan_rezervasyon_reddedilir()
    {
        var giris = new DateOnly(2026, 12, 15);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Rezervasyon("RZ-1001", 101, "12345678901", 2, giris, giris, 2000m));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Rezervasyon("RZ-1001", 101, "12345678901", 2, giris, giris.AddDays(-1), 2000m));

        var gecerli = new Rezervasyon("RZ-1001", 101, "12345678901", 2, giris, giris.AddDays(4), 8000m);
        Assert.Equal(4, gecerli.GeceSayisi);
    }

    [Fact]
    public async Task Kayit_modelleri_JsonDepo_ile_yazilip_aynen_geri_okunur()
    {
        string geciciKlasor = Path.Combine(Path.GetTempPath(), "otel-model-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var odaDeposu = new JsonDepo<Oda>(
                Options.Create(new DepoAyarlari { Klasor = geciciKlasor }),
                NullLogger<JsonDepo<Oda>>.Instance);

            var beklenenOda = new Oda(204, OdaSinifi.Luks, ManzaraTipi.Deniz, kapasite: 3, tabanUcret: 4250.50m);

            await odaDeposu.YazAsync([beklenenOda]);
            var okunanlar = await odaDeposu.OkuAsync();

            var okunanOda = Assert.Single(okunanlar);
            Assert.Equal(beklenenOda, okunanOda);
        }
        finally
        {
            if (Directory.Exists(geciciKlasor))
                Directory.Delete(geciciKlasor, recursive: true);
        }
    }
}
