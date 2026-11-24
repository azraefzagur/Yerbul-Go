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
   - `database/fix_categories.sql`
   - `database/005_seed_demo_businesses.sql`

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

## Yerel yapılandırma ve secret kurulumu

`Yerbul.Web/appsettings.json` ve diğer yerel `appsettings` varyantları Git'e alınmaz. Yeni bir geliştirme ortamı hazırlarken `Yerbul.Web/appsettings.example.json` dosyasını `Yerbul.Web/appsettings.json` adıyla kopyalayın ve yalnızca yerel kopyadaki placeholder değerleri kendi SQL Server, JWT ve Gemini ayarlarınızla değiştirin.

Gerçek API anahtarlarını, JWT secret değerlerini, parolaları veya bağlantı bilgilerini README'ye ya da izlenen dosyalara yazmayın. İstenirse bu değerler `appsettings.json` yerine .NET User Secrets veya `GeminiSettings__ApiKey`, `JwtSettings__Secret` ve `ConnectionStrings__DefaultConnection` ortam değişkenleri üzerinden de sağlanabilir.

## Yerel Yeri modeli

`AI:Provider` değeri `Ollama` olduğunda uygulama açılırken `Ollama:Model` modelini arka planda yükler. Sohbet, model hazırlanırken bekleme durumunu gösterir. `GET /api/yeri/status` hazır olma durumunu (`warming`, `ready`, `unavailable`) döndürür. Hazırlık ve normal sohbet istekleri modelin bellekte kalması için varsayılan olarak `keep_alive: -1` gönderir. Bu ayarda model, Ollama yeniden başlatılana veya elle boşaltılana kadar bellekte kalabilir.

Yerel yapılandırmada `Ollama:KeepAlive` değerini örneğin `30m` yaparak bellekte kalma süresini değiştirebilirsiniz. `Ollama:WarmupTimeoutSeconds` varsayılan olarak 120, `Ollama:TimeoutSeconds` ise normal istekler için 60 saniyedir. Aynı ayarlar `Ollama__KeepAlive`, `Ollama__WarmupTimeoutSeconds` ve `Ollama__TimeoutSeconds` ortam değişkenleriyle de verilebilir. Hazırlık başarısız olursa uygulama 15 saniyede bir yeniden dener; başarılı olduğunda her 5 dakikada bir modeli kontrol edip gerekirse yeniden yükler.

Yeri her mesaj öncesinde tarayıcının verdiği güncel konumu kullanır. İşletme araması ve rota önerisi için konum gereklidir; tarayıcı konum izni vermezse sonuç üretmek yerine izin isteme mesajı gösterilir. Tarayıcı konum API'si güvenli bağlantı veya `localhost` gerektirir.
