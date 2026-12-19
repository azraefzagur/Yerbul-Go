param([string]$DatabaseName = ('YerbulDB_IntegrationTest_' + (Get-Date -Format 'yyyyMMdd_HHmmss')))

$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$previousLocation = (Get-Location).Path
$process = $null
$environmentNames = @('BASE_URL','TEST_DB','TEST_UPLOAD_ROOT','ASPNETCORE_URLS','ASPNETCORE_ENVIRONMENT',
  'ConnectionStrings__DefaultConnection','AI__Provider','Ollama__Endpoint','Ollama__TimeoutSeconds',
  'AuthRateLimiting__LoginPerMinutePerIp','AuthRateLimiting__RegisterPerMinutePerIp')
$previousEnvironment = @{}
foreach ($name in $environmentNames) { $previousEnvironment[$name] = [Environment]::GetEnvironmentVariable($name,'Process') }

try {
  if ($DatabaseName -notmatch '^YerbulDB_IntegrationTest_[A-Za-z0-9_]+$') { throw 'Only isolated integration database names are allowed.' }
  Set-Location $repo
  $dbExists = sqlcmd -S localhost -E -C -I -b -h -1 -W -Q "SET NOCOUNT ON; SELECT COUNT(*) FROM sys.databases WHERE name=N'$DatabaseName'"
  if ($LASTEXITCODE -ne 0 -or [int]($dbExists | Where-Object { $_.Trim() } | Select-Object -Last 1) -ne 0) { throw 'Test database already exists or SQL Server is unavailable.' }
  sqlcmd -S localhost -E -C -I -b -Q "CREATE DATABASE [$DatabaseName]" | Out-Null
  if ($LASTEXITCODE -ne 0) { throw 'Could not create isolated database.' }
  Get-ChildItem (Join-Path $repo 'database') -Filter '*.sql' |
    Where-Object { $_.Name -match '^\d{3}_' -and $_.Name -notmatch '^005_' } |
    Sort-Object Name | ForEach-Object {
      # A USE statement would silently switch away from the isolated database.
      if (Select-String -Path $_.FullName -Pattern '^\s*USE\s' -Quiet) { throw "Migration $($_.Name) contains a USE statement; refusing to run it." }
      sqlcmd -S localhost -E -C -I -b -d $DatabaseName -i $_.FullName | Out-Null
      if ($LASTEXITCODE -ne 0) { throw "Migration failed: $($_.Name)" }
    }
  $connection = "Server=localhost;Database=$DatabaseName;Trusted_Connection=True;Encrypt=False;TrustServerCertificate=True"
  dotnet run --project tests/e2e/Setup/Setup.csproj -c Release -- $connection
  if ($LASTEXITCODE -ne 0) { throw 'Synthetic account setup failed.' }
  $publish = Join-Path $repo "artifacts/phase2b-publish-$DatabaseName"
  dotnet publish Yerbul.Web/Yerbul.Web.csproj -c Release -o $publish --nologo
  if ($LASTEXITCODE -ne 0) { throw 'Release publish failed.' }
  $env:BASE_URL = 'http://localhost:5722'
  $env:TEST_DB = $DatabaseName
  $env:TEST_UPLOAD_ROOT = Join-Path $publish 'wwwroot/uploads'
  $env:ASPNETCORE_URLS = $env:BASE_URL
  $env:ASPNETCORE_ENVIRONMENT = 'Development'
  $env:ConnectionStrings__DefaultConnection = $connection
  $env:AI__Provider = 'Ollama'
  $env:Ollama__Endpoint = 'http://127.0.0.1:65535'
  $env:Ollama__TimeoutSeconds = '2'
  $env:AuthRateLimiting__LoginPerMinutePerIp = '60'
  $env:AuthRateLimiting__RegisterPerMinutePerIp = '60'
  $results = Join-Path $repo 'tests/e2e/results'
  New-Item -ItemType Directory -Path $results -Force | Out-Null
  Set-Content -Path (Join-Path $results 'phase2b-db.txt') -Value $DatabaseName
  $process = Start-Process -FilePath 'dotnet' -ArgumentList 'Yerbul.Web.dll' -WorkingDirectory $publish `
    -PassThru -WindowStyle Hidden -RedirectStandardOutput (Join-Path $results 'phase2b-app.log') `
    -RedirectStandardError (Join-Path $results 'phase2b-app-error.log')
  $ready = $false
  for ($i=0; $i -lt 40; $i++) {
    try { if ((Invoke-WebRequest "$env:BASE_URL/api/categories" -UseBasicParsing -TimeoutSec 2).StatusCode -eq 200) { $ready = $true; break } }
    catch { Start-Sleep -Milliseconds 500 }
  }
  if (-not $ready) { throw 'Isolated application did not become ready.' }
  $specs = @(
    'business-lifecycle.spec.mjs','visual-integration.spec.mjs'
  )
  foreach ($spec in $specs) {
    node --test "tests/e2e/scenarios/$spec"
    if ($LASTEXITCODE -ne 0) { throw "Regression failed: $spec" }
  }
  node tests/e2e/phase2b-fixture.mjs
  if ($LASTEXITCODE -ne 0) { throw 'Phase 2B fixture failed.' }
  $specs = @('phase2b-menu.spec.mjs','phase2b-menu-decimal.spec.mjs','phase2b-menu-sources.spec.mjs','phase2b-campaigns.spec.mjs',
    'phase2b-social.spec.mjs','phase2b-favorite-entries.spec.mjs','phase2b-favorite-legacy.spec.mjs',
    'phase2b-dashboard-stats.spec.mjs','phase2b-routes.spec.mjs','phase2b-availability.spec.mjs',
    'phase2b-route-unavailable.spec.mjs','phase2b-campaign-edit.spec.mjs','phase2b-profile-campaign.spec.mjs',
    'phase2b-campaign-deleted-favorite.spec.mjs','phase2b-account-switch.spec.mjs','phase2b-follow-edges.spec.mjs','phase2b-campaign-time.spec.mjs',
    'phase2b-menu-categories.spec.mjs')
  foreach ($spec in $specs) {
    node --test "tests/e2e/scenarios/$spec"
    if ($LASTEXITCODE -ne 0) { throw "Phase 2B scenario failed: $spec" }
  }
  Write-Host "All browser scenarios passed against $DatabaseName."
}
finally {
  if ($process -and -not $process.HasExited) { Stop-Process -Id $process.Id -Force }
  foreach ($name in $environmentNames) { [Environment]::SetEnvironmentVariable($name,$previousEnvironment[$name],'Process') }
  Set-Location $previousLocation
}
