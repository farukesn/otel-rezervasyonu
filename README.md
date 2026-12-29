# Otel Rezervasyonu

![Testler](https://github.com/farukesn/otel-rezervasyonu/actions/workflows/test.yml/badge.svg)

Bu konsol uygulaması; otel odalarının (*Standart, Lüks, Suit* ve *Şehir / Deniz Manzaralı*), misafir kayıtlarının, tarih ve kapasite uygunluğunun, desen eşlemeli dinamik fiyatlandırma kurallarının, konaklama süreçlerinin (*rezervasyon, giriş, çıkış, iptal*) ve LINQ raporlarının yönetimini sağlar.

**Alan:** Otel Rezervasyonu · **Geliştiren:** Faruk Esen

İleri Programlama I (C# · .NET 10) dersinin dönem projesi olarak geliştirildi.

## Temel İş Kuralları

1. **Oda ve Bakım Kuralı:** Aynı oda numarasıyla ikinci bir oda tanımlanamaz; onaylanmış veya devam eden aktif konaklaması bulunan bir oda bakıma alınamaz (iptal edilmiş veya tamamlanmış geçmiş kayıtlar bakıma engel oluşturmaz).
2. **Misafir Tekilliği ve Listeleme Kuralı:** Aynı kimlik/pasaport numarası (*büyük-küçük harf duyarsız*) veya aynı telefon numarası ile mükerrer misafir kaydı açılamaz; kayıtlı misafirler Türkçe alfabetik sırayla listelenir ve rezervasyonlar yalnızca kayıtlı misafirler adına oluşturulur.
3. **Müsaitlik, Kapasite, Fiyatlandırma ve Eşzamanlılık Kuralı:** Bakımdaki odaya, oda kapasitesini aşan kişi sayısına, `appsettings.json`'daki süre sınırlarını aşan tarihlere veya mevcut aktif rezervasyonla tarih aralığı kesişen taleplere (*aynı gün çıkış-giriş hariç*) rezervasyon yapılamaz; konaklama tutarı oda sınıfı, manzara ve gece sayısına göre `switch` desen eşlemesiyle hesaplanır, doluluk eşiği aşıldığında `DolulukEsigiAsildi` olayı tetiklenir ve eşzamanlı isteklerde yarış durumu `SemaphoreSlim(1, 1)` ile engellenir.

## Çalıştırma

.NET 10 SDK gerekir (`dotnet --version`). İlk çalıştırmada depolar boşsa başlangıç örnek verileri otomatik oluşturulur.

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
8) Rezervasyonları Listele
9) Giriş / Çıkış / İptal İşlemleri
10) Raporlar
0) Çıkış
Seçiminiz: 7
Oda Numarası: 102
Misafir Kimlik / Pasaport No: 12345678901
Kişi Sayısı: 2
Giriş Tarihi (yyyy-AA-gg): 2026-12-31
Çıkış Tarihi (yyyy-AA-gg): 2027-01-03
[UYARI] Seçilen tarihlerde aktif oda doluluk oranı %80 (4/5 oda) ile %80 eşiğini aştı!
Rezervasyon oluşturuldu: #RZ-1006 | Oda 102 | Misafir: 12345678901 | 2026-12-31 -> 2027-01-03 (3 Gece) | Toplam: 6.156,00 TL

=== Otel Rezervasyon Sistemi ===
...
Seçiminiz: 10
Rapor Seçimi: 1) Oda Sınıfı ve Manzaraya Göre Gelir Özeti  2) Günlük Giriş / Çıkış Listesi
Seçiminiz: 1
--- Oda Sınıfı ve Manzaraya Göre Gelir Özeti ---
Suit | Deniz Manzaralı | Rezervasyon: 1 | Toplam Gece: 3 | Gelir: 19.950,00 TL
Standart | Deniz Manzaralı | Rezervasyon: 2 | Toplam Gece: 6 | Gelir: 12.312,00 TL
Lüks | Deniz Manzaralı | Rezervasyon: 1 | Toplam Gece: 4 | Gelir: 12.160,00 TL
Lüks | Şehir Manzaralı | Rezervasyon: 1 | Toplam Gece: 3 | Gelir: 8.464,50 TL
Standart | Şehir Manzaralı | Rezervasyon: 1 | Toplam Gece: 2 | Gelir: 3.000,00 TL
```

## Mimari

| Proje | Sorumluluk |
| ----- | ---------- |
| `src/Cekirdek` | Kayıt tipleri (`Oda`, `Misafir`, `Rezervasyon`, `RaporModelleri`, `DolulukUyarisi`), ayar modeli (`OtelAyarlari`), `FiyatHesaplayici`, `TarihDenetleyicisi`, iş servisleri (`OdaServisi`, `MisafirServisi`, `RezervasyonServisi`), `DolulukEsigiAsildi` olayı, LINQ raporları, `IDepo<T>` ve `Sonuc<T>` |
| `src/Altyapi` | `IDepo<T>` arayüzünün JSON dosya sistemi gerçekleştirmesi (`JsonDepo<T>`) ve `DepoAyarlari` |
| `src/Uygulama` | Konsol menüsü (`Menu`), ilk çalıştırma örnek veri yükleyicisi (`OrnekVeriYukleyici`), bağımlılık enjeksiyonu bileşim kökü (`Program.cs`) ve `appsettings.json` |
| `tests/Testler` | Bellek içi sahte depolar (`BellekDepo<T>`, `GecikmeliBellekDepo<T>`) ve sahte saat (`SahteSaat : TimeProvider`) ile izole xUnit birim testleri |

`Cekirdek` katmanında sorumluluklar odaklanmış bileşenlere ayrılmıştır: `OdaServisi` oda tanımlama, sıralı listeleme ve aktif rezervasyon kontrolüyle bakım işlemlerini; `MisafirServisi` mükerrer kimlik/telefon denetimi ve Türkçe kültür sıralamalı misafir listelemeyi; `TarihDenetleyicisi` `TimeProvider` ve `IOptions<OtelAyarlari>` üzerinden konaklama tarih sınırlarını; `FiyatHesaplayici` özellik ve ilişkisel desen eşleme (`switch`) ile katsayı ve indirim hesabını; `RezervasyonServisi` ise rezervasyon oluşturma, durum geçişleri (*giriş, çıkış, iptal*), `DolulukEsigiAsildi` olayı, `SemaphoreSlim(1, 1)` eşzamanlılık koruması ve üç LINQ raporunu (*filtreli müsait oda arama, sınıf/manzara bazlı gelir gruplama özeti, günlük giriş-çıkış hareketleri*) yürütür.

Hata yönetiminde programcı ve ham girdi hataları ile olağan iş kuralı ihlalleri birbirinden ayrılmıştır. `null` veya boş metinler, sıfır/negatif kapasite ve ücret veya hatalı yapılandırma değerleri metot ve kurucu başlarında koruma cümleleriyle (`ArgumentException` ailesi) reddedilir. Buna karşılık aynı oda numarasının kayıtlı olması, odanın bakımda olması, tarih çakışması, kapasite aşımı veya geçersiz durum geçişi gibi beklenen iş kurallarında istisna fırlatılmaz; başarısızlık nedeni `Sonuc<T>` (`Basarili<T>` / `Hatali<T>`) ile değer olarak döndürülür, konsol tarih okumasında ise Try kalıbı kullanılır.

## Yapay zekâ kullanımı

Bu projede yapay zekâ araçlarını nasıl kullandığım [`YAPAY-ZEKA.md`](YAPAY-ZEKA.md) dosyasında.
