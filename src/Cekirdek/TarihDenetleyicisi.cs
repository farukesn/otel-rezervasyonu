using Microsoft.Extensions.Options;

namespace Cekirdek;

public sealed class TarihDenetleyicisi
{
    private readonly TimeProvider _saat;
    private readonly OtelAyarlari _ayar;

    public TarihDenetleyicisi(TimeProvider saat, IOptions<OtelAyarlari> secenekler)
    {
        ArgumentNullException.ThrowIfNull(saat);
        ArgumentNullException.ThrowIfNull(secenekler);

        OtelAyarlari ayar = secenekler.Value;
        ArgumentNullException.ThrowIfNull(ayar);

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(ayar.MaksimumKonaklamaGecesi);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(ayar.MaksimumIleriGun);
        ArgumentOutOfRangeException.ThrowIfLessThan(ayar.DolulukUyariYuzdesi, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(ayar.DolulukUyariYuzdesi, 100);

        _saat = saat;
        _ayar = ayar;
    }

    public DateOnly Bugun => DateOnly.FromDateTime(_saat.GetUtcNow().UtcDateTime);

    public Sonuc<int> RezervasyonTarihleriniDogrula(DateOnly girisTarihi, DateOnly cikisTarihi)
    {
        int geceSayisi = cikisTarihi.DayNumber - girisTarihi.DayNumber;
        if (geceSayisi <= 0)
            return new Hatali<int>("Çıkış tarihi giriş tarihinden en az 1 gün sonra olmalıdır.");

        DateOnly bugun = Bugun;
        if (girisTarihi < bugun)
            return new Hatali<int>("Geçmiş bir tarihe rezervasyon yapılamaz.");

        if (geceSayisi > _ayar.MaksimumKonaklamaGecesi)
            return new Hatali<int>($"Tek seferde en fazla {_ayar.MaksimumKonaklamaGecesi} gece rezervasyon yapılabilir.");

        DateOnly enSonIzinVerilenGiris = bugun.AddDays(_ayar.MaksimumIleriGun);
        if (girisTarihi > enSonIzinVerilenGiris)
            return new Hatali<int>($"En fazla {_ayar.MaksimumIleriGun} gün sonrası için rezervasyon yapılabilir.");

        return new Basarili<int>(geceSayisi);
    }

    public Sonuc<DateOnly> GirisYapilabilirMi(DateOnly girisTarihi, DateOnly cikisTarihi)
    {
        DateOnly bugun = Bugun;

        if (bugun < girisTarihi)
            return new Hatali<DateOnly>("Rezervasyonun giriş tarihi henüz gelmedi.");

        if (bugun >= cikisTarihi)
            return new Hatali<DateOnly>("Rezervasyonun konaklama süresi geçmiş.");

        return new Basarili<DateOnly>(bugun);
    }
}
