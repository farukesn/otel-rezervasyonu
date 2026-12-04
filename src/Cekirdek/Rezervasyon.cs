namespace Cekirdek;

public enum RezervasyonDurumu
{
    Onaylandi,
    GirisYapildi,
    Tamamlandi,
    IptalEdildi,
}

public sealed record Rezervasyon
{
    public string Kod { get; init; }

    public int OdaNumarasi { get; init; }

    public string MisafirKimlikNo { get; init; }

    public int KisiSayisi { get; init; }

    public DateOnly GirisTarihi { get; init; }

    public DateOnly CikisTarihi { get; init; }

    public decimal ToplamTutar { get; init; }

    public RezervasyonDurumu Durum { get; init; }

    public int GeceSayisi => CikisTarihi.DayNumber - GirisTarihi.DayNumber;

    public Rezervasyon(
        string kod,
        int odaNumarasi,
        string misafirKimlikNo,
        int kisiSayisi,
        DateOnly girisTarihi,
        DateOnly cikisTarihi,
        decimal toplamTutar,
        RezervasyonDurumu durum = RezervasyonDurumu.Onaylandi)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(kod);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(odaNumarasi);
        ArgumentException.ThrowIfNullOrWhiteSpace(misafirKimlikNo);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(kisiSayisi);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(cikisTarihi, girisTarihi);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(toplamTutar);

        Kod = kod.Trim();
        OdaNumarasi = odaNumarasi;
        MisafirKimlikNo = misafirKimlikNo.Trim();
        KisiSayisi = kisiSayisi;
        GirisTarihi = girisTarihi;
        CikisTarihi = cikisTarihi;
        ToplamTutar = toplamTutar;
        Durum = durum;
    }
}
