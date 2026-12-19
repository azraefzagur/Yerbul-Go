# YerBulGo — dağıtım

Bu klasör uygulamayı Docker ile çalıştırmak için gereken her şeyi içerir:

| Dosya | Görevi |
|---|---|
| `../Dockerfile` | `Yerbul.Web` imajı (.NET 8, root olmayan kullanıcı, `/health/live` kontrolü) |
| `docker-compose.yml` | Yerel tam sistem: SQL Server, migration, Mailpit, web, isteğe bağlı Ollama |
| `migrate.sh` | `database/NNN_*.sql` dosyalarını sırayla ve **bir kez** uygular (`dbo.__SchemaMigrations`) |
| `appsettings.container.json` | İmaja giren sırsız temel ayarlar |
| `.env.example` | Sırlar ve ortama özel değerler için şablon (`.env` git'e girmez) |

## Yerelde tüm sistemi çalıştırma

```bash
cd deploy
cp .env.example .env          # DB_PASSWORD ve JWT_SECRET'i doldurun
docker compose up -d --build
```

- Uygulama: http://localhost:8080, Mailpit: http://localhost:8025
- 8080/8025 doluysa (ör. `tools/mailpit` çalışıyorsa) `.env` içinde `WEB_PORT` / `MAILPIT_UI_PORT` değiştirin.
- Yeri (yapay zekâ) için Ollama: `docker compose --profile ai up -d`, ardından bir kez
  `docker compose exec ollama ollama pull qwen3:4b`. Ollama yoksa uygulama çalışır, sadece Yeri yanıt vermez.
- Compose ortamı `Staging` olarak çalışır: Mailpit ve `http://` adresine izin verilir. Üretim için aşağıya bakın.
- Durdurma: `docker compose down`. Verileri de silmek için `docker compose down -v` (geri alınamaz).

### Veritabanı ve migration'lar

`migrate` servisi her `up` sırasında çalışır, veritabanı yoksa oluşturur ve sadece henüz uygulanmamış
migration'ları çalıştırır. `005_seed_demo_businesses.sql` (demo veri), `fix_*.sql` ve `seed_*.sql` çalıştırılmaz.
Dosyalar UTF-8 okunur (`sqlcmd -f 65001`); Türkçe karakterler bozulmaz.

Migration takibi olmadan elle kurulmuş bir veritabanına bağlanırken betik durur. O veritabanında uygulanmış son
migration numarasını `.env` içinde `MIGRATIONS_BASELINE=025` gibi verin: 001–025 çalıştırılmadan "uygulandı" olarak
işaretlenir, sonrakiler normal uygulanır.

## Sağlık kontrolleri

| Uç | Ne kontrol eder | Yanıt |
|---|---|---|
| `GET /health/live` | Süreç yanıt veriyor mu (bağımlılıklara dokunmaz) | 200 |
| `GET /health/ready` | SQL Server (zorunlu), Ollama ve SMTP (isteğe bağlı) | SQL erişilemezse 503; Ollama/SMTP sorunu `Degraded` ama 200 |

Yanıtta sadece durum ve süreler vardır; hata metni veya sunucu adresi yer almaz. Docker'ın kendi kontrolü
`/health/live` kullanır; yük dengeleyici veya izleme aracı `/health/ready` kullanmalıdır.

## Üretim

Alan adı alınıp Brevo bağlandıktan sonra aynı imaj şu ayarlarla çalıştırılır (değerler ortam değişkeni veya
sır yöneticisinden gelir, hiçbiri dosyaya yazılmaz):

```env
ASPNETCORE_ENVIRONMENT=Production
AllowedHosts=yerbulgo.com;www.yerbulgo.com;localhost   # localhost: konteyner içi sağlık kontrolü için
ConnectionStrings__DefaultConnection=Server=...;Database=YerbulDB;User Id=yerbulgo_app;Password=...;Encrypt=True
JwtSettings__Secret=<en az 32 rastgele karakter>
Email__Enabled=true
Email__Provider=Brevo
Email__Host=smtp-relay.brevo.com
Email__Port=587
Email__Security=StartTls
Email__Username=<Brevo SMTP kullanıcısı>
Email__Password=<Brevo SMTP anahtarı>
Email__SenderAddress=no-reply@yerbulgo.com
Email__PublicBaseUrl=https://yerbulgo.com
Email__LogoUrl=https://yerbulgo.com/assets/email-logo.png   # isteğe bağlı, https olmalı
ReverseProxy__Enabled=true
ReverseProxy__KnownNetworks__0=172.16.0.0/12               # proxy'nin bulunduğu ağ
```

Üretimde uygulama başlarken e-posta ayarlarını doğrular: Mailpit yasaktır, `PublicBaseUrl` `https://` olmalıdır.

### Ters vekil (TLS)

Uygulama konteynerde düz HTTP (8080) dinler; TLS'i önündeki bir ters vekil sonlandırır (Caddy, Nginx, bulut yük
dengeleyicisi). `ReverseProxy__Enabled=true` iken uygulama `X-Forwarded-For` ve `X-Forwarded-Proto` başlıklarını
**sadece** `KnownNetworks` / `KnownProxies` içindeki adreslerden kabul eder. Bu ayar olmadan IP bazlı rate limit tüm
kullanıcıları tek kişi sayar. Örnek Caddyfile:

```
yerbulgo.com {
    reverse_proxy web:8080
}
```

### Kalıcı veriler

| Volume | İçerik | Kaybolursa |
|---|---|---|
| `sqldata` | Veritabanı | Her şey; yedekleme için `docs/BACKUP_RESTORE.md` |
| `dpkeys` | Data Protection anahtarları | Kuyruktaki şifreli e-posta bağlantıları çözülemez (en fazla 24 saatlik bağlantılar) |
| `uploads` | İşletme logoları, menü ve kampanya görselleri | Yüklenen görseller |

SQL Server'ı konteyner yerine yönetilen bir servisle (ör. Azure SQL) çalıştırıyorsanız `sqlserver` ve `migrate`
servislerini kullanmayın; migration'ları `migrate.sh` ile `DB_HOST` vererek o sunucuya uygulayın.
