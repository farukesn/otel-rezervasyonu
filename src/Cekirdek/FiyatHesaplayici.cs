namespace Cekirdek;

public static class FiyatHesaplayici
{
    public static decimal GecelikNetUcret(Oda oda)
    {
        ArgumentNullException.ThrowIfNull(oda);

        decimal katsayi = oda switch
        {
            { Sinif: OdaSinifi.Suit, Manzara: ManzaraTipi.Deniz } => 2.00m,
            { Sinif: OdaSinifi.Suit } => 1.70m,
            { Sinif: OdaSinifi.Luks, Manzara: ManzaraTipi.Deniz } => 1.60m,
            { Sinif: OdaSinifi.Luks } => 1.35m,
            { Manzara: ManzaraTipi.Deniz } => 1.20m,
            _ => 1.00m,
        };

        return Math.Round(oda.TabanUcret * katsayi, 2, MidpointRounding.AwayFromZero);
    }

    public static decimal IndirimOrani(Oda oda, int geceSayisi)
    {
        ArgumentNullException.ThrowIfNull(oda);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(geceSayisi);

        return (oda.Sinif, geceSayisi) switch
        {
            (OdaSinifi.Luks or OdaSinifi.Suit, >= 7) => 0.15m,
            (_, >= 7) => 0.12m,
            (_, >= 3 and <= 6) => 0.05m,
            _ => 0.00m,
        };
    }

    public static decimal ToplamTutarHesapla(Oda oda, int geceSayisi)
    {
        ArgumentNullException.ThrowIfNull(oda);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(geceSayisi);

        decimal gecelikNet = GecelikNetUcret(oda);
        decimal indirimOrani = IndirimOrani(oda, geceSayisi);
        decimal indirimliToplam = gecelikNet * geceSayisi * (1m - indirimOrani);

        return Math.Round(indirimliToplam, 2, MidpointRounding.AwayFromZero);
    }
}
