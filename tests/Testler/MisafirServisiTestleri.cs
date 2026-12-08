using Cekirdek;
using Microsoft.Extensions.Logging.Abstractions;

namespace Testler;

public sealed class MisafirServisiTestleri
{
    private readonly BellekDepo<Misafir> _misafirDeposu = new();

    private MisafirServisi ServisKur()
        => new(_misafirDeposu, NullLogger<MisafirServisi>.Instance);

    [Fact]
    public async Task Yeni_misafir_basariyla_kaydedilir_ve_kimlik_numarasiyla_bulunur()
    {
        var servis = ServisKur();

        var sonuc = await servis.KaydetAsync(" AB123456 ", " Ayşe Demir ", " 05551234567 ");
        var bulunan = await servis.BulAsync("ab123456");

        var eklenen = Assert.IsType<Basarili<Misafir>>(sonuc).Deger;
        Assert.Equal("AB123456", eklenen.KimlikNo);
        Assert.Equal("Ayşe Demir", eklenen.AdSoyad);
        Assert.Equal(eklenen, bulunan);
    }

    [Theory]
    [InlineData("12345678901", "12345678901")]
    [InlineData("tr987654", "TR987654")]
    public async Task Ayni_kimlik_veya_pasaport_numarasiyla_ikinci_kayit_reddedilir(string ilkKimlik, string ikinciKimlik)
    {
        var servis = ServisKur();
        await servis.KaydetAsync(ilkKimlik, "Mehmet Kaya", "05321112233");

        var ikinciSonuc = await servis.KaydetAsync(ikinciKimlik, "Başka İsim", "05329998877");

        Assert.IsType<Hatali<Misafir>>(ikinciSonuc);
        Assert.Single(await _misafirDeposu.OkuAsync());
    }

    [Fact]
    public async Task Ayni_telefon_numarasiyla_farkli_misafir_kaydi_reddedilir()
    {
        var servis = ServisKur();
        await servis.KaydetAsync("11111111111", "Can Yıldız", "05441112233");

        var ikinciSonuc = await servis.KaydetAsync("22222222222", "Ece Aydın", "05441112233");

        Assert.IsType<Hatali<Misafir>>(ikinciSonuc);
        Assert.Single(await _misafirDeposu.OkuAsync());
    }

    [Fact]
    public async Task Misafirler_turkce_alfabeye_gore_sirali_listelenir()
    {
        var servis = ServisKur();
        await servis.KaydetAsync("33333333333", "Zeynep Arslan", "05003333333");
        await servis.KaydetAsync("11111111111", "Ahmet Yılmaz", "05001111111");
        await servis.KaydetAsync("22222222222", "Çiğdem Çelik", "05002222222");

        var liste = await servis.ListeleAsync();

        Assert.Equal(
            ["Ahmet Yılmaz", "Çiğdem Çelik", "Zeynep Arslan"],
            liste.Select(m => m.AdSoyad));
    }

    [Fact]
    public async Task Kayitli_olmayan_kimlik_numarasi_arandiginda_null_doner()
    {
        var servis = ServisKur();

        var sonuc = await servis.BulAsync("99999999999");

        Assert.Null(sonuc);
    }

    [Theory]
    [InlineData("", "Ahmet Yılmaz", "05551112233")]
    [InlineData("   ", "Ahmet Yılmaz", "05551112233")]
    [InlineData("12345678901", "", "05551112233")]
    [InlineData("12345678901", "Ahmet Yılmaz", "   ")]
    public async Task Bos_argumanlarla_misafir_kaydi_koruma_cumlesiyle_reddedilir(
        string kimlikNo,
        string adSoyad,
        string telefon)
    {
        var servis = ServisKur();

        await Assert.ThrowsAnyAsync<ArgumentException>(() =>
            servis.KaydetAsync(kimlikNo, adSoyad, telefon));
    }
}
