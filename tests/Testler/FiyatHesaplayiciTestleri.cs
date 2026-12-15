using Cekirdek;

namespace Testler;

public sealed class FiyatHesaplayiciTestleri
{
    [Theory]
    [InlineData(OdaSinifi.Standart, ManzaraTipi.Sehir, 1000)]
    [InlineData(OdaSinifi.Standart, ManzaraTipi.Deniz, 1200)]
    [InlineData(OdaSinifi.Luks, ManzaraTipi.Sehir, 1350)]
    [InlineData(OdaSinifi.Luks, ManzaraTipi.Deniz, 1600)]
    [InlineData(OdaSinifi.Suit, ManzaraTipi.Sehir, 1700)]
    [InlineData(OdaSinifi.Suit, ManzaraTipi.Deniz, 2000)]
    public void Oda_sinifi_ve_manzara_kombinasyonuna_gore_gecelik_net_ucret_dogru_hesaplanir(
        OdaSinifi sinif,
        ManzaraTipi manzara,
        decimal beklenenGecelikNet)
    {
        var oda = new Oda(101, sinif, manzara, kapasite: 2, tabanUcret: 1000m);

        decimal hesaplanan = FiyatHesaplayici.GecelikNetUcret(oda);

        Assert.Equal(beklenenGecelikNet, hesaplanan);
    }

    [Theory]
    [InlineData(OdaSinifi.Standart, 1, 0.00)]
    [InlineData(OdaSinifi.Suit, 2, 0.00)]
    [InlineData(OdaSinifi.Standart, 3, 0.05)]
    [InlineData(OdaSinifi.Luks, 6, 0.05)]
    [InlineData(OdaSinifi.Standart, 7, 0.12)]
    [InlineData(OdaSinifi.Luks, 7, 0.15)]
    [InlineData(OdaSinifi.Suit, 7, 0.15)]
    [InlineData(OdaSinifi.Suit, 10, 0.15)]
    public void Gece_sayisi_sinirlarinda_dogru_indirim_orani_uygulanir(
        OdaSinifi sinif,
        int geceSayisi,
        decimal beklenenOran)
    {
        var oda = new Oda(201, sinif, ManzaraTipi.Sehir, kapasite: 2, tabanUcret: 2000m);

        decimal oran = FiyatHesaplayici.IndirimOrani(oda, geceSayisi);

        Assert.Equal(beklenenOran, oran);
    }

    [Fact]
    public void Toplam_konaklama_tutari_katsayi_ve_indirim_birlikte_uygulanarak_hesaplanir()
    {
        var oda = new Oda(204, OdaSinifi.Luks, ManzaraTipi.Deniz, kapasite: 2, tabanUcret: 2000m);

        decimal toplam = FiyatHesaplayici.ToplamTutarHesapla(oda, geceSayisi: 4);

        Assert.Equal(12160.00m, toplam);
    }

    [Fact]
    public void Null_oda_verildiginde_koruma_cumlesi_istisna_firlatir()
    {
        Assert.Throws<ArgumentNullException>(() => FiyatHesaplayici.GecelikNetUcret(null!));
        Assert.Throws<ArgumentNullException>(() => FiyatHesaplayici.IndirimOrani(null!, 3));
        Assert.Throws<ArgumentNullException>(() => FiyatHesaplayici.ToplamTutarHesapla(null!, 3));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-4)]
    public void Sifir_veya_negatif_gece_sayisi_koruma_cumlesiyle_reddedilir(int gecersizGece)
    {
        var oda = new Oda(101, OdaSinifi.Standart, ManzaraTipi.Sehir, kapasite: 2, tabanUcret: 1500m);

        Assert.Throws<ArgumentOutOfRangeException>(() => FiyatHesaplayici.IndirimOrani(oda, gecersizGece));
        Assert.Throws<ArgumentOutOfRangeException>(() => FiyatHesaplayici.ToplamTutarHesapla(oda, gecersizGece));
    }
}
