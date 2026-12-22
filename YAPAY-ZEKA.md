# Yapay Zekâ Kullanım Günlüğü

Bu projede yapay zekâ araçlarını kullanmanız serbesttir. Bu dosya, onları
**nasıl** kullandığınızı gösterir: ne istediniz, ne aldınız, neyi kabul
ettiniz, neyi düzelttiniz ya da reddettiniz ve doğru olduğundan nasıl emin
oldunuz.

İyi bir kayıt kısa ve dürüsttür. "Hepsini yapay zekâ yazdı, çalıştı" bir
kayıt değildir; "testim kırıldı, nedeni şuydu, şöyle düzelttim" bir
kayıttır. **Reddettiğiniz ya da düzelttiğiniz öneriler, kabul ettiklerinizden
daha değerlidir.**

Her önemli adımda (yeni bir servis, bir hata, bir tasarım kararı) tabloya
bir satır ekleyin. Commit'lerinizle aynı gün yazın; sonradan hatırlamak zordur.

| Tarih | Araç | Ne istedim | Ne aldım | Ne yaptım: kabul / düzelttim / reddettim, neden | Nasıl doğruladım |
| ----- | ---- | ---------- | -------- | ----------------------------------------------- | ---------------- |
| 04.12 | Antigravity | Otel rezervasyonu alanı için kayıt tipleri (`Oda`, `Misafir`, `Rezervasyon`), kurallar ve ilk model testlerinin tasarlanması | İlk öneride yalnızca `Oda` ve `Rezervasyon` vardı ve oda tipi tek boyutluydu (*Tek Kişilik / Çift Kişilik / Suit*) | **Düzelttim:** Misafirlerin ayrıca listelenebilmesi için `Misafir` ayrı bir `record` yapıldı; odalarda kapasite sayısal tutularak fiyatı etkileyen `OdaSinifi` (*Standart, Lüks, Suit*) ve `ManzaraTipi` (*Şehir, Deniz*) ayrı `enum` özelliklerine bölündü; kuruculara koruma cümleleri eklendi | `dotnet test` ile değer eşitliği, `with` değiştirilemezliği, sınır koruma cümleleri ve `JsonDepo<Oda>` okuma/yazma testlerinin tamamı geçti |
| 06.12 | Antigravity | `OdaServisi` (oda ekleme, listeleme, bakım durumu değiştirme), DI kaydı (`Program.cs`), konsol menü adımları ve servis birim testleri | `IDepo<Oda>` ve `IDepo<Rezervasyon>` alan `OdaServisi`, `BellekDepo<T>` sahte deposu, `Menu` oda ekranları ve `OdaServisiTestleri` | **Kabul ettim ve incelttim:** Bakıma alma kuralında tüm rezervasyonlar yerine yalnızca `Onaylandi` ve `GirisYapildi` durumundakilerin engel oluşturmasını, `IptalEdildi`/`Tamamlandi` kayıtların engel olmamasını sağladım; menüdeki ücret okumasında Türkçe kültürde `12.5 -> 125` hatasını önlemek için `InvariantCulture` dönüşümü kullandım | `dotnet build --no-incremental` sıfır uyarıyla derlendi; `BellekDepo<T>` üzerinde çalışan 11 yeni servis testi dahil tüm `dotnet test` senaryoları geçti |
| 08.12 | Antigravity | `MisafirServisi` (kayıt, listeleme, kimlik ile arama), DI/menü bağlantısı, birim testleri ve ara teslim öncesi `README.md` iş kuralları netleştirmesi | `IDepo<Misafir>` kullanan `MisafirServisi`, menüde 4 ve 5. adımlar, `MisafirServisiTestleri` | **Kabul ettim ve kültür ayrımı ekledim:** Pasaport/kimlik eşleşmesinde makine verisi olduğu için `OrdinalIgnoreCase`, misafir ad-soyad listelemesinde ise Türkçe karakterlerin (`Ç`, `Ş`, `İ`) doğru sıralanması için `tr-TR` kültür karşılaştırıcısı kullanıldı | `dotnet build --no-incremental` 0 uyarı verdi; Türkçe sıralama ve büyük/küçük harf duyarsız mükerrer pasaport testleri dahil tüm testler geçti |
| 15.12 | Antigravity | Oda sınıfı, manzara tipi ve gece sayısına göre desen eşlemeli (`switch`) fiyatlandırma motoru ve sınır durumu testleri | Özellik ve ilişkisel desen kullanan `FiyatHesaplayici`, menüde gecelik net ücret gösterimi ve `FiyatHesaplayiciTestleri` | **Kabul ettim:** Durum tutmayan saf hesaplama sınıfı olduğu için `CA1822` uyarısı üretmemesi adına `static` tasarlandı; `switch` kolları `CS8510` kuralına uygun olarak özelden genele sıralandı | `dotnet build --no-incremental` 0 uyarı; 6 sınıf-manzara kombinasyonu ve 1, 2, 3, 6, 7, 10 gece sınırlarını sınayan 18 yeni test senaryosu geçti |
| 17.12 | Antigravity | `OtelAyarlari` (`appsettings.json` / `IOptions`), `TimeProvider` kaydı, `TarihDenetleyicisi` ve `SahteSaat` ile sınır tarih testleri | `OtelAyarlari`, `TarihDenetleyicisi`, `Program.cs` DI kayıtları, `SahteSaat` ve `TarihDenetleyicisiTestleri` | **Kabul ettim ve CI güvencesi ekledim:** Farklı saat dilimli CI sunucuları ile yerel ortam arasında gün kayması olmaması için `GetUtcNow().UtcDateTime` kullanıldı; ayrıca bozuk `appsettings.json` değerlerine karşı kurucuya koruma cümleleri eklendi | `dotnet build --no-incremental` 0 uyarı; `SahteSaat.Ilerle` ve sınır ayarlarla yazılan 12 yeni tarih/ayar testi ile konsol DI doğrulaması geçti |
| 17.12 | Antigravity | `RezervasyonServisi` (oluşturma, kapasite, bakım, kayıtlı misafir ve tarih çakışması kuralları), DI/menü bağlantısı ve sınır testleri | Üç `IDepo<T>` ve `TarihDenetleyicisi` kullanan `RezervasyonServisi`, menüde 6 ve 7. adımlar ve `RezervasyonServisiTestleri` | **Kabul ettim ve sınır kuralını doğruladım:** Tarih çakışmasında `<=` yerine yarı açık aralık (`ilkGiris < ikinciCikis && ilkCikis > ikinciGiris`) kullanılarak aynı gün çıkış-giriş serbest bırakıldı; kod üretiminde bellek ayırmamak için `AsSpan(3)` kullanıldı | `dotnet build --no-incremental` 0 uyarı; 5 farklı kesişim senaryosu ve aynı gün çıkış-giriş sınır testi dahil tüm `dotnet test` senaryoları geçti |
| 23.12 | Antigravity | Rezervasyon durum geçişleri (`GirisYapAsync`, `CikisYapAsync`, `IptalEtAsync`), menü entegrasyonu ve geçersiz geçiş testleri | `record` `with` kopyalaması ve `switch` durum makinesi kullanan geçiş metotları, menüde 8. adım ve 13 yeni durum geçiş testi | **Kabul ettim ve kod tekrarını önledim:** Üç geçiş metodunda da depo güncellemesi aynı olduğu için ortak `KaydiGuncelleAsync` yardımcısına alındı; giriş yapılmış konaklamanın iptal edilmesi engellenip çıkışa yönlendirildi | `dotnet build --no-incremental` 0 uyarı; erken/geç Check-in, geçersiz durum geçişleri ve iptal sonrası odanın boşa çıkması dahil 96 testin tamamı geçti |

## Değişiklik isteği

Son teslimden sonra reponuza bir **issue** açılacak ve sizden bir değişiklik
istenecek. O değişikliği yaparken kullandığınız yapay zekâ adımlarını da bu
tabloya ekleyin ve pull request açıklamasında bu bölüme bağlantı verin.
