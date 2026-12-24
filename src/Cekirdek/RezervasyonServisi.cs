using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cekirdek;

public sealed record DolulukUyarisi(
    DateOnly GirisTarihi,
    DateOnly CikisTarihi,
    int DoluOdaSayisi,
    int AktifOdaSayisi,
    int DolulukYuzdesi,
    int EsikYuzdesi);

public sealed class RezervasyonServisi(
    IDepo<Rezervasyon> rezervasyonDeposu,
    IDepo<Oda> odaDeposu,
    IDepo<Misafir> misafirDeposu,
    TarihDenetleyicisi tarihDenetleyicisi,
    IOptions<OtelAyarlari> secenekler,
    ILogger<RezervasyonServisi> gunluk) : IDisposable
{
    private readonly SemaphoreSlim _islemKilidi = new(1, 1);

    public event Action<DolulukUyarisi>? DolulukEsigiAsildi;

    public static bool TarihlerCakisiyorMu(
        DateOnly ilkGiris,
        DateOnly ilkCikis,
        DateOnly ikinciGiris,
        DateOnly ikinciCikis)
        => ilkGiris < ikinciCikis && ilkCikis > ikinciGiris;

    public async Task<Sonuc<Rezervasyon>> OlusturAsync(
        int odaNumarasi,
        string misafirKimlikNo,
        int kisiSayisi,
        DateOnly girisTarihi,
        DateOnly cikisTarihi,
        CancellationToken iptal = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(odaNumarasi);
        ArgumentException.ThrowIfNullOrWhiteSpace(misafirKimlikNo);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(kisiSayisi);

        Sonuc<int> tarihSonucu = tarihDenetleyicisi.RezervasyonTarihleriniDogrula(girisTarihi, cikisTarihi);
        if (tarihSonucu is Hatali<int>(var tarihHatasi))
            return new Hatali<Rezervasyon>(tarihHatasi);

        int geceSayisi = ((Basarili<int>)tarihSonucu).Deger;
        string temizKimlik = misafirKimlikNo.Trim();

        await _islemKilidi.WaitAsync(iptal);
        try
        {
            var odalar = await odaDeposu.OkuAsync(iptal);
            var oda = odalar.FirstOrDefault(o => o.Numara == odaNumarasi);
            if (oda is null)
                return new Hatali<Rezervasyon>($"{odaNumarasi} numaralı oda bulunamadı.");

            if (oda.Durum == OdaDurumu.Bakimda)
                return new Hatali<Rezervasyon>($"{odaNumarasi} numaralı oda bakımda olduğu için rezervasyon yapılamaz.");

            if (kisiSayisi > oda.Kapasite)
                return new Hatali<Rezervasyon>($"Kişi sayısı ({kisiSayisi}), odanın kapasitesini ({oda.Kapasite}) aşıyor.");

            var misafirler = await misafirDeposu.OkuAsync(iptal);
            var misafir = misafirler.FirstOrDefault(m =>
                string.Equals(m.KimlikNo, temizKimlik, StringComparison.OrdinalIgnoreCase));

            if (misafir is null)
                return new Hatali<Rezervasyon>($"{temizKimlik} kimlik numaralı kayıtlı misafir bulunamadı.");

            var rezervasyonlar = await rezervasyonDeposu.OkuAsync(iptal);
            bool cakismaVar = rezervasyonlar.Any(r =>
                r.OdaNumarasi == odaNumarasi &&
                r.Durum is RezervasyonDurumu.Onaylandi or RezervasyonDurumu.GirisYapildi &&
                TarihlerCakisiyorMu(girisTarihi, cikisTarihi, r.GirisTarihi, r.CikisTarihi));

            if (cakismaVar)
            {
                gunluk.LogWarning(
                    "Rezervasyon reddedildi: Oda {OdaNumarasi}, {Giris} - {Cikis} aralığında dolu",
                    odaNumarasi,
                    girisTarihi,
                    cikisTarihi);
                return new Hatali<Rezervasyon>($"{odaNumarasi} numaralı oda seçilen tarih aralığında dolu.");
            }

            decimal toplamTutar = FiyatHesaplayici.ToplamTutarHesapla(oda, geceSayisi);
            string yeniKod = SonrakiRezervasyonKodu(rezervasyonlar);

            var yeniRezervasyon = new Rezervasyon(
                yeniKod,
                oda.Numara,
                misafir.KimlikNo,
                kisiSayisi,
                girisTarihi,
                cikisTarihi,
                toplamTutar);

            Rezervasyon[] guncelRezervasyonlar = [.. rezervasyonlar, yeniRezervasyon];
            await rezervasyonDeposu.YazAsync(guncelRezervasyonlar, iptal);

            gunluk.LogInformation(
                "Rezervasyon oluşturuldu: {Kod} | Oda {OdaNumarasi} | Misafir {MisafirKimlikNo} | {Giris} -> {Cikis} ({GeceSayisi} gece) | Tutar: {ToplamTutar}",
                yeniRezervasyon.Kod,
                yeniRezervasyon.OdaNumarasi,
                yeniRezervasyon.MisafirKimlikNo,
                yeniRezervasyon.GirisTarihi,
                yeniRezervasyon.CikisTarihi,
                yeniRezervasyon.GeceSayisi,
                yeniRezervasyon.ToplamTutar);

            DolulukEsiginiDenetle(odalar, guncelRezervasyonlar, girisTarihi, cikisTarihi);

            return new Basarili<Rezervasyon>(yeniRezervasyon);
        }
        finally
        {
            _islemKilidi.Release();
        }
    }

    public async Task<IReadOnlyList<Rezervasyon>> ListeleAsync(CancellationToken iptal = default)
    {
        var rezervasyonlar = await rezervasyonDeposu.OkuAsync(iptal);

        return rezervasyonlar
            .OrderBy(r => r.GirisTarihi)
            .ThenBy(r => r.Kod, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public async Task<Sonuc<Rezervasyon>> GirisYapAsync(string kod, CancellationToken iptal = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(kod);
        string temizKod = kod.Trim();

        await _islemKilidi.WaitAsync(iptal);
        try
        {
            var rezervasyonlar = await rezervasyonDeposu.OkuAsync(iptal);

            var mevcut = rezervasyonlar.FirstOrDefault(r =>
                string.Equals(r.Kod, temizKod, StringComparison.OrdinalIgnoreCase));

            if (mevcut is null)
                return new Hatali<Rezervasyon>($"{temizKod} kodlu rezervasyon bulunamadı.");

            string? durumHatasi = mevcut.Durum switch
            {
                RezervasyonDurumu.Onaylandi => null,
                RezervasyonDurumu.GirisYapildi => "Bu rezervasyona zaten giriş yapılmış.",
                RezervasyonDurumu.Tamamlandi => "Tamamlanmış rezervasyona tekrar giriş yapılamaz.",
                RezervasyonDurumu.IptalEdildi => "İptal edilmiş rezervasyona giriş yapılamaz.",
                _ => "Geçersiz rezervasyon durumu.",
            };

            if (durumHatasi is not null)
                return new Hatali<Rezervasyon>(durumHatasi);

            Sonuc<DateOnly> tarihKontrolu = tarihDenetleyicisi.GirisYapilabilirMi(mevcut.GirisTarihi, mevcut.CikisTarihi);
            if (tarihKontrolu is Hatali<DateOnly>(var tarihNedeni))
                return new Hatali<Rezervasyon>(tarihNedeni);

            var guncel = mevcut with { Durum = RezervasyonDurumu.GirisYapildi };
            await KaydiGuncelleAsync(rezervasyonlar, guncel, iptal);

            gunluk.LogInformation("Otele giriş (Check-in) yapıldı: {Kod} (Oda {OdaNumarasi})", guncel.Kod, guncel.OdaNumarasi);
            return new Basarili<Rezervasyon>(guncel);
        }
        finally
        {
            _islemKilidi.Release();
        }
    }

    public async Task<Sonuc<Rezervasyon>> CikisYapAsync(string kod, CancellationToken iptal = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(kod);
        string temizKod = kod.Trim();

        await _islemKilidi.WaitAsync(iptal);
        try
        {
            var rezervasyonlar = await rezervasyonDeposu.OkuAsync(iptal);

            var mevcut = rezervasyonlar.FirstOrDefault(r =>
                string.Equals(r.Kod, temizKod, StringComparison.OrdinalIgnoreCase));

            if (mevcut is null)
                return new Hatali<Rezervasyon>($"{temizKod} kodlu rezervasyon bulunamadı.");

            string? durumHatasi = mevcut.Durum switch
            {
                RezervasyonDurumu.GirisYapildi => null,
                RezervasyonDurumu.Onaylandi => "Henüz giriş yapılmamış rezervasyona çıkış yapılamaz.",
                RezervasyonDurumu.Tamamlandi => "Bu rezervasyonun çıkışı zaten yapılmış.",
                RezervasyonDurumu.IptalEdildi => "İptal edilmiş rezervasyona çıkış yapılamaz.",
                _ => "Geçersiz rezervasyon durumu.",
            };

            if (durumHatasi is not null)
                return new Hatali<Rezervasyon>(durumHatasi);

            var guncel = mevcut with { Durum = RezervasyonDurumu.Tamamlandi };
            await KaydiGuncelleAsync(rezervasyonlar, guncel, iptal);

            gunluk.LogInformation("Otelden çıkış (Check-out) yapıldı: {Kod} (Oda {OdaNumarasi})", guncel.Kod, guncel.OdaNumarasi);
            return new Basarili<Rezervasyon>(guncel);
        }
        finally
        {
            _islemKilidi.Release();
        }
    }

    public async Task<Sonuc<Rezervasyon>> IptalEtAsync(string kod, CancellationToken iptal = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(kod);
        string temizKod = kod.Trim();

        await _islemKilidi.WaitAsync(iptal);
        try
        {
            var rezervasyonlar = await rezervasyonDeposu.OkuAsync(iptal);

            var mevcut = rezervasyonlar.FirstOrDefault(r =>
                string.Equals(r.Kod, temizKod, StringComparison.OrdinalIgnoreCase));

            if (mevcut is null)
                return new Hatali<Rezervasyon>($"{temizKod} kodlu rezervasyon bulunamadı.");

            string? durumHatasi = mevcut.Durum switch
            {
                RezervasyonDurumu.Onaylandi => null,
                RezervasyonDurumu.GirisYapildi => "Otele giriş yapılmış konaklama iptal edilemez; çıkış işlemi yapınız.",
                RezervasyonDurumu.Tamamlandi => "Tamamlanmış rezervasyon iptal edilemez.",
                RezervasyonDurumu.IptalEdildi => "Bu rezervasyon zaten iptal edilmiş.",
                _ => "Geçersiz rezervasyon durumu.",
            };

            if (durumHatasi is not null)
                return new Hatali<Rezervasyon>(durumHatasi);

            if (tarihDenetleyicisi.Bugun >= mevcut.CikisTarihi)
                return new Hatali<Rezervasyon>("Konaklama süresi geçmiş rezervasyon iptal edilemez.");

            var guncel = mevcut with { Durum = RezervasyonDurumu.IptalEdildi };
            await KaydiGuncelleAsync(rezervasyonlar, guncel, iptal);

            gunluk.LogInformation("Rezervasyon iptal edildi: {Kod} (Oda {OdaNumarasi})", guncel.Kod, guncel.OdaNumarasi);
            return new Basarili<Rezervasyon>(guncel);
        }
        finally
        {
            _islemKilidi.Release();
        }
    }

    public async Task<Sonuc<IReadOnlyList<MusaitOdaSecenegi>>> MusaitOdalariAraAsync(
        DateOnly girisTarihi,
        DateOnly cikisTarihi,
        int enAzKapasite = 1,
        OdaSinifi? sinifFiltresi = null,
        ManzaraTipi? manzaraFiltresi = null,
        CancellationToken iptal = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(enAzKapasite);

        Sonuc<int> tarihSonucu = tarihDenetleyicisi.RezervasyonTarihleriniDogrula(girisTarihi, cikisTarihi);
        if (tarihSonucu is Hatali<int>(var tarihHatasi))
            return new Hatali<IReadOnlyList<MusaitOdaSecenegi>>(tarihHatasi);

        int geceSayisi = ((Basarili<int>)tarihSonucu).Deger;

        var odalar = await odaDeposu.OkuAsync(iptal);
        var rezervasyonlar = await rezervasyonDeposu.OkuAsync(iptal);

        var doluOdaNumaralari = rezervasyonlar
            .Where(r =>
                r.Durum is RezervasyonDurumu.Onaylandi or RezervasyonDurumu.GirisYapildi &&
                TarihlerCakisiyorMu(girisTarihi, cikisTarihi, r.GirisTarihi, r.CikisTarihi))
            .Select(r => r.OdaNumarasi)
            .ToHashSet();

        var uygunOdalar = odalar
            .Where(o =>
                o.Durum == OdaDurumu.Aktif &&
                o.Kapasite >= enAzKapasite &&
                (sinifFiltresi is null || o.Sinif == sinifFiltresi.Value) &&
                (manzaraFiltresi is null || o.Manzara == manzaraFiltresi.Value) &&
                !doluOdaNumaralari.Contains(o.Numara))
            .Select(o => new MusaitOdaSecenegi(
                o,
                FiyatHesaplayici.GecelikNetUcret(o),
                FiyatHesaplayici.ToplamTutarHesapla(o, geceSayisi)))
            .OrderBy(s => s.ToplamTutar)
            .ThenBy(s => s.Oda.Numara)
            .ToList();

        return new Basarili<IReadOnlyList<MusaitOdaSecenegi>>(uygunOdalar);
    }

    public async Task<IReadOnlyList<KategoriGelirOzeti>> SinifVeManzaraGelirOzetiAsync(
        CancellationToken iptal = default)
    {
        var odalar = await odaDeposu.OkuAsync(iptal);
        var rezervasyonlar = await rezervasyonDeposu.OkuAsync(iptal);

        var odaSozlugu = odalar.ToDictionary(o => o.Numara);

        return rezervasyonlar
            .Where(r => r.Durum != RezervasyonDurumu.IptalEdildi && odaSozlugu.ContainsKey(r.OdaNumarasi))
            .GroupBy(r =>
            {
                var oda = odaSozlugu[r.OdaNumarasi];
                return (oda.Sinif, oda.Manzara);
            })
            .Select(g => new KategoriGelirOzeti(
                g.Key.Sinif,
                g.Key.Manzara,
                RezervasyonSayisi: g.Count(),
                ToplamGece: g.Sum(r => r.GeceSayisi),
                ToplamGelir: g.Sum(r => r.ToplamTutar)))
            .OrderByDescending(ozet => ozet.ToplamGelir)
            .ThenBy(ozet => ozet.Sinif)
            .ThenBy(ozet => ozet.Manzara)
            .ToList();
    }

    public async Task<IReadOnlyList<GunlukHareketSatiri>> GunlukGirisCikisRaporuAsync(
        DateOnly? tarih = null,
        CancellationToken iptal = default)
    {
        DateOnly hedefGun = tarih ?? tarihDenetleyicisi.Bugun;

        var rezervasyonlar = await rezervasyonDeposu.OkuAsync(iptal);
        var misafirler = await misafirDeposu.OkuAsync(iptal);

        var misafirSozlugu = misafirler.ToDictionary(
            m => m.KimlikNo,
            StringComparer.OrdinalIgnoreCase);

        GunlukHareketSatiri SatirOlustur(Rezervasyon r, GunlukHareketTipi tip)
        {
            bool misafirBulundu = misafirSozlugu.TryGetValue(r.MisafirKimlikNo, out var misafir);
            string adSoyad = misafirBulundu && misafir is not null ? misafir.AdSoyad : r.MisafirKimlikNo;
            string telefon = misafirBulundu && misafir is not null ? misafir.Telefon : "-";

            return new GunlukHareketSatiri(
                tip,
                r.Kod,
                r.OdaNumarasi,
                adSoyad,
                telefon,
                r.KisiSayisi,
                r.Durum);
        }

        var girisler = rezervasyonlar
            .Where(r =>
                r.GirisTarihi == hedefGun &&
                r.Durum is RezervasyonDurumu.Onaylandi or RezervasyonDurumu.GirisYapildi)
            .Select(r => SatirOlustur(r, GunlukHareketTipi.Giris));

        var cikislar = rezervasyonlar
            .Where(r =>
                r.CikisTarihi == hedefGun &&
                r.Durum is RezervasyonDurumu.GirisYapildi or RezervasyonDurumu.Tamamlandi)
            .Select(r => SatirOlustur(r, GunlukHareketTipi.Cikis));

        return girisler
            .Concat(cikislar)
            .OrderBy(s => s.HareketTipi)
            .ThenBy(s => s.OdaNumarasi)
            .ThenBy(s => s.RezervasyonKodu, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public void Dispose()
    {
        _islemKilidi.Dispose();
    }

    private void DolulukEsiginiDenetle(
        IReadOnlyList<Oda> odalar,
        IReadOnlyList<Rezervasyon> rezervasyonlar,
        DateOnly girisTarihi,
        DateOnly cikisTarihi)
    {
        var aktifOdaNumaralari = odalar
            .Where(o => o.Durum == OdaDurumu.Aktif)
            .Select(o => o.Numara)
            .ToHashSet();

        if (aktifOdaNumaralari.Count == 0)
            return;

        int doluOdaSayisi = rezervasyonlar
            .Where(r =>
                aktifOdaNumaralari.Contains(r.OdaNumarasi) &&
                r.Durum is RezervasyonDurumu.Onaylandi or RezervasyonDurumu.GirisYapildi &&
                TarihlerCakisiyorMu(girisTarihi, cikisTarihi, r.GirisTarihi, r.CikisTarihi))
            .Select(r => r.OdaNumarasi)
            .Distinct()
            .Count();

        int dolulukYuzdesi = (int)Math.Round(
            doluOdaSayisi * 100.0 / aktifOdaNumaralari.Count,
            MidpointRounding.AwayFromZero);

        int esikYuzdesi = secenekler.Value.DolulukUyariYuzdesi;
        if (dolulukYuzdesi >= esikYuzdesi)
        {
            gunluk.LogWarning(
                "Doluluk eşiği aşıldı: %{DolulukYuzdesi} ({DoluOda}/{AktifOda}), eşik: %{EsikYuzdesi}",
                dolulukYuzdesi,
                doluOdaSayisi,
                aktifOdaNumaralari.Count,
                esikYuzdesi);

            DolulukEsigiAsildi?.Invoke(new DolulukUyarisi(
                girisTarihi,
                cikisTarihi,
                doluOdaSayisi,
                aktifOdaNumaralari.Count,
                dolulukYuzdesi,
                esikYuzdesi));
        }
    }

    private async Task KaydiGuncelleAsync(
        IReadOnlyList<Rezervasyon> mevcutListe,
        Rezervasyon guncelKayit,
        CancellationToken iptal)
    {
        var yeniListe = mevcutListe
            .Select(r => string.Equals(r.Kod, guncelKayit.Kod, StringComparison.OrdinalIgnoreCase) ? guncelKayit : r)
            .ToList();

        await rezervasyonDeposu.YazAsync(yeniListe, iptal);
    }

    private static string SonrakiRezervasyonKodu(IReadOnlyList<Rezervasyon> mevcutlar)
    {
        int enBuyukNo = 1000;

        foreach (var rezervasyon in mevcutlar)
        {
            if (rezervasyon.Kod.StartsWith("RZ-", StringComparison.OrdinalIgnoreCase) &&
                int.TryParse(rezervasyon.Kod.AsSpan(3), CultureInfo.InvariantCulture, out int numara) &&
                numara > enBuyukNo)
            {
                enBuyukNo = numara;
            }
        }

        return $"RZ-{enBuyukNo + 1}";
    }
}
