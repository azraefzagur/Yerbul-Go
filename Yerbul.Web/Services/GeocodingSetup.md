# İşletme adresi çözümleme

İşletme kayıt ve profil adres haritası Nominatim kullanır; OpenCage anahtarı gerekmez. Tam bina eşleşmesi yoksa aynı il, ilçe ve mahalledeki sokak aranır. Sokak sonucu yaklaşık pin olarak gösterilir ve kaydedilebilir. Yalnızca mahalle veya ilçe bulunursa harita o bölgeye odaklanır; kullanıcı nokta seçmeden bu bölge merkezi işletme koordinatı olarak kaydedilmez. Haritadan sürüklenen veya tıklanarak seçilen pin, adres değişmediği sürece önceliklidir.

OpenCage Geocoding API kullanılacaksa [OpenCage hesabından](https://opencagedata.com/users/sign_up) bir API anahtarı oluşturun. Yerel geliştirmede `Yerbul.Web` projesi için .NET user-secrets kullanın. Projede `UserSecretsId` tanımlıdır; `dotnet user-secrets init` komutunu yeniden çalıştırmayın.

PowerShell'de, depo kökünden:

```powershell
$secret = Read-Host 'OpenCage API key' -AsSecureString
$bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secret)
try {
    $key = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($bstr)
    @{ 'Geocoding:OpenCageApiKey' = $key } | ConvertTo-Json -Compress | dotnet user-secrets set --project .\Yerbul.Web\Yerbul.Web.csproj
} finally {
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
    Remove-Variable key, secret -ErrorAction SilentlyContinue
}
```

Bu komut anahtarı proje dışındaki kullanıcı profiline yazar ve değeri komut geçmişine koymaz. `dotnet user-secrets list` değeri ekrana basar; doğrularken anahtarı kimseyle paylaşmayın. Uygulamayı `Development` ortamında yeniden başlatın. `WebApplication.CreateBuilder()` bu ortamda user-secrets değerlerini otomatik yükler. OpenCage yalnızca eski kesin bina çözümleme ve kontrollü koordinat tamamlama aracı için isteğe bağlıdır; işletme kayıt ve profil pin akışını değiştirmez. Diğer ortamlar için sunucuda `Geocoding__OpenCageApiKey` ortam değişkeni kullanılabilir.

OpenCage yanıtından kesin koordinat yalnızca bina türü, tam bina numarası (ör. `2/A`, yalnızca `2` değil), sokak, mahalle, ilçe ve il eşleşirse alınır. Bu adres için OpenCage bina eşleşmesi henüz doğrulanmadı.

OpenCage anahtarı gerekir. Ücretsiz plan yalnızca deneme içindir; sürekli kullanım için sağlayıcının uygun planını seçin. Sağlayıcı sonuçların kalıcı saklanmasına izin verir; dönen verinin kaynak lisanslarına ve atıf koşullarına uyun. API anahtarı olmadan bu belirli adreste OpenCage sonucunun bina düzeyinde olup olmadığı doğrulanamaz.
