# Yeri öneri sıralaması — Model B

Akış: AI yalnızca isteği yapılandırır → repository doğrulanmış adayları getirir →
`YeriRecommendationService` zorunlu filtreleri uygular ve kullanıcı geçmişini toplar →
`YeriRankingService` alt puanları üretir → `SmartRecommendationScoringService` hesaplar/sıralar.

## Sabit ağırlıklar

| Ölçüt | Ağırlık | Gerçek veriden alt puan (0–100) |
|---|---:|---|
| Kampanya | %40 | Yayında, tarih/saat aralığında aktif kampanya varsa 100; yoksa 0. Bu, indirim büyüklüğü değil kampanya bulunabilirliği göstergesidir. |
| Mesafe | %25 | `100 × (1 − clamp(km / aramaYarıçapı, 0, 1))`. Koordinatlar yoksa bilinmiyor. Yarıçapsız aramada ölçek 25 km. Kuş uçuşudur. |
| Kullanıcı tercihleri | %20 | Kayıtlı tercih kategorisi eşleşirse 100. Aksi durumda en fazla 10 ziyaret üzerinden işletme ziyaretleri `10 × adet`, kategori geçmişi `7,5 × adet`; ikisinin büyüğü. Geçmiş yoksa bilinmiyor. |
| İşletme puanı | %15 | En az 3 onaylı, analiz edilmiş yorumun 0–10 ortalaması × 10. Her yorumun son analizindeki geçerli boyutların ortalaması alınır; ardından yorumlar eşit ağırlıkla ortalanır. Ham analiz yanıtı olmayan kayıtlar kullanılmaz. |

Eski `BusinessAIScores` tablosundaki örnek/sabit toplamlar kullanılmaz.
Menü bütçesi, kategori, ürün, açık olma ve yalnız kampanyalı koşulları puan bonusu değil,
önce uygulanan filtrelerdir. Tarih/saat Türkiye saat dilimindedir.

## Eksik veri ve sıralama

- Bilinmeyen ölçüte 0 veya varsayılan yüksek puan atanmaz; ağırlığı diğerlerine aktarılmaz.
- Kapsam %100 ise kesin toplam verilir. Değilse toplam `null`, bilinen katkılar alt sınır,
  alt sınır + eksik ağırlık üst sınırdır.
- Model B'nin mevcut dengeli sıralama kuralı: önce tam verili sonuçlar; sonra kesin
  toplam/alt sınır; eşitlikte veri kapsamı ve işletme kimliği.
- Açık “en yakın” isteği mesafeye göre sıralanır; koordinatı bilinmeyen sonuçlar katılmaz.
- Plus abonelik organik puanı değiştirmez.
- API `scoreBreakdown` alanı ve sonuç kartındaki açılır açıklama aynı hesaplamayı gösterir.
- “Başka yerler” önceki sonuçları dışlar; takip aramaları önceki bütçe ve diğer filtreleri korur.

## Kontroller

```sh
dotnet run --project tests/YeriConversationChecks
node --test tests/yeri-scoring-rendering.test.js tests/campaign-rendering.test.js
```

Yerel yapılandırılmış SQL Server üzerinde yalnızca okuma yapan kontrol:

```sh
dotnet run --project tests/YeriConversationChecks -- --live
```
