using System.Globalization;
using Microsoft.Extensions.Logging;

namespace Cekirdek;

public sealed class MisafirServisi(
    IDepo<Misafir> misafirDeposu,
    ILogger<MisafirServisi> gunluk)
{
    private static readonly StringComparer TurkceAdSiralamasi =
        StringComparer.Create(CultureInfo.GetCultureInfo("tr-TR"), ignoreCase: true);

    public async Task<Sonuc<Misafir>> KaydetAsync(
        string kimlikNo,
        string adSoyad,
        string telefon,
        CancellationToken iptal = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(kimlikNo);
        ArgumentException.ThrowIfNullOrWhiteSpace(adSoyad);
        ArgumentException.ThrowIfNullOrWhiteSpace(telefon);

        string temizKimlik = kimlikNo.Trim();
        string temizTelefon = telefon.Trim();

        var misafirler = await misafirDeposu.OkuAsync(iptal);

        if (misafirler.Any(m => string.Equals(m.KimlikNo, temizKimlik, StringComparison.OrdinalIgnoreCase)))
        {
            gunluk.LogWarning("Misafir kaydı reddedildi: {KimlikNo} kimlik numarası zaten kayıtlı", temizKimlik);
            return new Hatali<Misafir>($"{temizKimlik} kimlik numaralı misafir zaten kayıtlı.");
        }

        if (misafirler.Any(m => string.Equals(m.Telefon, temizTelefon, StringComparison.Ordinal)))
        {
            gunluk.LogWarning("Misafir kaydı reddedildi: {Telefon} telefon numarası zaten kayıtlı", temizTelefon);
            return new Hatali<Misafir>($"{temizTelefon} telefon numarası başka bir misafire kayıtlı.");
        }

        var yeniMisafir = new Misafir(temizKimlik, adSoyad, temizTelefon);

        await misafirDeposu.YazAsync([.. misafirler, yeniMisafir], iptal);

        gunluk.LogInformation(
            "Yeni misafir kaydedildi: {AdSoyad} (Kimlik: {KimlikNo})",
            yeniMisafir.AdSoyad,
            yeniMisafir.KimlikNo);

        return new Basarili<Misafir>(yeniMisafir);
    }

    public async Task<IReadOnlyList<Misafir>> ListeleAsync(CancellationToken iptal = default)
    {
        var misafirler = await misafirDeposu.OkuAsync(iptal);

        return misafirler
            .OrderBy(m => m.AdSoyad, TurkceAdSiralamasi)
            .ThenBy(m => m.KimlikNo, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public async Task<Misafir?> BulAsync(string kimlikNo, CancellationToken iptal = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(kimlikNo);

        string temizKimlik = kimlikNo.Trim();
        var misafirler = await misafirDeposu.OkuAsync(iptal);

        return misafirler.FirstOrDefault(m =>
            string.Equals(m.KimlikNo, temizKimlik, StringComparison.OrdinalIgnoreCase));
    }
}
