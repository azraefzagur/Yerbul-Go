# Phase 2B Entegrasyon Raporu

**Tarih:** 14 Aralık 2026
**Durum:** **PARTIAL** — çalıştırılan testler geçti; aşağıda listelenen kabul maddeleri henüz doğrulanmadı. Phase 2C başlamadı.

## İzolasyon ve yöntem

- Son tam tekrar koşusu, yeni `YerbulDB_IntegrationTest_20261214_184644` SQL Server veritabanında yapıldı. Migration 005 atlandı; diğer numaralı migration dosyaları ve mevcut `tests/e2e/Setup` kullanıldı.
- Yönetici, iki işletme sahibi, iki müşteri ve anonim ziyaretçi için ayrı Chromium bağlamları oluşturuldu. Gerçek form, modal ve düğmeler kullanıldı; SQL kayıtları ve ilgili API cevapları karşılaştırıldı.
- Uygulama `artifacts/phase2b-publish-YerbulDB_IntegrationTest_20261214_184644` çalışma dizininden çalıştı. Yüklemeler yalnızca bu yayın dizininin `wwwroot/uploads` altına yazıldı. Her yeni koşu için ayrı yayın dizini kullanılır. Görseller ve PDF sentetiktir; dış menü bağlantısı `https://example.com/synthetic-menu` idi.
- Operasyonel `YerbulDB` için yalnızca başlangıç ve bitiş sayıları okundu: **6 işletme, 14 kullanıcı → 6 işletme, 14 kullanıcı**. Operasyonel kayıt, migration ve yükleme değiştirilmedi. Git commit, push, reset, clean, stash veya branch değişimi yapılmadı; arşiv silmeleri korunuyor.
- API cevabı tek başına tarayıcı kanıtı sayılmadı. Ayrıntılı makine kanıtı `tests/e2e/results/phase2b-*.json`, sentetik ekran görüntüleri aynı dizindeki PNG dosyalarındadır. `phase2b-fixture.json` test kimlik bilgileri içerdiğinden git tarafından yok sayılır; rapora eklenmedi.

## Kabul sonuçları

| # | Akış ve beklenen sonuç | Gerçek sonuç / durum | Veritabanı | API | Tarayıcı | Hata, düzeltme, tekrar test | Görsel kanıt |
|---|---|---|---|---|---|---|---|
| 1 | Menü: kategori ve ürünler oluşturulur, düzenlenir, silinir; ilişkiler korunur. | **FIXED_AND_RETESTED / PARTIAL**: Coffee, Desserts, Cold Drinks ve dört ürün oluşturuldu; Latte 120→150→150,50 TRY, görsel değiştirme, Cheesecake silme, kategori adı düzenleme ve dolu kategoriyi silme denendi. Kategori sıralama arayüzü yok. | `MenuCategories`, `MenuItems`, ondalıklı fiyat, açıklama, görsel yolu ve ilişki doğrulandı. | Sahip menü API'si ve silme koruması doğrulandı. | Dashboard formu, görsel yükleme/değiştirme, son ürünler ve yenileme doğrulandı. | Kategori düzenleme erişimi ve ondalıklı fiyat bağlama hatası düzeltildi; ilk başarısız senaryolar tekrar geçti. | `phase2b-menu-dashboard.png`, `phase2b-menu-category-edited.png`, `phase2b-menu-decimal-owner.png` |
| 2 | Müşteri detayında doğru kategori, ürün, fiyat, görsel ve Türkçe metin görünür. | **FIXED_AND_RETESTED**: ürünler ve Latte'nin `150,50 ₺` fiyatı yenilemeden sonra göründü; Business B kamu API'si boş, detay ekranında A ürünü yok. | Ürünler doğru işletmeye bağlı. | Açık menü endpoint'i dört, silme sonrası üç ürün verdi; B menüsü boş. | Müşteri detayında eski/yeni ürün görselleri `naturalWidth > 0` ve Türkçe açıklama doğrulandı. | Ürün görseli detay HTML'ine yazılmıyordu; eklendi. Ondalıklı fiyat biçimi düzeltildi. | `phase2b-menu-customer-before.png`, `phase2b-menu-customer-after-price.png`, `phase2b-menu-decimal-customer.png` |
| 3 | PDF, çoklu fotoğraf ve URL kaynakları gerçek upload ile kaydedilir; durum doğru gösterilir. | **FIXED_AND_RETESTED**: PDF, iki PNG ve URL kaynak olarak kaydedildi; listelendi ve biri silindi. Kaynaktan yapılandırılmış ürün çıkarımı Phase 7'ye aittir; müşteri tarafında kaynak gösterimi doğrulanmadı. | Dört `MenuSources` kaydı ve silme doğrulandı. | Multipart, GET, DELETE ve dosya erişimi 200. | Form, liste ve silme düğmesi doğrulandı. | Önceden kaynak `active` işaretleniyor, arayüz otomatik çıkarım vaat ediyor ve hata cevaplarını başarı gösterebiliyordu. `pending` durumu, açık kaynak açıklaması, liste/silme ve HTTP hata denetimi eklendi; tekrar test geçti. | `phase2b-menu-sources.png` |
| 4 | İşletme kampanyayı formdan oluşturur, düzenler, görsel yükler ve siler. | **PASS**: aktif, gelecek, taslak, süresi dolmuş ve kısa aralıklı senaryolar; açıklama düzenleme ve kısa kampanya silme doğrulandı. | `Campaigns` alanları ve görsel yolu doğrulandı. | Sahip API'si, PUT/DELETE ve kamu API'si doğrulandı. | Gerçek form, liste, düzenleme ve silme modalları kullanıldı. | İşlevsel hata saptanmadı; testler geçti. | `phase2b-campaigns-owner.png`, `phase2b-campaign-deleted.png` |
| 5 | Yalnızca yayınlanmış ve geçerli kampanya kamuya açılır; Türkiye saati doğru uygulanır. | **PASS**: aktif görünür, taslak/gelecek/süresi dolmuş gizli; SQL saat penceresi şimdi±5 dakika iken görünür, bitiş geçmişe çekilince gizli. Kafeler filtresi gösterdi, Restoranlar filtresi gizledi. | Tarih, saat, durum alanları doğrulandı. | Kamu kampanya listesi iki durum için kontrol edildi. | Müşteri kampanya sayfası, kategori filtreleri ve görseli doğrulandı. | Geçmiş tarih UI tarafından engellendiği yerde yalnızca izole SQL fixture kullanıldı. | `phase2b-campaigns-public.png` |
| 6 | Kampanya modalından **Haritada Göster** doğru işaretçiye gider. | **PASS**: modal kapandı, kaydırma açıldı, ana sayfa haritasında doğru işletme seçildi. İşaretçi yinelemesi bu testte sayılmadı; Phase 2A.1 marker regresyonu ayrıca geçti. | İlgili işletme ID'si eşleşti. | Kampanya `businessId` doğrulandı. | Gerçek düğme ve harita durumu doğrulandı. | İşlevsel hata saptanmadı. | `phase2b-campaign-modal.png` |
| 7 | **İşletmeye Git** doğru işletme detayını ve menüyü açar. | **PASS**: URL'deki ID ve Latte menüsü doğrulandı. | Kampanya–işletme ilişkisi doğrulandı. | Kamu kampanya DTO'su doğrulandı. | Gerçek modal düğmesi kullanıldı. | İşlevsel hata saptanmadı. | `phase2b-campaign-business-navigation.png` |
| 8 | İşletme favorisi hesaba bağlı kalır; farklı müşteri görmez. | **FIXED_AND_RETESTED / PARTIAL**: detay, harita popup'ı, kategori, arama ve profil girişleri; ikinci bağlam, yenileme, hesap değiştirme, açık eski kayıt aktarımı ve ağ hatası geçti. Yeri kartı dış AI sağlayıcısı olmadan doğrulanmadı. | Tek `Favorites` ilişkisi ve müşteri izolasyonu doğrulandı. | SQL destekli favori listesi, pasif işletmeye 404 ve ağ hatasında değişmeyen kayıt doğrulandı. | Beş giriş noktası ve boş durum gerçek tarayıcıda kullanıldı. | Arama sonucu kartında kaydetme bağlantısı eksikti; düğme eklendi ve tekrar test geçti. | `phase2b-favorite-map-popup.png`, `phase2b-favorite-search.png`, `phase2b-favorite-legacy-before.png`, `phase2b-favorite-failure.png` |
| 9 | Kampanya favorisi kaydedilir, profilde listelenir, hesaplar arasında izole edilir. | **FIXED_AND_RETESTED**: müşteri kartı/profil kaydetme-kaldırma, SQL, yenileme, ikinci bağlam, B izolasyonu ve profil kartından harita/işletme navigasyonu geçti; yayından kaldırılınca görünmez, silinince ilişki ve kart temizlenir. | `Favorites.CampaignId` doğru, yinelenen kayıt yok; silme ilişkileri temizledi. | Kaydetme, listeleme, silme API'leri doğrulandı. | Kart, modal ve profil eylemleri gerçek tarayıcıda kullanıldı; silinmiş kartta JS hatası yok. | API ve profil listesi vardı ama kaydetme düğmesi yoktu; kart/modal düğmesi ve durum eşitlemesi eklendi, tekrar test geçti. | `phase2b-social-campaign-saved.png`, `phase2b-profile-saved-campaign.png`, `phase2b-profile-campaign-empty.png`, `phase2b-deleted-favorite-profile.png` |
| 10 | Müşteriler takip eder/bırakır; ilişki ve sayım doğru kalır. | **PASS**: A ve B takip etti, A bıraktı, son sayı 1 ve B ilişkisi korundu; yinelenen POST sayı artırmadı, anonim POST 401 ve pasif işletmeye POST 404. | `BusinessFollows` sayıları doğrulandı. | Takip, liste ve sahip sayacı API'si karşılaştırıldı. | Detay düğmesi, takip profili ve profil navigasyonu kullanıldı. | Yeni kusur saptanmadı. | `phase2b-social-business-detail.png`, `phase2b-following-profile.png` |
| 11 | Sahip takipçi sayacı gerçek ilişkilere eşittir. | **PASS**: 0→1→2→1 API/SQL akışı doğrulandı; Business B sayacı 0. | Gerçek ilişki sayısı doğrulandı. | `/api/businesses/me/follower-count` eşleşti. | Sahip dashboard'unda sayaç alanı mevcut; A için değişim sırasında canlı yeniden çizim zamanlaması ayrıca ölçülmedi. | Sabit sayaç bulunmadı. | `phase2b-business-b-dashboard.png` |
| 12 | Ziyaret kaydı doğru müşteri/işletme için tutulur ve 24 saat kuralına uyar. | **FIXED_AND_RETESTED**: tekrar ziyaret 24 saat içinde sayılmadı; izole geçmiş zaman fixture sonrası ikinci kayıt oluştu. | `UserBusinessVisits` A=2, B=1; müşteri B=0. | Kayıt ve geçmiş API'si doğrulandı; pasif işletmeye artık 404. | Detay **Buraya gittim** düğmesi kullanıldı. | Pasif işletmeye ziyaret kaydı kabul ediliyordu; görünür işletme kontrolü eklendi ve tekrar test geçti. | `phase2b-social-business-detail.png` |
| 13 | Sık gidilenler ziyaret sayısına göre sıralanır. | **FIXED_AND_RETESTED**: A(2) sonra B(1); pasif B listeden çıkarıldı. | Gruplama sayıları doğrulandı. | `/api/visits/frequent` sırası doğrulandı. | Ana sayfa sık gidilenler modalı açıldı. | Depo sorgusu pasif işletmeleri göstermeye devam ediyordu; görünürlük filtresi eklendi, tekrar test geçti. | `phase2b-frequent-places.png` |
| 14 | Rota adı, iki durak ve sıra kalıcı olur; hesaplar ayrılır. | **PARTIAL**: gerçek editörle A→B rota kaydedildi, profilden açıldı, ikinci bağlamda bulundu, silindi; B müşterisi boştu. Pasif durak editörde **Artık kullanılamıyor** olarak göründü ve yeniden kaydetme engellendi. Harici yönlendirme sağlayıcısı doğrulanmadı. | `SavedRoutes` ve sıralı `SavedRouteStops` doğrulandı. | GET/POST/DELETE ve pasif durak DTO'su doğrulandı. | Editör, liste, silme ve pasif durak uyarısı kullanıldı. | Yeni kusur saptanmadı. | `phase2b-saved-route.png`, `phase2b-route-unavailable.png` |
| 15 | Sahip dashboard sayıları gerçek SQL verisidir. | **FIXED_AND_RETESTED / PARTIAL**: takipçi ve kaydedilme sayısı gerçek ve hesaplara özgü; kampanya sayıları sahip API'sinden hesaplanıyor, profil doluluğu gerçek alanlardan türetiliyor. Genel görüntülenme, günlük grafik ve kampanya görüntülenmesi `—`; ziyaret sayacı yok. | A/B favori ve takip sayıları SQL ile eşleşti. | Yeni `/api/businesses/me/saved-count` ve takipçi API'si karşılaştırıldı. | A/B dashboard sayaçları doğrulandı. | Kaydedilme kartı SQL verisi varken `—` gösteriyordu; gerçek sayaç bağlandı ve tekrar test geçti. Görüntülenme olayı uydurulmadı. | `phase2b-dashboard-a-stats.png`, `phase2b-dashboard-b-stats.png` |
| 16 | Aynı tarayıcıda A'dan B'ye geçince hesap verisi taşınmaz. | **PASS / PARTIAL**: B müşteri A'nın işletme/kampanya favorisini, rotasını, ziyaretini ve premium durumunu devralmadı; B'nin kendi takip ilişkisi kaldı. İşletme B, A'nın menü/kampanya/takipçilerini görmedi. A hesabına gerçek premium ataması yapılmadığından premium pozitif→negatif geçişi doğrulanmadı. | Kullanıcı ve işletme ilişkileri ayrı. | Hesap API'leri karşılaştırıldı. | Gerçek çıkış düğmesi ve aynı Chromium bağlamında yeniden giriş kullanıldı. | Yeni kusur saptanmadı. | `phase2b-customer-b-profile.png`, `phase2b-business-b-dashboard.png` |

## Düzeltmelerin kök nedeni

1. Müşteri menü HTML'i ürün `ImageUrl` alanını kullanmıyordu. Ürün görseli güvenli URL ile eklendi; önce başarısız olan Playwright kontrolü geçti.
2. Menü kaynağı kayıt sırasında `active` yazılıyor ve otomatik işlenmiş izlenimi veriliyordu. İşleyici bulunmadığından durum `pending` oldu; API durumu döndürüyor, dashboard kaynakları listeliyor/siliyor ve başarısız HTTP cevapları başarı gösterilmiyor.
3. Kampanya favorisi POST/DELETE ve profil listesi mevcuttu, ancak müşteri kampanya kartından kaydetme bağlantısı yoktu. Kart/modal düğmesi mevcut tasarıma eklendi; SQL ve ikinci bağlam testi geçti.
4. Ziyaret endpoint'i pasif/onaysız işletmeyi denetlemiyor, sık gidilenler sorgusu pasif işletmeyi içerebiliyordu. Görünürlük denetimi ve sorgu filtresi eklendi; özgün durum tekrar edilip düzeltme doğrulandı.
5. Kategori düzenleme formu vardı, dashboard'da ona açılan düğme yoktu. Küçük düzenleme düğmesi eklendi; düzenleme ve geri alma tarayıcıdan geçti.
6. Arama sonucu kartı işletme favorisi düğmesini göstermiyordu. Mevcut kartın bağlantı ve favori eylemleri ayrıldı; arama, kategori, harita, detay ve profil arasında aynı SQL durumu tekrar test edildi.
7. Dashboard **Kaydedilme** kartı veri varken `—` gösteriyordu. İşletme sahibine özgü SQL sayacı eklendi; iki işletmenin API ve ekran değerleri karşılaştırıldı.
8. Menü fiyat alanı `type=number` üzerinden `150.50` gönderiyordu; Türkçe kültürlü form bağlama bunu binlik ayırıcı kabul edip SQL'e `15050` yazıyordu. POST/PUT fiyatı noktalı ondalık biçimde açıkça çözümleyip en çok iki basamakla doğruluyor. Dashboard ve müşteri menüsü `150,50 ₺` gösteriyor. Eski yanlış kayıt yalnızca izole test veritabanındaydı; tarayıcı, API ve SQL tekrar testi geçti.

## Ekran görüntüsü yolları

Bu fazın sentetik görüntülerinin tam yolları:

```text
tests/e2e/results/phase2b-admin-approved.png
tests/e2e/results/phase2b-business-b-dashboard.png
tests/e2e/results/phase2b-campaign-business-navigation.png
tests/e2e/results/phase2b-campaign-deleted.png
tests/e2e/results/phase2b-campaign-modal.png
tests/e2e/results/phase2b-campaigns-owner.png
tests/e2e/results/phase2b-campaigns-public.png
tests/e2e/results/phase2b-customer-b-profile.png
tests/e2e/results/phase2b-dashboard-a-stats.png
tests/e2e/results/phase2b-dashboard-b-stats.png
tests/e2e/results/phase2b-deleted-favorite-profile.png
tests/e2e/results/phase2b-favorite-failure.png
tests/e2e/results/phase2b-favorite-legacy-before.png
tests/e2e/results/phase2b-favorite-map-popup.png
tests/e2e/results/phase2b-favorite-search.png
tests/e2e/results/phase2b-following-profile.png
tests/e2e/results/phase2b-frequent-places.png
tests/e2e/results/phase2b-menu-category-edited.png
tests/e2e/results/phase2b-menu-customer-after-price.png
tests/e2e/results/phase2b-menu-customer-before.png
tests/e2e/results/phase2b-menu-decimal-customer.png
tests/e2e/results/phase2b-menu-decimal-owner.png
tests/e2e/results/phase2b-menu-dashboard.png
tests/e2e/results/phase2b-menu-sources.png
tests/e2e/results/phase2b-profile-campaign-empty.png
tests/e2e/results/phase2b-profile-saved-campaign.png
tests/e2e/results/phase2b-route-unavailable.png
tests/e2e/results/phase2b-saved-route.png
tests/e2e/results/phase2b-social-business-detail.png
tests/e2e/results/phase2b-social-campaign-saved.png
```

## Regresyon ve derleme

| Çalıştırıcı | Test / sonuç |
|---|---:|
| YeriConversationChecks | 48 / 48 PASS |
| CampaignPublicationChecks | 1 / 1 PASS |
| GlobalExceptionMiddlewareChecks | 1 / 1 PASS |
| BackendStabilityChecks | 16 / 16 PASS |
| `node --test tests/*.test.js` | 19 / 19 PASS |
| Phase 2A E2E | 10 / 10 PASS |
| Phase 2A.1 E2E | 3 / 3 PASS |
| Yeni Phase 2B E2E | 18 / 18 PASS |
| **Toplam** | **116 / 116 PASS** |

`dotnet build Yerbul.Web/Yerbul.Web.csproj -c Release --nologo` **0 uyarı, 0 hata**; son kodun geçici Release publish'i başarılı. Depodaki `YerBulGo.sln` şu anda proje içermediğinden çözüm dosyasını build etmek doğrulama sağlamaz; web proje dosyası doğrudan derlendi. `node --check Yerbul.Web/wwwroot/js/app.js` ve değiştirilen kaynaklar için `git diff --check` geçti. Önceki temiz koşuda Phase 2A.1 marker testi sabit 1,8 saniyelik bekleme nedeniyle aralıklı başarısız oldu; işaretçinin görünür alana gerçekten girmesini bekleyen koşulla test düzeltildi ve son temiz koşu **31/31 tarayıcı testi** geçti. Bu bir test zamanlama hatasıydı; uygulamanın harita davranışı değiştirilmedi. Arama kartına favori düğmesi eklenince eski görsel test seçicisi yeni HTML'e uyarlandı.

## Yeniden çalıştırma

Kök dizinde, SQL Server ve Playwright/Chromium kurulu iken:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tests/e2e/run-phase2b.ps1
dotnet run --project tests/YeriConversationChecks/YeriConversationChecks.csproj -c Release
dotnet run --project tests/CampaignPublicationChecks/CampaignPublicationChecks.csproj -c Release
dotnet run --project tests/GlobalExceptionMiddlewareChecks/GlobalExceptionMiddlewareChecks.csproj -c Release
dotnet run --project tests/BackendStabilityChecks/BackendStabilityChecks.csproj -c Release
node --test tests/*.test.js
dotnet build Yerbul.Web/Yerbul.Web.csproj -c Release --nologo
dotnet publish Yerbul.Web/Yerbul.Web.csproj -c Release -o artifacts/phase2b-publish --nologo
```

Betik taze `YerbulDB_IntegrationTest_*` veritabanı oluşturur, mevcut adı reddeder, veritabanına özel yayın/yükleme dizininde uygulamayı gizli pencerede başlatır, 31 tarayıcı testini sıralı çalıştırır, uygulamayı durdurur ve süreç ortam değişkenlerini geri yükler. Kök dizin ve çalışma dizini yönetimi dahildir. Tekil Phase 2B test dosyaları `BASE_URL`, `TEST_DB` ve `tests/e2e/results/phase2b-fixture.json` ile çalışır; bazı senaryolar önceki Phase 2B sentetik durumunu gerektirdiği için bağımsız **dosya** olarak çalıştırılabilir, sıfırdan bağımsız fixture kurmaz. Tam tekrar için betik kullanılmalıdır.

## Dosyalar

**Bu fazda değiştirilen uygulama dosyaları:** `Yerbul.Web/wwwroot/js/app.js`, `Yerbul.Application/Services/MenuService.cs`, `Yerbul.Web/Controllers/Api/MenuController.cs`, `Yerbul.Web/Controllers/Api/VisitsController.cs`, `Yerbul.Web/Controllers/Api/BusinessesController.cs`, `Yerbul.Infrastructure/Repositories/Repositories.cs`.

**Eklenen dosyalar:** `tests/e2e/phase2b-fixture.mjs`, `tests/e2e/helpers/phase2b.mjs`, `tests/e2e/run-phase2b.ps1`, `tests/e2e/scenarios/phase2b-menu.spec.mjs`, `phase2b-menu-decimal.spec.mjs`, `phase2b-menu-sources.spec.mjs`, `phase2b-menu-categories.spec.mjs`, `phase2b-campaigns.spec.mjs`, `phase2b-campaign-edit.spec.mjs`, `phase2b-campaign-time.spec.mjs`, `phase2b-campaign-deleted-favorite.spec.mjs`, `phase2b-profile-campaign.spec.mjs`, `phase2b-social.spec.mjs`, `phase2b-favorite-entries.spec.mjs`, `phase2b-favorite-legacy.spec.mjs`, `phase2b-follow-edges.spec.mjs`, `phase2b-dashboard-stats.spec.mjs`, `phase2b-routes.spec.mjs`, `phase2b-route-unavailable.spec.mjs`, `phase2b-availability.spec.mjs`, `phase2b-account-switch.spec.mjs` (son on sekiz dosya `tests/e2e/scenarios/` altındadır) ve bu rapor. **Güncellenen mevcut test:** `tests/e2e/scenarios/visual-integration.spec.mjs`. Test çıktıları `tests/e2e/results/` altında git tarafından yok sayılan dosyalardır.

## Kalan doğrulama ve dış servis sınırları

- Menü kategori sıralama arayüzü mevcut değil. Yeri öneri kartından favori eylemi yerel AI sağlayıcısı kapalıyken doğrulanmadı.
- Genel/günlük görüntülenme için mevcut olay toplama sistemi yok. İlgili dashboard `—` yer tutucularını veri uydurarak sayıya çevirmedik. Ziyaret sayısı dashboard'da henüz gösterilmiyor; pozitif premium hesaptan normal hesaba geçiş de test edilmedi.
- Harici menü URL'sinin erişilebilirliği, harici rota sağlayıcısının yol geometrisi ve gerçek dış harita döşemeleri bu fazda doğrulanmadı. Menü kaynağından AI ürün çıkarımı Phase 7 kapsamındadır. Geocoding/harita davranışı Phase 2A.1 regresyonunda izole test yöntemiyle geçti.
