# Phase 2B.1 ve 2C entegrasyon raporu

## Kapsam ve güvenlik

Çalışma, yerel çalışma ağacındaki kod üzerinden yürütüldü. Testler yalnızca `YerbulDB_IntegrationTest_*` adlı yeni SQL Server veritabanlarında ve veritabanına özel geçici Release yayın dizinlerinde çalıştırıldı. Operasyonel `YerbulDB` üzerinde migration veya veri değişikliği yapılmadı; operasyonel yüklemelere dokunulmadı. Operasyonel veritabanındaki salt okunur son kontrol **6 işletme, 14 kullanıcı** gösterdi; önceki rapordaki sayılarla aynı. Commit, push, reset, clean, stash ve dal değişimi yapılmadı. Yerel Ollama modeli `qwen3:4b` kullanıldı; ücretli yapay zekâ servisi kullanılmadı.

## Sonuçlar

| İşlev | Durum | Doğrulanan sonuç ve sınır |
|---|---|---|
| Menü kategori sıralaması | FIXED_AND_RETESTED | İşletme panelinde sürükle bırak ve erişilebilir yukarı/aşağı düğmeleri eklendi. Bir sürükle bırak hareketi, düğmeyle geri alma, Türkçe/İngilizce/Arapça denetim etiketleri, SQL `SortOrder`, müşteri menüsü, yenileme ve tekrar giriş doğrulandı. Yinelenen ve başka işletmeye ait kategori dizileri reddedildi. |
| Yeri öneri favorileri | PARTIAL | Sohbet arama kartından kaydetme/çıkarma SQL `Favorites` kaydıyla doğrulandı; bu bağlantı FIXED_AND_RETESTED. Diğer kart türlerine aynı SQL destekli düğme bağlandı. Tüm kart türleri, anonim kullanım ve oturum değişimi için ayrı uçtan uca senaryo çalıştırılmadı. |
| İşletme profil görüntüleme analitiği | FIXED_AND_RETESTED | Müşteri ve anonim detay açılışı SQL `BusinessViews` tablosuna kaydoluyor. 30 dakikalık varsayılan tekrar önleme, işletme sahibinin hariç tutulması, sahip bazlı API ve panel sayacı tarayıcı/SQL ile doğrulandı. API kayıtlı ve anonim tekil izleyicileri ayrı sayıyor; panelde toplam görüntüleme gösteriliyor. |
| Gerçek Ollama bağlantısı | PASS | Yerel `qwen3:4b` modeline uygulama UI → `/api/chat` → Ollama yolundan istek gönderildi; sentetik SQL işletme kimlikleriyle yanıtlar doğrulandı. |
| Türkçe konuşma senaryoları | PARTIAL | İstenen 14 istemin tamamı gerçek modelle gönderildi ve HTTP 200 alındı. Arama, kampanya, bütçe, market, eczane ve rota eylemleri görüldü. Karşılaştırma/konum odağı bazı takiplerde yapılandırılmış kart yerine doğrulanmış metin veya “bu sırada işletme yok” döndü; bütün çok turlu beklentiler karşılanmış sayılmıyor. |
| Bütçe filtresi | PASS | 200 TL yemek isteminde ekonomik işletme geldi, pahalı restoran elendi; doğrulama SQL kontrollü fiyatlarla yapıldı. Aylık profil bütçesi ziyaret başı fiyat sınırı olarak kullanılmıyor. |
| Konum filtresi | PARTIAL | Ankara koordinatı, 500 m market ve yakın eczane istemi gerçek model/SQL ile doğrulandı. Harita odağı bir kart düğmesinden doğrulandı; tüm konum değişimi ve izin reddi senaryoları çalıştırılmadı. |
| Kampanya farkındalığı | PARTIAL | Aktif kampanyalı kafe sonuçta, süresi bitmiş kampanyalı işletme kampanya sonucunun dışında kaldı. Sohbet açıkken kampanyanın oluşturulması/bitirilmesi yaşam döngüsü ayrıca sınanmadı. |
| Menü fiyatı farkındalığı | PARTIAL | Bütçe filtresi veritabanındaki ürün fiyatını kullandı. Sohbet açıkken fiyat değiştirip yeni öneri yanıtını doğrulayan senaryo çalıştırılmadı. |
| Onay senkronizasyonu | PARTIAL | Bekleyen/reddedilen/pasif sentetik işletme kimlikleri önerilerde dışlandı. Sohbet sürerken onaydan sonra yeniden öneriye girme senaryosu ayrı koşulmadı. |
| Yapay zekâ olgusal doğruluk | PARTIAL | Yapılandırılmış sonuç kimlikleri onaylı/aktif SQL işletmeleriyle karşılaştırıldı; bütçe ve kampanya uygunluğu sınandı. Serbest metindeki bütün adres, saat, hizmet, puan ve mesafeler için kapsamlı kaynak eşlemesi yapılmadı. |
| Harita ve sohbet senkronizasyonu | PARTIAL | Öneri kartı hover işaretçiyi vurguladı, hover kalkınca durum düzeldi; karttan `Haritada Göster` doğru işletmeyi seçti. Periyodik 15 saniye yenileme mevcut regresyonda korundu. Mobil dokunma eşdeğeri, çoklu karşılaştırma ve açık rota sırasında yenileme ayrı sınanmadı. |
| Kullanıcı tercihleri | PARTIAL | İki müşteri hesabının tercihleri UI/SQL üzerinden bağımsız kaydedildi ve yenilemede korundu. `preferredCategories` sıralamaya giriyor; aylık bütçe, sessizlik, Wi-Fi ve açık oturma tercihlerinin tamamı öneri sıralamasına bağlı değil. |
| Mevcut premium yaşam döngüsü | PARTIAL | Kullanıcı Premium ve İşletme Plus başvurusu/admin onayı, SQL aboneliği ve yenilemeden sonra rozet; iki hesap için ret; Kullanıcı Premium bitişinde yetki/rozet kaybı doğrulandı. İptal ve İşletme Plus bitişi ayrıca sınanmadı. Ödeme yapılmadı. |
| Hesaplar arası izolasyon | PARTIAL | Tercihler ve premium yetkileri müşteri/işletme hesapları arasında ayrı; sahip analitiği başka işletmenin görüntülemelerini göstermiyor. Aynı tarayıcıda A’dan çıkış, B ile giriş sonrası tüm sohbet kartları/konum/rota geçmişinin temizliği için tam senaryo çalıştırılmadı. |
| Kalan oturum sorunları | FIXED_AND_RETESTED | F-SESSION-01 için mevcut JWT’nin pasif hesaptan sonraki istekte 401 vermesi doğrulandı. Parola veya e-posta değişiminden sonra tüm oturumları düşüren SecurityStamp altyapısı hâlâ yok; ayrı çalışma gerektiriyor. |

## Doğrulama yöntemi ve kanıtlar

Menü sıralaması ve görüntülenme sayacı tarayıcı → HTTP → SQL → API → panel/müşteri UI zinciriyle doğrulandı. Gerçek Ollama testi 12 kontrollü sentetik işletme türü, Ankara konumu ve 14 Türkçe istem kullandı. Gerçek model testi tek bir `node:test` senaryosudur; 14 istem ayrı test sayısı olarak raporlanmaz. Eksik arayüz veya farklı takip davranışı bulunan satırlar yukarıda `PARTIAL` bırakıldı.

Görsel kanıtlar yalnızca sentetik hesap ve işletme verisi içerir:

- `tests/e2e/results/phase2c-menu-ordered.png`
- `tests/e2e/results/phase2c-menu-public.png`
- `tests/e2e/results/phase2c-profile-view-stats.png`
- `tests/e2e/results/phase2c-customerA-preferences.png`
- `tests/e2e/results/phase2c-customerB-preferences.png`
- `tests/e2e/results/phase2c-user-premium-active.png`
- `tests/e2e/results/phase2c-business-plus-active.png`
- `tests/e2e/results/phase2c-real-ollama-conversation.png`

Makinece okunabilir kanıtlar aynı dizindeki `phase2c-ordering.json`, `phase2c-profile-views.json`, `phase2c-preferences.json`, `phase2c-premium.json`, `phase2c-business-plus.json`, `phase2c-premium-rejections.json`, `phase2c-session.json`, `phase2c-dataset.json` ve `phase2c-real-ollama.json` dosyalarıdır. Dizinin mevcut Git yok sayma kuralı geçerlidir; kanıtlar yerel çalışma alanındadır.

## Doğrulanan hatalar ve düzeltmeler

1. Menüde kategori sıralama arayüzü ve kalıcı yeniden sıralama API’si yoktu. İşletme sahipliğini ve kategori kümesini doğrulayan, işlem içinde `SortOrder` güncelleyen uç nokta ile panel kontrolleri eklendi; SQL ve müşteri menüsü tekrar sınandı.
2. Bazı Yeri kartları favori düğmesini göstermiyordu; kartlara mevcut SQL favori hizmetine bağlanan kontrol eklendi. Yeni kartlarda hover dinleyicisi de bağlanmadığı için harita vurgusu çalışmıyordu; tekrar bağlama güvenli biçimde düzeltildi.
3. İşletme panelindeki profil görüntüleme metriği gerçek ziyaret kaydına bağlı değildi. Mevcut `BusinessViews` tablosuna anonim izleyici anahtarı eklenerek gerçek sayaç bağlandı; fiziksel ziyaretlerden ayrı tutuldu. Ham IP ve parmak izi kullanılmadı.
4. Model, açık işletme keşif ve `200 TL` bütçe gibi istemlerde zaman zaman filtreleri atlıyordu. Açık kategori/keşif, bütçe, açık şimdi ve metre yarıçapı uygulama tarafında doğrulandı. Modelin verdiği işletme kayıtları doğrudan kabul edilmedi.
5. F-SESSION-01: Hesap pasifleştirildikten sonra mevcut JWT geçerli kalıyordu. Token doğrulama sırasında hesap aktifliği denetleniyor; eski token ile istek 401 ve mevcut 16 backend stabilite testi yeniden geçti.
6. Kategori taşıma denetimlerinin İngilizce/Arapça etiketleri bağlanırken, ilk düzenlemede çeviri nesnesi fonksiyon kapsamına alınmadığı için kategori paneli çizilmedi. Tarayıcı tekrar testinde hata yakalandı; `window.yerbulI18n` bağlandı ve aynı senaryo yeniden çalıştırıldı.

## Migration ve yapılandırma

`database/022_business_view_analytics.sql`, var olan `BusinessViews` tablosuna nullable `AnonymousViewerKey VARBINARY(32)` ve tekrar önleme indeksi ekler. Yalnızca yalıtılmış entegrasyon veritabanlarına uygulandı. Operasyonel ortama ayrıca planlanıp uygulanmalıdır. `Analytics:BusinessViewDeduplicationMinutes` varsayılanı 30 dakikadır ve 1–1440 dakika aralığına sınırlandırılır. Anonim görüntülemeler rastgele günlük çerezin SHA-256 özetiyle ilişkilendirilir; ham IP tutulmaz.

## Test koşuları

| Koşucu | Test sayısı | Sonuç |
|---|---:|---|
| Phase 2A tarayıcı | 10 | PASS |
| Phase 2A.1 tarayıcı | 3 | PASS |
| Phase 2B tarayıcı | 18 | PASS |
| YeriConversationChecks | 48 | PASS |
| CampaignPublicationChecks | 1 | PASS |
| GlobalExceptionMiddlewareChecks | 1 | PASS |
| BackendStabilityChecks | 16 | PASS |
| JavaScript `node --test tests/*.test.js` | 19 | PASS |
| Phase 2C deterministik tarayıcı | 7 | PASS |
| Phase 2C gerçek Ollama tarayıcı | 1 (14 istem) | PASS; çok turlu kapsam PARTIAL |
| **Toplam** | **124** | **Kod/test koşusu başarılı; kabul kapsamı kısmi** |

Temiz uçtan uca koşunun veritabanı `YerbulDB_IntegrationTest_20261214_202540` idi. Release derleme ve geçici Release publish başarılı. Mevcut `ReviewsController` ve `CategoriesController` kaynaklarından beş derleyici uyarısı görüldü. Yerel Ollama erişimi gerçek test için gereklidir; harici rota/jeokodlama sağlayıcıları ve ücretli AI bu fazda sınanmadı.

Çeviri etiketleri düzeltildikten sonra aynı yalıtılmış veritabanında `-SkipBaseline` ile yeni **8/8** tarayıcı testi yeniden geçti; bu ikinci koşu temel 116 testi tekrar çalıştırmadı. Böylece son kaynak üzerinde yeni testler ve geçici Release publish doğrulandı. `node --check Yerbul.Web/wwwroot/js/app.js`, üç JSON çeviri dosyasının ayrıştırılması ve `git diff --check` de geçti.

Depo kökünden tekrarlama:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tests/e2e/run-phase2c.ps1
```

Bu komut yeni `YerbulDB_IntegrationTest_*` veritabanı oluşturur, etkin bağlantıyı doğrular, yüklemeleri geçici yayın dizininde tutar, temel 116 testi ve yeni 8 testi çalıştırır, yalnızca kendi başlattığı uygulamayı durdurur ve süreç ortam değişkenlerini geri yükler. Ollama hazır değilse bağımsız deterministik testler için `-SkipRealOllama` kullanılabilir; bu koşu gerçek AI kanıtı sayılmaz. Var olan yalıtılmış veritabanında yalnızca yeni testleri yinelemek için `-SkipBaseline -DatabaseName YerbulDB_IntegrationTest_<ad>` kullanılabilir; eşleşen yerel Phase 2B fixture dosyası gereklidir.

## Bu fazdaki dosyalar

Yeni: `database/022_business_view_analytics.sql`, `Yerbul.Web/Security/AccountActiveValidator.cs`, `tests/e2e/run-phase2c.ps1`, `tests/e2e/phase2c-dataset.mjs`, `tests/e2e/scenarios/phase2c-ordering-views.spec.mjs`, `tests/e2e/scenarios/phase2c-preferences.spec.mjs`, `tests/e2e/scenarios/phase2c-premium.spec.mjs`, `tests/e2e/scenarios/phase2c-session.spec.mjs`, `tests/e2e/scenarios/phase2c-real-ollama.spec.mjs`, bu rapor.

Değiştirilen: `Yerbul.Application/DTOs/Menu/MenuDTOs.cs`, `Yerbul.Application/Services/MenuService.cs`, `Yerbul.Domain/Interfaces/IMenuRepository.cs`, `Yerbul.Infrastructure/Repositories/Repositories.cs`, `Yerbul.Infrastructure/Repositories/YeriRecommendationRepository.cs`, `Yerbul.Web/Controllers/Api/MenuController.cs`, `Yerbul.Web/Controllers/Api/BusinessesController.cs`, `Yerbul.Web/Controllers/Api/ChatController.cs`, `Yerbul.Web/Program.cs`, `Yerbul.Web/wwwroot/js/app.js`, `Yerbul.Web/wwwroot/business-detail.html`, `Yerbul.Web/wwwroot/i18n/tr.json`, `Yerbul.Web/wwwroot/i18n/en.json`, `Yerbul.Web/wwwroot/i18n/ar.json`, `Yerbul.Web/appsettings.example.json`, `tests/BackendStabilityChecks/Program.cs`. Önceden var olan çok sayıda çalışma ağacı değişikliği ve arşivlenmiş dosya silmesi korunmuştur; bu liste yalnızca bu fazda yapılan düzenlemeleri gösterir.

## Açık kalanlar

Tam çok turlu bağlam yönlendirmesi; eski kartın işletme pasifleşince tıklanamaz hâle gelmesi; tüm AI boş/hata/yavaş yanıt durumları; tercih alanlarının tamamının sıralamaya etkisi; sohbet ve konumun aynı tarayıcıda hesap değişiminde temizlenmesi; İşletme Plus bitişi ve abonelik iptali uçtan uca doğrulaması. Bu maddeler `PASS` olarak işaretlenmedi. Phase 2C dışında yeni ürün fazına geçilmedi.
