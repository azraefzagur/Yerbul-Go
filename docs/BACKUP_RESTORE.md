# Yedekleme ve geri yükleme

Neyin yedeklenmesi gerekir:

1. **Veritabanı** (`YerbulDB`): kullanıcılar, işletmeler, kampanyalar, e-posta kuyruğu.
2. **Yüklenen dosyalar** (`wwwroot/uploads` ya da Docker'da `uploads` volume'u).
3. **Data Protection anahtarları** (`App_Data/Keys` ya da `dpkeys` volume'u). Kaybolursa sadece kuyrukta bekleyen
   şifreli e-posta bağlantıları (en fazla 24 saatlik) çözülemez; yine de yedeklemek ucuzdur.

Her yedeklemede `CHECKSUM` kullanın ve yedeği `RESTORE VERIFYONLY` ile doğrulayın. Bir yedek, geri yüklenip
denenmeden güvenilir sayılmaz: en az ayda bir, yedeği **ayrı bir adla** geri yükleyip uygulamayı ona bağlayarak test edin.

## Yerel Windows kurulumu

Yedek alma (SQL Server'ın varsayılan yedek klasörüne):

```powershell
$stamp = Get-Date -Format 'yyyyMMdd_HHmmss'
$file  = "C:\Program Files\Microsoft SQL Server\MSSQL17.MSSQLSERVER\MSSQL\Backup\YerbulDB_$stamp.bak"
sqlcmd -S localhost -E -C -b -Q "BACKUP DATABASE [YerbulDB] TO DISK = N'$file' WITH INIT, CHECKSUM; RESTORE VERIFYONLY FROM DISK = N'$file' WITH CHECKSUM;"
```

Yedek klasörü SQL Server sürümüne göre değişir (`MSSQL16`, `MSSQL17`…). Önemli bir değişiklikten (migration,
toplu veri düzeltmesi) önce mutlaka yedek alın.

Geri yükleme testi (çalışan veritabanına dokunmadan, ayrı adla):

```powershell
$file = "C:\...\Backup\YerbulDB_20261219_170927.bak"
sqlcmd -S localhost -E -C -Q "RESTORE FILELISTONLY FROM DISK = N'$file'"   # mantıksal dosya adlarını görün
sqlcmd -S localhost -E -C -b -Q "RESTORE DATABASE [YerbulDB_RestoreTest] FROM DISK = N'$file' WITH MOVE N'YerbulDB' TO N'C:\...\DATA\YerbulDB_RestoreTest.mdf', MOVE N'YerbulDB_log' TO N'C:\...\DATA\YerbulDB_RestoreTest_log.ldf', CHECKSUM"
```

Asıl veritabanının yerine geri yükleme (veri kaybına yol açar, önce uygulamayı durdurun ve o anki durumun da
yedeğini alın):

```powershell
sqlcmd -S localhost -E -C -b -Q "ALTER DATABASE [YerbulDB] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; RESTORE DATABASE [YerbulDB] FROM DISK = N'$file' WITH REPLACE, CHECKSUM; ALTER DATABASE [YerbulDB] SET MULTI_USER;"
```

## Docker Compose kurulumu (`deploy/`)

Komutlar `deploy` klasöründe çalıştırılır; `DB_PASSWORD` `.env` dosyasındadır.

Veritabanı yedeği ve bilgisayara kopyalama:

```bash
stamp=$(date +%Y%m%d_%H%M%S)
docker compose exec sqlserver bash -c "mkdir -p /var/opt/mssql/backup && /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P \"\$MSSQL_SA_PASSWORD\" -C -b -Q \"BACKUP DATABASE [YerbulDB] TO DISK = N'/var/opt/mssql/backup/YerbulDB_$stamp.bak' WITH INIT, CHECKSUM; RESTORE VERIFYONLY FROM DISK = N'/var/opt/mssql/backup/YerbulDB_$stamp.bak' WITH CHECKSUM;\""
docker compose cp sqlserver:/var/opt/mssql/backup/YerbulDB_$stamp.bak ./YerbulDB_$stamp.bak
```

Yüklenen dosyalar ve anahtarlar (volume'ları arşivler):

```bash
docker run --rm -v yerbulgo_uploads:/data:ro -v "$PWD":/backup alpine tar czf /backup/uploads_$stamp.tgz -C /data .
docker run --rm -v yerbulgo_dpkeys:/data:ro  -v "$PWD":/backup alpine tar czf /backup/dpkeys_$stamp.tgz  -C /data .
```

Geri yükleme:

```bash
docker compose stop web
docker compose cp ./YerbulDB_<tarih>.bak sqlserver:/var/opt/mssql/backup/restore.bak
docker compose exec sqlserver bash -c "/opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P \"\$MSSQL_SA_PASSWORD\" -C -b -Q \"ALTER DATABASE [YerbulDB] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; RESTORE DATABASE [YerbulDB] FROM DISK = N'/var/opt/mssql/backup/restore.bak' WITH REPLACE, CHECKSUM; ALTER DATABASE [YerbulDB] SET MULTI_USER;\""
docker run --rm -v yerbulgo_uploads:/data -v "$PWD":/backup alpine sh -c "rm -rf /data/* && tar xzf /backup/uploads_<tarih>.tgz -C /data"
docker compose start web
```

Volume adları compose proje adıyla başlar (`yerbulgo_…`); `docker volume ls` ile kontrol edin.

## Saklama

Yedekleri veritabanıyla **aynı diskte bırakmayın**: günlük yedeği ayrı bir depolamaya (bulut depolama, harici disk)
kopyalayın. Önerilen düzen: son 7 günlük yedek, son 4 haftalık yedek ve son 6 aylık yedek. Yedek dosyaları kişisel
veri içerir (e-posta adresleri, telefonlar); erişimi kısıtlı ve mümkünse şifreli bir yerde saklayın.
