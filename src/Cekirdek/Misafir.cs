namespace Cekirdek;

public sealed record Misafir
{
    public string KimlikNo { get; init; }

    public string AdSoyad { get; init; }

    public string Telefon { get; init; }

    public Misafir(string kimlikNo, string adSoyad, string telefon)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(kimlikNo);
        ArgumentException.ThrowIfNullOrWhiteSpace(adSoyad);
        ArgumentException.ThrowIfNullOrWhiteSpace(telefon);

        KimlikNo = kimlikNo.Trim();
        AdSoyad = adSoyad.Trim();
        Telefon = telefon.Trim();
    }
}
