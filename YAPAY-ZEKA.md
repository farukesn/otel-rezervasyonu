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

## Değişiklik isteği

Son teslimden sonra reponuza bir **issue** açılacak ve sizden bir değişiklik
istenecek. O değişikliği yaparken kullandığınız yapay zekâ adımlarını da bu
tabloya ekleyin ve pull request açıklamasında bu bölüme bağlantı verin.
