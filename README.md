# Yerbul Projesi

Bu proje .NET 8 kullanılarak geliştirilmiş bir web uygulamasıdır. Projeyi bilgisayarınızda yerel (local) olarak çalıştırmak için aşağıdaki adımları izleyebilirsiniz.

## Ön Koşullar

- [.NET 8.0 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/8.0) yüklü olmalıdır.
- [SQL Server](https://www.microsoft.com/en-us/sql-server/sql-server-downloads) (Express veya standart sürümü) yüklü ve çalışır durumda olmalıdır.

## 1. Veritabanı Kurulumu

Proje, varsayılan olarak yerel SQL Server kurulumunuza (`.`) bağlanır ve `YerbulDB` isimli bir veritabanı arar. Veritabanını oluşturmak için:

1. SQL Server Management Studio (SSMS) veya Azure Data Studio gibi bir araç açın ve yerel sunucunuza (`.`) bağlanın.
2. `YerbulDB` adında yeni bir boş veritabanı oluşturun:
   ```sql
   CREATE DATABASE YerbulDB;
   ```
3. Projenin ana dizinindeki `database` klasöründe bulunan SQL dosyalarını **sırasıyla** `YerbulDB` veritabanı üzerinde çalıştırın:
   - `database/001_create_tables.sql`
   - `database/002_seed_data.sql`
   - `database/003_seed_locations.sql`
   - `database/004_add_lat_lon.sql`
   - `database/006_deactivate_categories.sql`
   - `database/007_add_tax_offices.sql`
   - `database/008_add_profile_avatar.sql`
   - `database/009_add_menu_tables.sql`
   - `database/010_unique_business_owner.sql`
   - `database/011_expand_menu_sources.sql`
   - `database/012_add_campaign_fields.sql`
   - `database/013_create_user_business_visits.sql`
   - `database/014_create_business_follows.sql`
   - `database/015_create_admin_business_decisions.sql`
   - `database/016_create_plus_subscriptions.sql`
   - `database/017_fix_favorites_unique_indexes.sql`
   - `database/018_create_saved_routes.sql`
   - `database/019_business_plus_requests.sql`
   - `database/020_rename_plus_display_name.sql`
   - `database/021_user_premium.sql`
   - `database/022_business_view_analytics.sql`
   - `database/023_create_email_outbox.sql`
   - `database/024_password_reset_and_security_stamp.sql`
   - `database/025_email_verification.sql`

`005_seed_demo_businesses.sql`, `seed_campaigns.sql` ve `fix_*.sql` dosyaları demo/veri düzeltme amaçlıdır; normal sıralı kurulumun parçası değildir. Mevcut veritabanında yalnızca henüz uygulanmamış numaralı migration'ları sırasıyla çalıştırın. `018` kullanıcı rotaları ve duraklarını oluşturur; `019` Premium başvurularını ve iç kodu `plus` olan planı ekler. `020` yalnızca planın görünen adını günceller. `022` işletme profili görüntülenme sayacı için gereklidir; `023` işlemsel e-posta kuyruğunu (`EmailOutbox`) oluşturur ve e-posta bildirimleri bu tablo olmadan gönderilmez (ayrıntılar: `docs/EMAIL_INFRASTRUCTURE.md`).

*(Eğer veritabanı bağlantı cümlenizi değiştirmek isterseniz, `Yerbul.Web/appsettings.json` dosyası içerisindeki `DefaultConnection` ayarını güncelleyebilirsiniz.)*

## 2. Projeyi Çalıştırma

Terminalinizi (Komut İstemcisi veya PowerShell) açın ve aşağıdaki adımları izleyin:

1. Terminalde web projesinin olduğu dizine gidin:
   ```bash
   cd Yerbul.Web
   ```

2. Projeyi derleyip çalıştırmak için şu komutu girin:
   ```bash
   dotnet run
   ```
   *(Eğer kodda değişiklik yaparken anlık yenilenmesini isterseniz `dotnet watch run` kullanabilirsiniz.)*

3. Konsol ekranında projenin hangi adres ve portta çalıştığını göreceksiniz (örneğin: `http://localhost:5000`). Tarayıcınızdan bu adrese giderek projeyi kullanmaya başlayabilirsiniz.

## Docker ile çalıştırma ve dağıtım

`deploy/` klasörü SQL Server, migration'lar, Mailpit ve uygulamayı tek komutla kaldırır (`cd deploy && cp .env.example .env && docker compose up -d --build`). Ayrıntılar, üretim ayarları, ters vekil ve kalıcı volume'lar: [deploy/README.md](deploy/README.md). Yedekleme ve geri yükleme adımları: [docs/BACKUP_RESTORE.md](docs/BACKUP_RESTORE.md).

Sağlık kontrolleri: `GET /health/live` (süreç ayakta mı) ve `GET /health/ready` (SQL Server zorunlu; Ollama ve SMTP sorunları `Degraded` olarak raporlanır, SQL erişilemezse 503).

## Yerel yapılandırma ve secret kurulumu

`Yerbul.Web/appsettings.json` ve diğer yerel `appsettings` varyantları Git'e alınmaz. Yeni bir geliştirme ortamı hazırlarken `Yerbul.Web/appsettings.example.json` dosyasını `Yerbul.Web/appsettings.json` adıyla kopyalayın ve yalnızca yerel kopyadaki placeholder değerleri kendi SQL Server, JWT ve Gemini ayarlarınızla değiştirin.

Gerçek API anahtarlarını, JWT secret değerlerini, parolaları veya bağlantı bilgilerini README'ye ya da izlenen dosyalara yazmayın. İstenirse bu değerler `appsettings.json` yerine .NET User Secrets veya `GeminiSettings__ApiKey`, `JwtSettings__Secret` ve `ConnectionStrings__DefaultConnection` ortam değişkenleri üzerinden de sağlanabilir.

## Yerel Yeri modeli

`AI:Provider` değeri `Ollama` olduğunda uygulama açılırken `Ollama:Model` modelini arka planda yükler. Sohbet, model hazırlanırken bekleme durumunu gösterir. `GET /api/yeri/status` hazır olma durumunu (`warming`, `ready`, `unavailable`) döndürür. Hazırlık ve normal sohbet istekleri modelin bellekte kalması için varsayılan olarak `keep_alive: -1` gönderir. Bu ayarda model, Ollama yeniden başlatılana veya elle boşaltılana kadar bellekte kalabilir.

Yerel yapılandırmada `Ollama:KeepAlive` değerini örneğin `30m` yaparak bellekte kalma süresini değiştirebilirsiniz. `Ollama:WarmupTimeoutSeconds` varsayılan olarak 120, `Ollama:TimeoutSeconds` ise normal istekler için 60 saniyedir. Aynı ayarlar `Ollama__KeepAlive`, `Ollama__WarmupTimeoutSeconds` ve `Ollama__TimeoutSeconds` ortam değişkenleriyle de verilebilir. Hazırlık başarısız olursa uygulama 15 saniyede bir yeniden dener; başarılı olduğunda her 5 dakikada bir modeli kontrol edip gerekirse yeniden yükler.

## Kayıtlı rotalar ve yol güzergâhı

Kayıtlı rotalar için `018_create_saved_routes.sql` migration'ı gerekir. İşletme favorileri mevcut `Favorites` tablosunda tutulur; `017_fix_favorites_unique_indexes.sql` uygulanmış olmalıdır. İki özellik de oturum açmış kullanıcıya bağlıdır.

İşletme Premium akışı için `016_create_plus_subscriptions.sql`, `019_business_plus_requests.sql` ve `020_rename_plus_display_name.sql` gerekir. İşletme sahibi **İşletmem → YerBulGo Premium** bölümünden başvurur. Aktif yönetici `/admin/plus` ekranından başvuruyu onaylayarak 30 günlük Premium üyeliği tanımlar veya gerekçeyle reddeder. Etkin üyelik avatar yanında, işletme kartında ve detayında Premium rozeti gösterir. Bu akış ödeme almaz; Premium organik öneri puanını veya sıralamayı değiştirmez. Abonelik durumu yalnızca `BusinessSubscriptions` kaydından hesaplanır; eski `Businesses.SubscriptionPlan` alanı yetki vermez. İç plan kodu `plus` ve API yolları geriye uyumluluk için korunur.

Araç güzergâhı önizlemesi için kendi OSRM sunucunuzun kök adresini `Routing:OsrmBaseUrl` veya `Routing__OsrmBaseUrl` olarak ayarlayın. Örnek: `https://routing.example.com`. Bu ayar yoksa rota kaydetme ve düzenleme çalışır; haritadaki kesik çizgi yalnızca durak bağlantısıdır. Bu adapter sadece **araç** profilini ve sağlayıcının döndürdüğü süre/mesafeyi gösterir. Yürüyüş süresi hesaplanmaz. Sağlayıcı adresini veya gizli anahtarları istemci koduna yazmayın.

İşletme özellikleri mevcut `Businesses.Amenities` JSON alanında `wifi`, `sockets`, `outdoor`, `accessible`, `pets`, `vegan` anahtarlarıyla saklanır. İşletme profili her özelliği var, yok veya belirtilmemiş olarak kaydeder. Keşif filtreleri ve Yeri yalnızca açıkça `true` olan özellikleri eşleştirir; eski boş alanlar bilinmiyor olarak kalır.

Yeri her mesaj öncesinde tarayıcının verdiği güncel konumu kullanır. İşletme araması ve rota önerisi için konum gereklidir; tarayıcı konum izni vermezse sonuç üretmek yerine izin isteme mesajı gösterilir. Tarayıcı konum API'si güvenli bağlantı veya `localhost` gerektirir.

## Şifre sıfırlama ve oturum iptali

Şifre sıfırlama için `024_password_reset_and_security_stamp.sql` gerekir ve e-posta gönderimi açık olmalıdır (`Email:Enabled=true`, bkz. `docs/EMAIL_INFRASTRUCTURE.md`). E-posta kapalıyken `POST /api/auth/password/forgot` 503 döner.

- Giriş ekranındaki **Şifremi Unuttum** bağlantısı e-posta ister. Yanıt, adres kayıtlı olsun olmasın aynıdır. Hesap başına 15 dakikada en fazla 3 bağlantı üretilir; IP başına sınır `auth-sensitive` rate-limit politikasından gelir.
- E-postadaki bağlantı `/reset-password?token=…` sayfasını açar. Token 32 rastgele bayttır; veritabanında yalnızca SHA-256 özeti tutulur. Bağlantı tek kullanımlıktır ve varsayılan olarak 60 dakika geçerlidir (`PasswordReset:ExpiryMinutes`).
- Şifre sıfırlandığında veya profilden değiştirildiğinde `Users.SecurityStamp` yenilenir. Her JWT bu değeri taşır, bu yüzden diğer tüm oturumlar kapanır; profilden değiştiren tarayıcıya yeni oturum verilir. Her iki durumda da "şifreniz değişti" e-postası kuyruğa alınır.
- `024` uygulanmadan bu kod yayınlanmamalıdır. Yayından önce açılmış oturumlar damga taşımadığı için bir kez geçersiz olur ve kullanıcılar yeniden giriş yapar.

## E-posta doğrulama ve e-posta değişikliği

`025_email_verification.sql` gerekir (`EmailVerificationTokens` tablosu); `/api/auth/me` bu tabloyu okuduğu için migration koddan önce uygulanmalıdır. Bağlantılar e-postayla gittiği için gönderim açık olmalıdır; kapalıyken ilgili uçlar 503 `EMAIL_UNAVAILABLE` döner.

- Yeni kayıtta hoş geldin e-postası yerine doğrulama bağlantısı gönderilir. Hoş geldin e-postası adres doğrulanınca gider (hesap 30 günden eskiyse gönderilmez).
- Doğrulama zorunlu değildir; doğrulanmamış hesap engellenmez. Profil ve işletme profili sayfaları durumu gösterir ve yeni bağlantı istenebilir (`POST /api/auth/email/verification`).
- E-posta değişikliği mevcut şifreyi ister (`PUT /api/auth/me/email`) ve bağlantıyı **yeni** adrese gönderir. Adres ancak bu bağlantı kullanılınca değişir; o anda `SecurityStamp` yenilenir (tüm oturumlar kapanır), bekleyen şifre sıfırlama bağlantıları iptal edilir ve **eski** adrese "e-posta adresin değiştirildi" uyarısı gider.
- Her iki e-postadaki bağlantı `/verify-email?token=…` sayfasını açar; onay için düğmeye tıklanır (`POST /api/auth/email/confirm`), böylece bağlantıyı otomatik açan e-posta tarayıcıları hiçbir şeyi değiştirmez. Token 32 rastgele bayttır, yalnızca SHA-256 özeti saklanır ve tek kullanımlıktır.
- Süreler: doğrulama 24 saat (`EmailVerification:ExpiryMinutes`), değişiklik 60 dakika (`EmailVerification:ChangeExpiryMinutes`). Hesap ve amaç başına 15 dakikada en fazla 3 bağlantı üretilir.
- Şifre sıfırlama bağlantısını kullanmak da adresi doğrulanmış sayar.
