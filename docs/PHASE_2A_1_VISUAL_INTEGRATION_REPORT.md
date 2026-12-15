# Phase 2A.1 — Görsel entegrasyon raporu

**Tarih:** 14 Aralık 2026 · **Durum:** Phase 2A.1 tamamlandı; Phase 2B başlatılmadı.

## Ortam ve sınırlar

- Uygulama, `artifacts/phase2a1-publish/` dizinine Release olarak yayımlandı ve **çalışma dizini de bu yayın dizini** olacak şekilde `http://localhost:5721` üzerinde çalıştırıldı. Böylece `/uploads/` dosyaları yalnızca `artifacts/phase2a1-publish/wwwroot/uploads/` altına yazıldı; kaynak ağacındaki operasyonel yüklemelere yazılmadı.
- Tüm yazma işlemleri `YerbulDB_IntegrationTest_20261214_151737` veritabanına yapıldı. Yirmi migration uygulandı; `005_seed_demo_businesses.sql` atlandı. Test kodu `YerbulDB_IntegrationTest_` öneki olmadan çalışmayı reddediyor. Operasyonel `YerbulDB` son okuma sayıları önceki rapordaki değerlerle aynı: **6 işletme, 14 kullanıcı**.
- Playwright 1.47.2 ve gerçek Chromium kullanıldı. Harita için gerçek MapLibre ve uygulamanın kendi işaretçi oluşturma kodu çalıştı. OpenFreeMap taban haritası bu koşuda erişilebildi. Kayıt geocoding çağrıları, dış sağlayıcıya tekrar tekrar istek atmamak için yalnızca Playwright ağ yönlendirmesinde deterministik yanıtlarla sınandı; üretim geocoding kodu değiştirilmedi.
- Ekran görüntülerinde yalnızca sentetik test işletmeleri ve renkli sentetik görseller var. Görüntüler `tests/e2e/results/` altında ve git tarafından yok sayılıyor.

## Kabul ölçütleri

| Alan | Durum | Kanıt / kesin sınır |
|---|---|---|
| MapLibre yüklenmesi ve harita boyutu | **BROWSER VERIFIED** | `map.loaded() === true`; harita alanı 933 × 710 px. |
| Onaylı işletmenin gerçek işaretçisi | **BROWSER VERIFIED, VISUALLY VERIFIED** | `Marker` nesnesi aktif `mapInstance` üzerinde; `data-business-id=1`, `getLngLat() = (32.82, 39.91)`, tek işaretçi. Odaklandıktan sonra işaretçi harita görünümünün içindeydi. `v1-marker.png`. |
| Tıklama, açılır kart, ad ve detay ID'si | **BROWSER VERIFIED, VISUALLY VERIFIED** | İşaretçiye gerçek tıklama; açılır kartta doğru ad; Detay düğmesi `/business-detail?id=1` yoluna geçti. `v1-popup.png`. |
| Tam yenileme olmadan yeni onay | **FIXED AND RETESTED** | Yönetici gerçek arayüzde onayladı; açık müşteri haritası aynı MapLibre nesnesinde yeni ID 9 işaretçisini **8.795 saniyede** aldı. Test boyunca harita merkezi `29.001, 41.045`, zoom `12.5`, kategori `all` korundu; tek işaretçi vardı. Önceki koşularda yaklaşık 10–11 saniye ölçüldü. Varsayılan yenileme aralığı 15 saniye. `v2-approved-open-map.png`. |
| Sekme değiştirip geri dönme | **PARTIAL** | Headless Chromium'da ikinci sekme öne alındığında ilk sayfa `visibilityState=visible` kaldı; `focus` ve `visibilitychange` olayı oluşmadı. Bu nedenle gerçek sekme dönüşü olayı bu ortamda ölçülemedi. Ayrı bir tarayıcı olayı gönderimi mevcut `focus` işleyicisinin yeniden veri çektiğini doğruladı. Pasif 15 saniyelik yenileme bu sınıra rağmen işaretçiyi getiriyor. |
| Kategori değiştirme, sayfadan çıkıp dönme, yenileme | **BROWSER VERIFIED** | Alakasız kategori gizledi; Kafeler ve Tümü geri getirdi. Tekrar filtrelemede tek işaretçi kaldı. Kategori sayfasına gidip dönme ve tam sayfa yenilemesi de işaretçiyi getirdi. |
| Tarayıcıdan işletme kaydı | **DATABASE VERIFIED, BROWSER VERIFIED, VISUALLY VERIFIED** | Hesap türü, kategori, Ankara/Çankaya, vergi ili/dairesi ve açık adres formda seçildi. Kayıt haritası açıldı; pin fare ile sürüklendi. ID 9 SQL kaydı önce `IsApproved=0` idi; açık müşteri haritasında onaydan önce yoktu. Kayıt arayüzünde mahalle seçimi bulunmadığı için bu alt madde uygulanabilir değil. `v2-registration-pin.png`. |
| “Adresi tekrar bul” | **BROWSER VERIFIED** | Düğme `type=button` ve kayıt isteği tetiklemedi; işlem süresince devre dışı ve “Adres aranıyor” durumunda. Gerçek adres alanı isteğe aktarıldı. Başarısız test yanıtında `(32.854, 39.921)` pini korundu; sonraki başarılı yanıtta `32.857` boylamına taşındı. Sürükleme sonrası `(32.857268, 39.920856)` veritabanına kaydedildi. Kayıt isteği yalnızca son gönderimde bir kez yapıldı. **Dış geocoding sağlayıcısının canlı başarısı UNVERIFIED.** |
| Panelden konum güncelleme | **DATABASE VERIFIED, API VERIFIED, BROWSER VERIFIED, VISUALLY VERIFIED** | İşletme sahibi panelde pini sürükledi; SQL ve public API yeni koordinatı `(32.859628, 39.919704)` döndürdü. Açık müşteri haritası tam yenileme olmadan aynı ID için tek işaretçiyi yeni noktada gösterdi; odak yeni noktayı kullandı. `v3-location-before.png`, `v3-location-after.png`. |
| Logo yükleme ve değiştirme | **DATABASE VERIFIED, API VERIFIED, BROWSER VERIFIED, VISUALLY VERIFIED** | Panelden iki gerçek multipart POST, ikisi de 200; benzersiz `/uploads/*.png` yolları SQL'de. Ayrı yayın dizininde dosyalar var. Panel, müşteri detayı ve arama kartında `naturalWidth=64`; yenileme ve değiştirme sonrası yeni yol/görsel göründü. |
| Kapak görseli yükleme ve değiştirme | **FIXED AND RETESTED, DATABASE VERIFIED, BROWSER VERIFIED, VISUALLY VERIFIED** | Mevcut API `cover` tipini kabul ediyordu fakat panelde kapak seçicisi yoktu. Panel seçicisi/önizlemesi eklendi. İki gerçek multipart POST 200; yollar SQL'de, dosyalar izole yayın dizininde. Müşteri detayında kapak CSS arka planı yeni yola geçti; yeni görüntü `Image.decode()` ve `naturalWidth=120` ile yüklendi. |
| Görsel önbelleği ve müşteri ekranları | **BROWSER VERIFIED** | İlk ve değiştirilmiş görsellerden sonra müşteri detay sayfası yenilendi. Yeni benzersiz dosya yolları ve yüklü görüntü boyutları doğrulandı. Arama sonucundaki logo yüklendi ve karta tıklama doğru detay ID'sini açtı. Detaydaki “Haritada Göster” doğru işaretçiye döndü. Harita açılır kartında logo alanı mevcut olmadığı için burada logo gösterimi uygulanabilir değil. `v4-customer-images-before.png`, `v4-customer-images-after.png`, `v4-search-result.png`, `v4-search-focus-map.png`. |

### Doğrulanan düzeltmeler

1. **Açık haritada pasif senkronizasyon eksikti.** Önceki davranış yalnızca `focus`, `visibilitychange` veya kullanıcı filtresiyle veri çekiyordu. `app.js` içine görünür harita için varsayılan 15 saniyelik yenileme, devam eden otomatik isteği birleştiren koruma ve seçili/rota işletmesini güncel satırla eşleme eklendi. Aralık `index.html` içindeki `map-sync-interval-ms` meta değeriyle ayarlanabilir, en az 5 saniyedir. Harita yeniden oluşturulmadan merkez, zoom ve kategori korundu. Açık haritada onay ve konum taşıma tekrar sınandı.
2. **Kapak yükleme panelden yapılamıyordu.** Backend multipart uç noktası vardı; panel yalnızca logo seçtiriyordu. Aynı panel bölümüne kapak seçici/önizleme ve mevcut uç noktaya `type=cover` gönderimi eklendi. Yükleme, yenileme, değiştirme ve müşteri ekranları tekrar sınandı.

Kimlik doğrulama, CSRF, veritabanı şeması ve üretim harita yapılandırması değiştirilmedi. Geocoding başarısı için testte kullanılan yönlendirme yalnızca Playwright bağlamındadır.

## Regresyon ve yayın sonuçları

| Çalıştırma | Sonuç |
|---|---|
| Mevcut Phase 2A iş yaşam döngüsü | 10/10 PASS |
| Yeni gerçek tarayıcı senaryoları | 3/3 PASS; her senaryo birden çok kabul ölçütünü kapsıyor |
| `YeriConversationChecks` | 48 PASS |
| `CampaignPublicationChecks` | PASS |
| `GlobalExceptionMiddlewareChecks` | PASS |
| `BackendStabilityChecks` | 16 PASS |
| `node --test tests/*.test.js` | 19/19 PASS |
| Release build | 0 uyarı, 0 hata |
| Geçici Release publish | PASS: `artifacts/phase2a1-publish/` |

## Ekran görüntüsü yolları

`tests/e2e/results/v1-marker.png`, `tests/e2e/results/v1-popup.png`,
`tests/e2e/results/v2-registration-pin.png`, `tests/e2e/results/v2-approved-open-map.png`,
`tests/e2e/results/v3-location-before.png`, `tests/e2e/results/v3-location-after.png`,
`tests/e2e/results/v4-upload-preview.png`, `tests/e2e/results/v4-customer-images-before.png`,
`tests/e2e/results/v4-customer-images-after.png`, `tests/e2e/results/v4-search-result.png`,
`tests/e2e/results/v4-search-focus-map.png`.

Makinece okunabilir ölçümler: `tests/e2e/results/visual-integration.json`. Bütün ekran görüntüleri sentetik verilerden üretildi.

## Kök dizinden yeniden çalıştırma

Bu komutlar `C:\Users\Azra\YerBulGo` kökünden, PowerShell ile çalışır. Yeni bir veritabanı adı kullanın. Mevcut operasyonel veritabanı ve kaynak yüklemeler hedef alınmaz.

```powershell
$db = 'YerbulDB_IntegrationTest_' + (Get-Date -Format 'yyyyMMdd_HHmmss')
New-Item -ItemType Directory -Force tests/e2e/results | Out-Null
Set-Content tests/e2e/results/phase2a1-db.txt $db
sqlcmd -S localhost -E -C -I -b -Q "CREATE DATABASE [$db]"
if ($LASTEXITCODE -ne 0) { throw 'Test veritabanı oluşturulamadı' }
Get-ChildItem database -Filter '*.sql' |
  Where-Object { $_.Name -match '^\d{3}_' -and $_.Name -notmatch '^005_' } |
  Sort-Object Name | ForEach-Object {
    sqlcmd -S localhost -E -C -I -b -d $db -i $_.FullName | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Migration başarısız: $($_.Name)" }
  }
dotnet run --project tests/e2e/Setup/Setup.csproj -c Release -- "Server=localhost;Database=$db;Trusted_Connection=True;Encrypt=False;TrustServerCertificate=True"
dotnet publish Yerbul.Web/Yerbul.Web.csproj -c Release -o artifacts/phase2a1-publish
npm ci --prefix tests/e2e
Push-Location tests/e2e
try { npx playwright install chromium } finally { Pop-Location }
```

İkinci PowerShell terminalini de kök dizinde açın. Yayın dizinine geçmek önemlidir; yüklemelerin çalışma dizini burasıdır. Bu terminalde uygulama çalışırken ilk terminaldeki testleri çalıştırın.

```powershell
$repo = (Get-Location).Path
$db = Get-Content (Join-Path $repo 'tests/e2e/results/phase2a1-db.txt')
$env:ConnectionStrings__DefaultConnection = "Server=localhost;Database=$db;Trusted_Connection=True;Encrypt=False;TrustServerCertificate=True"
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ASPNETCORE_URLS = 'http://localhost:5721'
$env:AI__Provider = 'Ollama'
$env:Ollama__Endpoint = 'http://127.0.0.1:65535'
$env:Ollama__TimeoutSeconds = '2'
$env:AuthRateLimiting__LoginPerMinutePerIp = '60'
$env:AuthRateLimiting__RegisterPerMinutePerIp = '60'
Push-Location (Join-Path $repo 'artifacts/phase2a1-publish')
try { dotnet Yerbul.Web.dll }
finally {
  Pop-Location
  'ConnectionStrings__DefaultConnection','ASPNETCORE_ENVIRONMENT','ASPNETCORE_URLS',
  'AI__Provider','Ollama__Endpoint','Ollama__TimeoutSeconds',
  'AuthRateLimiting__LoginPerMinutePerIp','AuthRateLimiting__RegisterPerMinutePerIp' |
    ForEach-Object { Remove-Item "Env:$_" -ErrorAction SilentlyContinue }
}
```

İlk terminalde (`$db` değişkeninin tanımlı olduğu kök dizinde) testleri çalıştırın:

```powershell
$env:BASE_URL = 'http://localhost:5721'
$env:TEST_DB = $db
$env:TEST_UPLOAD_ROOT = (Join-Path (Get-Location).Path 'artifacts/phase2a1-publish/wwwroot/uploads')
try {
  node --test tests/e2e/scenarios/business-lifecycle.spec.mjs
  if ($LASTEXITCODE -ne 0) { throw 'Phase 2A testleri başarısız' }
  node --test tests/e2e/scenarios/visual-integration.spec.mjs
  if ($LASTEXITCODE -ne 0) { throw 'Phase 2A.1 testleri başarısız' }
} finally {
  'BASE_URL','TEST_DB','TEST_UPLOAD_ROOT' |
    ForEach-Object { Remove-Item "Env:$_" -ErrorAction SilentlyContinue }
}
```

İkinci terminalde `Ctrl+C` uygulamayı kapatır ve `finally` bloğu ortam değişkenlerini temizler. Birinci terminal kök dizinde kalır. Ayrı uygulama yayın dizini özellikle gerekli; `wwwroot/uploads` kaynağında test dosyası oluşturulmamalıdır.

## Kalan sınırlar

- Canlı dış geocoding sağlayıcısının sonucu **UNVERIFIED**; deterministik test yönlendirmesi yalnızca tarayıcı form davranışını kanıtlar. OpenFreeMap döşemeleri ise bu koşuda gerçekten yüklendi.
- Headless Chromium sekme değiştirmede `hidden`/`focus` üretmediği için sekmeye dönüşün gerçek zamanlaması **PARTIAL**. Mevcut işleyici ayrı olay gönderimiyle doğrulandı; pasif yenileme gerçek sekme olayına bağlı değildir.
- Harita açılır kartı logo göstermiyor; mevcut tasarımda bu yüzey için logo kabul ölçütü uygulanabilir değil. Yeri AI ile harita etkileşimi bu fazda uçtan uca çalıştırılmadı.
