using System.Globalization;
using Cekirdek;
using Microsoft.Extensions.Logging;

namespace Uygulama;

public sealed class Menu(
    OdaServisi odalar,
    MisafirServisi misafirler,
    RezervasyonServisi rezervasyonlar,
    ILogger<Menu> gunluk)
{
    public async Task CalistirAsync(CancellationToken iptal)
    {
        gunluk.LogInformation("Uygulama başladı");
        rezervasyonlar.DolulukEsigiAsildi += DolulukUyarisiYazdir;

        try
        {
            while (!iptal.IsCancellationRequested)
            {
                Console.WriteLine();
                Console.WriteLine("=== Otel Rezervasyon Sistemi ===");
                Console.WriteLine("1) Oda Ekle");
                Console.WriteLine("2) Odaları Listele");
                Console.WriteLine("3) Oda Bakım Durumu Değiştir");
                Console.WriteLine("4) Misafir Kaydet");
                Console.WriteLine("5) Misafirleri Listele");
                Console.WriteLine("6) Rezervasyon Oluştur");
                Console.WriteLine("7) Rezervasyonları Listele");
                Console.WriteLine("8) Giriş / Çıkış / İptal İşlemleri");
                Console.WriteLine("0) Çıkış");
                Console.Write("Seçiminiz: ");

                string? secim = Console.ReadLine();
                if (secim is null or "0")
                    break;

                switch (secim.Trim())
                {
                    case "1":
                        await OdaEkleEkraniAsync(iptal);
                        break;
                    case "2":
                        await OdalariListeleEkraniAsync(iptal);
                        break;
                    case "3":
                        await OdaDurumDegistirEkraniAsync(iptal);
                        break;
                    case "4":
                        await MisafirKaydetEkraniAsync(iptal);
                        break;
                    case "5":
                        await MisafirleriListeleEkraniAsync(iptal);
                        break;
                    case "6":
                        await RezervasyonOlusturEkraniAsync(iptal);
                        break;
                    case "7":
                        await RezervasyonlariListeleEkraniAsync(iptal);
                        break;
                    case "8":
                        await KonaklamaDurumEkraniAsync(iptal);
                        break;
                    default:
                        Console.WriteLine("Geçersiz seçim.");
                        break;
                }
            }
        }
        finally
        {
            rezervasyonlar.DolulukEsigiAsildi -= DolulukUyarisiYazdir;
            gunluk.LogInformation("Uygulama kapanıyor");
        }
    }

    private static void DolulukUyarisiYazdir(DolulukUyarisi uyari)
    {
        Console.WriteLine(
            $"[UYARI] Seçilen tarihlerde aktif oda doluluk oranı %{uyari.DolulukYuzdesi} ({uyari.DoluOdaSayisi}/{uyari.AktifOdaSayisi} oda) ile %{uyari.EsikYuzdesi} eşiğini aştı!");
    }

    private async Task OdaEkleEkraniAsync(CancellationToken iptal)
    {
        Console.Write("Oda Numarası: ");
        if (!int.TryParse(Console.ReadLine(), CultureInfo.InvariantCulture, out int numara) || numara <= 0)
        {
            Console.WriteLine("Hata: Oda numarası pozitif bir tam sayı olmalıdır.");
            return;
        }

        Console.WriteLine("Oda Sınıfı: 1) Standart  2) Lüks  3) Suit");
        Console.Write("Seçiminiz: ");
        OdaSinifi? sinif = Console.ReadLine()?.Trim() switch
        {
            "1" => OdaSinifi.Standart,
            "2" => OdaSinifi.Luks,
            "3" => OdaSinifi.Suit,
            _ => null,
        };
        if (sinif is null)
        {
            Console.WriteLine("Hata: Geçersiz oda sınıfı seçimi.");
            return;
        }

        Console.WriteLine("Manzara Tipi: 1) Şehir Manzaralı  2) Deniz Manzaralı");
        Console.Write("Seçiminiz: ");
        ManzaraTipi? manzara = Console.ReadLine()?.Trim() switch
        {
            "1" => ManzaraTipi.Sehir,
            "2" => ManzaraTipi.Deniz,
            _ => null,
        };
        if (manzara is null)
        {
            Console.WriteLine("Hata: Geçersiz manzara seçimi.");
            return;
        }

        Console.Write("Kapasite (kişi sayısı): ");
        if (!int.TryParse(Console.ReadLine(), CultureInfo.InvariantCulture, out int kapasite) || kapasite <= 0)
        {
            Console.WriteLine("Hata: Kapasite en az 1 olmalıdır.");
            return;
        }

        Console.Write("Gecelik Taban Ücret (TL): ");
        string? ucretMetni = Console.ReadLine()?.Trim().Replace(',', '.');
        if (!decimal.TryParse(ucretMetni, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal tabanUcret) || tabanUcret <= 0)
        {
            Console.WriteLine("Hata: Geçerli ve pozitif bir ücret giriniz.");
            return;
        }

        Sonuc<Oda> sonuc = await odalar.EkleAsync(numara, sinif.Value, manzara.Value, kapasite, tabanUcret, iptal);

        string mesaj = sonuc switch
        {
            Basarili<Oda>(var oda) =>
                $"Oda eklendi: #{oda.Numara} | {SinifMetni(oda.Sinif)} | {ManzaraMetni(oda.Manzara)} | {oda.Kapasite} Kişilik | Taban: {FiyatMetni(oda.TabanUcret)} TL | Gecelik Net: {FiyatMetni(FiyatHesaplayici.GecelikNetUcret(oda))} TL",
            Hatali<Oda>(var neden) => $"İşlem başarısız: {neden}",
            _ => throw new InvalidOperationException("Bilinmeyen sonuç tipi."),
        };
        Console.WriteLine(mesaj);
    }

    private async Task OdalariListeleEkraniAsync(CancellationToken iptal)
    {
        var liste = await odalar.ListeleAsync(iptal);
        if (liste.Count == 0)
        {
            Console.WriteLine("Henüz kayıtlı oda bulunmuyor.");
            return;
        }

        Console.WriteLine("--- Kayıtlı Odalar ---");
        foreach (var oda in liste)
        {
            string durum = oda.Durum == OdaDurumu.Aktif ? "Aktif" : "Bakımda";
            decimal gecelikNet = FiyatHesaplayici.GecelikNetUcret(oda);
            Console.WriteLine(
                $"Oda {oda.Numara} | {SinifMetni(oda.Sinif)} | {ManzaraMetni(oda.Manzara)} | {oda.Kapasite} Kişi | Taban: {FiyatMetni(oda.TabanUcret)} TL | Net: {FiyatMetni(gecelikNet)} TL | Durum: {durum}");
        }
    }

    private async Task OdaDurumDegistirEkraniAsync(CancellationToken iptal)
    {
        Console.Write("Durumu değiştirilecek Oda Numarası: ");
        if (!int.TryParse(Console.ReadLine(), CultureInfo.InvariantCulture, out int numara) || numara <= 0)
        {
            Console.WriteLine("Hata: Geçerli bir oda numarası giriniz.");
            return;
        }

        Console.WriteLine("Yeni Durum: 1) Aktif (Kullanıma Aç)  2) Bakımda (Bakıma Al)");
        Console.Write("Seçiminiz: ");
        OdaDurumu? yeniDurum = Console.ReadLine()?.Trim() switch
        {
            "1" => OdaDurumu.Aktif,
            "2" => OdaDurumu.Bakimda,
            _ => null,
        };
        if (yeniDurum is null)
        {
            Console.WriteLine("Hata: Geçersiz durum seçimi.");
            return;
        }

        Sonuc<Oda> sonuc = await odalar.DurumDegistirAsync(numara, yeniDurum.Value, iptal);
        string mesaj = sonuc switch
        {
            Basarili<Oda>(var oda) => $"Oda #{oda.Numara} durumu '{(oda.Durum == OdaDurumu.Aktif ? "Aktif" : "Bakımda")}' olarak güncellendi.",
            Hatali<Oda>(var neden) => $"İşlem başarısız: {neden}",
            _ => throw new InvalidOperationException("Bilinmeyen sonuç tipi."),
        };
        Console.WriteLine(mesaj);
    }

    private async Task MisafirKaydetEkraniAsync(CancellationToken iptal)
    {
        Console.Write("Kimlik / Pasaport No: ");
        string? kimlikNo = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(kimlikNo))
        {
            Console.WriteLine("Hata: Kimlik veya pasaport numarası boş bırakılamaz.");
            return;
        }

        Console.Write("Ad Soyad: ");
        string? adSoyad = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(adSoyad))
        {
            Console.WriteLine("Hata: Ad ve soyad boş bırakılamaz.");
            return;
        }

        Console.Write("Telefon Numarası: ");
        string? telefon = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(telefon))
        {
            Console.WriteLine("Hata: Telefon numarası boş bırakılamaz.");
            return;
        }

        Sonuc<Misafir> sonuc = await misafirler.KaydetAsync(kimlikNo, adSoyad, telefon, iptal);

        string mesaj = sonuc switch
        {
            Basarili<Misafir>(var misafir) => $"Misafir kaydedildi: {misafir.AdSoyad} | Kimlik: {misafir.KimlikNo} | Tel: {misafir.Telefon}",
            Hatali<Misafir>(var neden) => $"İşlem başarısız: {neden}",
            _ => throw new InvalidOperationException("Bilinmeyen sonuç tipi."),
        };
        Console.WriteLine(mesaj);
    }

    private async Task MisafirleriListeleEkraniAsync(CancellationToken iptal)
    {
        var liste = await misafirler.ListeleAsync(iptal);
        if (liste.Count == 0)
        {
            Console.WriteLine("Henüz kayıtlı misafir bulunmuyor.");
            return;
        }

        Console.WriteLine($"--- Kayıtlı Misafirler ({liste.Count}) ---");
        foreach (var misafir in liste)
        {
            Console.WriteLine($"{misafir.AdSoyad} | Kimlik: {misafir.KimlikNo} | Tel: {misafir.Telefon}");
        }
    }

    private async Task RezervasyonOlusturEkraniAsync(CancellationToken iptal)
    {
        Console.Write("Oda Numarası: ");
        if (!int.TryParse(Console.ReadLine(), CultureInfo.InvariantCulture, out int odaNumarasi) || odaNumarasi <= 0)
        {
            Console.WriteLine("Hata: Geçerli bir oda numarası giriniz.");
            return;
        }

        Console.Write("Misafir Kimlik / Pasaport No: ");
        string? misafirKimlikNo = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(misafirKimlikNo))
        {
            Console.WriteLine("Hata: Misafir kimlik numarası boş bırakılamaz.");
            return;
        }

        Console.Write("Kişi Sayısı: ");
        if (!int.TryParse(Console.ReadLine(), CultureInfo.InvariantCulture, out int kisiSayisi) || kisiSayisi <= 0)
        {
            Console.WriteLine("Hata: Kişi sayısı en az 1 olmalıdır.");
            return;
        }

        Console.Write("Giriş Tarihi (yyyy-AA-gg): ");
        if (!TarihOku(Console.ReadLine(), out DateOnly girisTarihi))
        {
            Console.WriteLine("Hata: Giriş tarihini yyyy-AA-gg biçiminde giriniz (ör. 2026-12-20).");
            return;
        }

        Console.Write("Çıkış Tarihi (yyyy-AA-gg): ");
        if (!TarihOku(Console.ReadLine(), out DateOnly cikisTarihi))
        {
            Console.WriteLine("Hata: Çıkış tarihini yyyy-AA-gg biçiminde giriniz (ör. 2026-12-24).");
            return;
        }

        Sonuc<Rezervasyon> sonuc = await rezervasyonlar.OlusturAsync(
            odaNumarasi,
            misafirKimlikNo,
            kisiSayisi,
            girisTarihi,
            cikisTarihi,
            iptal);

        string mesaj = sonuc switch
        {
            Basarili<Rezervasyon>(var r) =>
                $"Rezervasyon oluşturuldu: #{r.Kod} | Oda {r.OdaNumarasi} | Misafir: {r.MisafirKimlikNo} | {r.GirisTarihi:yyyy-MM-dd} -> {r.CikisTarihi:yyyy-MM-dd} ({r.GeceSayisi} Gece) | Toplam: {FiyatMetni(r.ToplamTutar)} TL",
            Hatali<Rezervasyon>(var neden) => $"İşlem başarısız: {neden}",
            _ => throw new InvalidOperationException("Bilinmeyen sonuç tipi."),
        };
        Console.WriteLine(mesaj);
    }

    private async Task RezervasyonlariListeleEkraniAsync(CancellationToken iptal)
    {
        var liste = await rezervasyonlar.ListeleAsync(iptal);
        if (liste.Count == 0)
        {
            Console.WriteLine("Henüz kayıtlı rezervasyon bulunmuyor.");
            return;
        }

        Console.WriteLine($"--- Kayıtlı Rezervasyonlar ({liste.Count}) ---");
        foreach (var r in liste)
        {
            Console.WriteLine(
                $"#{r.Kod} | Oda {r.OdaNumarasi} | Misafir: {r.MisafirKimlikNo} | {r.KisiSayisi} Kişi | {r.GirisTarihi:yyyy-MM-dd} -> {r.CikisTarihi:yyyy-MM-dd} ({r.GeceSayisi} Gece) | {FiyatMetni(r.ToplamTutar)} TL | Durum: {RezervasyonDurumMetni(r.Durum)}");
        }
    }

    private async Task KonaklamaDurumEkraniAsync(CancellationToken iptal)
    {
        Console.Write("Rezervasyon Kodu (ör. RZ-1001): ");
        string? kod = Console.ReadLine()?.Trim().TrimStart('#');
        if (string.IsNullOrWhiteSpace(kod))
        {
            Console.WriteLine("Hata: Rezervasyon kodu boş bırakılamaz.");
            return;
        }

        Console.WriteLine("İşlem: 1) Otele Giriş (Check-in)  2) Otelden Çıkış (Check-out)  3) Rezervasyon İptali");
        Console.Write("Seçiminiz: ");
        string? islem = Console.ReadLine()?.Trim();

        Sonuc<Rezervasyon>? sonuc = islem switch
        {
            "1" => await rezervasyonlar.GirisYapAsync(kod, iptal),
            "2" => await rezervasyonlar.CikisYapAsync(kod, iptal),
            "3" => await rezervasyonlar.IptalEtAsync(kod, iptal),
            _ => null,
        };

        if (sonuc is null)
        {
            Console.WriteLine("Hata: Geçersiz işlem seçimi.");
            return;
        }

        string mesaj = sonuc switch
        {
            Basarili<Rezervasyon>(var r) =>
                $"Rezervasyon güncellendi: #{r.Kod} | Oda {r.OdaNumarasi} | Yeni Durum: {RezervasyonDurumMetni(r.Durum)}",
            Hatali<Rezervasyon>(var neden) => $"İşlem başarısız: {neden}",
            _ => throw new InvalidOperationException("Bilinmeyen sonuç tipi."),
        };
        Console.WriteLine(mesaj);
    }

    private static bool TarihOku(string? girdi, out DateOnly tarih)
        => DateOnly.TryParseExact(
            girdi?.Trim(),
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out tarih);

    private static string RezervasyonDurumMetni(RezervasyonDurumu durum) => durum switch
    {
        RezervasyonDurumu.Onaylandi => "Onaylandı",
        RezervasyonDurumu.GirisYapildi => "Giriş Yapıldı",
        RezervasyonDurumu.Tamamlandi => "Tamamlandı",
        RezervasyonDurumu.IptalEdildi => "İptal Edildi",
        _ => durum.ToString(),
    };

    private static string SinifMetni(OdaSinifi sinif) => sinif switch
    {
        OdaSinifi.Standart => "Standart",
        OdaSinifi.Luks => "Lüks",
        OdaSinifi.Suit => "Suit",
        _ => sinif.ToString(),
    };

    private static string ManzaraMetni(ManzaraTipi manzara) => manzara switch
    {
        ManzaraTipi.Sehir => "Şehir Manzaralı",
        ManzaraTipi.Deniz => "Deniz Manzaralı",
        _ => manzara.ToString(),
    };

    private static string FiyatMetni(decimal tutar)
        => tutar.ToString("N2", CultureInfo.GetCultureInfo("tr-TR"));
}
