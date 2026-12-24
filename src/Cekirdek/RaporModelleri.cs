namespace Cekirdek;

public sealed record MusaitOdaSecenegi(
    Oda Oda,
    decimal GecelikNetUcret,
    decimal ToplamTutar);

public sealed record KategoriGelirOzeti(
    OdaSinifi Sinif,
    ManzaraTipi Manzara,
    int RezervasyonSayisi,
    int ToplamGece,
    decimal ToplamGelir);

public enum GunlukHareketTipi
{
    Giris,
    Cikis,
}

public sealed record GunlukHareketSatiri(
    GunlukHareketTipi HareketTipi,
    string RezervasyonKodu,
    int OdaNumarasi,
    string MisafirAdSoyad,
    string MisafirTelefon,
    int KisiSayisi,
    RezervasyonDurumu Durum);
