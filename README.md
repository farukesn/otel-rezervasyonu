# Otel Rezervasyonu

![Testler](https://github.com/farukesn/otel-rezervasyonu/actions/workflows/test.yml/badge.svg)

Bu konsol uygulaması; otel odalarının (*Standart, Lüks, Suit* ve *Şehir / Deniz Manzaralı*), misafir kayıtlarının, tarih ve kapasite uygunluğunun, dinamik fiyatlandırma kurallarının ve konaklama süreçlerinin (*rezervasyon, giriş, çıkış, iptal*) yönetimini sağlar.

**Alan:** Otel Rezervasyonu · **Geliştiren:** Faruk Esen

İleri Programlama I (C# · .NET 10) dersinin dönem projesi olarak geliştirildi.

## Temel İş Kuralları

1. **Oda ve Bakım Kuralı:** Aynı oda numarasıyla ikinci bir oda tanımlanamaz; onaylanmış veya devam eden aktif konaklaması bulunan bir oda bakıma alınamaz (iptal edilmiş veya tamamlanmış geçmiş kayıtlar bakıma engel oluşturmaz).
2. **Misafir Tekilliği ve Listeleme Kuralı:** Aynı kimlik/pasaport numarası (*büyük-küçük harf duyarsız*) veya aynı telefon numarası ile mükerrer misafir kaydı açılamaz; kayıtlı misafirler Türkçe alfabetik sırayla listelenir ve rezervasyonlar yalnızca kayıtlı misafirler adına oluşturulur.
3. **Müsaitlik, Kapasite ve Dinamik Fiyatlandırma Kuralı:** Bakımdaki odaya, oda kapasitesini aşan kişi sayısına veya mevcut aktif rezervasyonla tarih aralığı kesişen taleplere (*aynı gün çıkış-giriş hariç*) rezervasyon yapılamaz; konaklama tutarı oda sınıfı (*Standart, Lüks, Suit*), manzara (*Şehir, Deniz*) ve konaklama gece sayısına göre desen eşlemeyle hesaplanır.

## Çalıştırma

.NET 10 SDK gerekir (`dotnet --version`).

```bash
dotnet run --project src/Uygulama
```

Testler:

```bash
dotnet test
```

## Örnek kullanım

```text
=== Otel Rezervasyon Sistemi ===
1) Oda Ekle
2) Odaları Listele
3) Oda Bakım Durumu Değiştir
4) Misafir Kaydet
5) Misafirleri Listele
6) Müsait Oda Ara
7) Rezervasyon Oluştur
8) Giriş / Çıkış / İptal İşlemleri
9) Raporlar
0) Çıkış
Seçiminiz: 7

Oda No: 204
Misafir Kimlik No: 12345678901
Kişi Sayısı: 2
Giriş Tarihi (yyyy-AA-gg): 2026-12-15
Çıkış Tarihi (yyyy-AA-gg): 2026-12-19
[UYARI] Seçilen tarihlerde aktif oda doluluk oranı %80 eşiğini aştı!
Rezervasyon oluşturuldu: #RZ-1001 | Oda 204 (Lüks, Deniz Manzaralı) | 4 Gece | Toplam: 12.160,00 TL
```

## Mimari

| Proje | Sorumluluk |
| ----- | ---------- |
| `src/Cekirdek` | Kayıt tipleri (`Oda`, `Misafir`, `Rezervasyon`), ayar modeli (`OtelAyarlari`), iş servisleri, fiyatlandırma kuralları, `DolulukEsigiAsildi` olayı, LINQ raporları, `IDepo<T>` ve `Sonuc<T>` |
| `src/Altyapi` | `IDepo<T>` arayüzünün JSON dosya sistemi gerçekleştirmesi (`JsonDepo<T>`) ve `DepoAyarlari` |
| `src/Uygulama` | Konsol menüsü (`Menu`), bağımlılık enjeksiyonu bileşim kökü (`Program.cs`) ve `appsettings.json` |
| `tests/Testler` | Bellek içi sahte depo ve sahte saat (`TimeProvider`) ile izole xUnit birim testleri |

`Cekirdek` katmanında üç temel servis yer alır: `OdaServisi` oda tanımlama, listeleme ve bakım durumu işlemlerini; `MisafirServisi` misafir kaydı açma, mükerrer kimlik/telefon denetimi ve misafir listeleme işlemlerini; `RezervasyonServisi` ise tarih/kapasite çakışma kontrolünü, oda sınıfı (*Standart, Lüks, Suit*), manzara (*Şehir, Deniz*) ve konaklama süresine bağlı desen eşlemeli fiyat hesabını, konaklama durum geçişlerini ve raporları yürütür. Servisler dış dünyaya doğrudan bağlanmaz; `IDepo<T>`, `TimeProvider`, `IOptions<OtelAyarlari>` ve `ILogger<T>` bağımlılıklarını kurucularından alır.

Hata yönetiminde programcı ve ham girdi hataları ile olağan iş kuralı ihlalleri birbirinden ayrılmıştır. `null` veya boş metinler ile sıfır/negatif kapasite ve ücret gibi geçersiz argümanlar metot başında koruma cümleleriyle (`ArgumentException` ailesi) reddedilir. Buna karşılık aynı oda numarasının zaten kayıtlı olması, odanın bakımda olması, tarih çakışması, kapasite aşımı veya geçersiz durum geçişi gibi olağan iş akışı durumlarında istisna fırlatılmaz; başarısızlık nedeni `Sonuc<T>` (`Basarili<T>` / `Hatali<T>`) ile değer olarak döndürülür.

## Yapay zekâ kullanımı

Bu projede yapay zekâ araçlarını nasıl kullandığım [`YAPAY-ZEKA.md`](YAPAY-ZEKA.md) dosyasında.
