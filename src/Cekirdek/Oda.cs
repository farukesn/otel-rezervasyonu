namespace Cekirdek;

public enum OdaSinifi
{
    Standart,
    Luks,
    Suit,
}

public enum ManzaraTipi
{
    Sehir,
    Deniz,
}

public enum OdaDurumu
{
    Aktif,
    Bakimda,
}

public sealed record Oda
{
    public int Numara { get; init; }

    public OdaSinifi Sinif { get; init; }

    public ManzaraTipi Manzara { get; init; }

    public int Kapasite { get; init; }

    public decimal TabanUcret { get; init; }

    public OdaDurumu Durum { get; init; }

    public Oda(
        int numara,
        OdaSinifi sinif,
        ManzaraTipi manzara,
        int kapasite,
        decimal tabanUcret,
        OdaDurumu durum = OdaDurumu.Aktif)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(numara);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(kapasite);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tabanUcret);

        Numara = numara;
        Sinif = sinif;
        Manzara = manzara;
        Kapasite = kapasite;
        TabanUcret = tabanUcret;
        Durum = durum;
    }
}
