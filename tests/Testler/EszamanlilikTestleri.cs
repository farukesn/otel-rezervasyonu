using Cekirdek;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Testler;

public sealed class EszamanlilikTestleri
{
    private readonly SahteSaat _saat = new(new DateOnly(2026, 12, 24));
    private readonly GecikmeliBellekDepo<Rezervasyon> _rezervasyonDeposu = new();
    private readonly BellekDepo<Oda> _odaDeposu = new();
    private readonly BellekDepo<Misafir> _misafirDeposu = new();

    private RezervasyonServisi ServisKur()
    {
        var secenekler = Options.Create(new OtelAyarlari());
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
    public async Task Ayni_odaya_eszamanli_gelen_rezervasyon_isteklerinden_yalnizca_biri_onaylanir()
    {
        using var servis = ServisKur();
        await _odaDeposu.YazAsync([new Oda(204, OdaSinifi.Luks, ManzaraTipi.Deniz, kapasite: 2, tabanUcret: 2000m)]);
        await _misafirDeposu.YazAsync([new Misafir("12345678901", "Faruk Esen", "05551112233")]);

        var giris = new DateOnly(2026, 12, 26);
        var cikis = new DateOnly(2026, 12, 29);

        Task<Sonuc<Rezervasyon>>[] gorevler = Enumerable.Range(0, 8)
            .Select(_ => Task.Run(() => servis.OlusturAsync(204, "12345678901", 2, giris, cikis)))
            .ToArray();

        Sonuc<Rezervasyon>[] sonuclar = await Task.WhenAll(gorevler);

        Assert.Single(sonuclar.OfType<Basarili<Rezervasyon>>());
        Assert.Equal(7, sonuclar.OfType<Hatali<Rezervasyon>>().Count());
        Assert.Single(await _rezervasyonDeposu.OkuAsync());
    }

    [Fact]
    public async Task Farkli_odalara_eszamanli_gelen_rezervasyonlar_veri_kaybi_olmadan_tekil_kodlarla_kaydedilir()
    {
        using var servis = ServisKur();
        int[] odaNumaralari = [101, 102, 103, 104, 105];

        await _odaDeposu.YazAsync(odaNumaralari
            .Select(no => new Oda(no, OdaSinifi.Standart, ManzaraTipi.Sehir, kapasite: 2, tabanUcret: 1500m))
            .ToArray());
        await _misafirDeposu.YazAsync([new Misafir("12345678901", "Faruk Esen", "05551112233")]);

        var giris = new DateOnly(2026, 12, 26);
        var cikis = new DateOnly(2026, 12, 28);

        Task<Sonuc<Rezervasyon>>[] gorevler = odaNumaralari
            .Select(odaNo => Task.Run(() => servis.OlusturAsync(odaNo, "12345678901", 1, giris, cikis)))
            .ToArray();

        Sonuc<Rezervasyon>[] sonuclar = await Task.WhenAll(gorevler);

        Assert.Equal(5, sonuclar.OfType<Basarili<Rezervasyon>>().Count());

        var kaydedilenler = await _rezervasyonDeposu.OkuAsync();
        Assert.Equal(5, kaydedilenler.Count);
        Assert.Equal(5, kaydedilenler.Select(r => r.Kod).Distinct().Count());
    }

    [Fact]
    public async Task Iptal_edilmis_token_ile_beklerken_kilit_bozulmaz_sonraki_islem_calisir()
    {
        using var servis = ServisKur();
        await _odaDeposu.YazAsync([new Oda(101, OdaSinifi.Standart, ManzaraTipi.Sehir, kapasite: 2, tabanUcret: 1500m)]);
        await _misafirDeposu.YazAsync([new Misafir("12345678901", "Faruk Esen", "05551112233")]);

        using var iptalKaynagi = new CancellationTokenSource();
        await iptalKaynagi.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            servis.OlusturAsync(
                101,
                "12345678901",
                1,
                new DateOnly(2026, 12, 26),
                new DateOnly(2026, 12, 28),
                iptalKaynagi.Token));

        var sonrakiSonuc = await servis.OlusturAsync(
            101,
            "12345678901",
            1,
            new DateOnly(2026, 12, 26),
            new DateOnly(2026, 12, 28));

        Assert.IsType<Basarili<Rezervasyon>>(sonrakiSonuc);
    }

    private sealed class GecikmeliBellekDepo<T> : IDepo<T>
    {
        private readonly object _listeKilidi = new();
        private List<T> _ogeler = [];

        public async Task<IReadOnlyList<T>> OkuAsync(CancellationToken iptal = default)
        {
            await Task.Delay(15, iptal);
            lock (_listeKilidi)
            {
                return _ogeler.ToList();
            }
        }

        public async Task YazAsync(IReadOnlyList<T> ogeler, CancellationToken iptal = default)
        {
            ArgumentNullException.ThrowIfNull(ogeler);
            await Task.Delay(15, iptal);
            lock (_listeKilidi)
            {
                _ogeler = [.. ogeler];
            }
        }
    }
}
