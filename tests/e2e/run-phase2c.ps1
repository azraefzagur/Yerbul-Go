param(
  [string]$DatabaseName = ('YerbulDB_IntegrationTest_' + (Get-Date -Format 'yyyyMMdd_HHmmss')),
  [switch]$SkipBaseline,
  [switch]$SkipRealOllama
)

$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$previousLocation = (Get-Location).Path
$names = @('BASE_URL','TEST_DB','TEST_UPLOAD_ROOT','ASPNETCORE_URLS','ASPNETCORE_ENVIRONMENT',
  'ConnectionStrings__DefaultConnection','AI__Provider','Ollama__Endpoint','Ollama__TimeoutSeconds',
  'AuthRateLimiting__LoginPerMinutePerIp','AuthRateLimiting__RegisterPerMinutePerIp')
$saved = @{}
foreach ($name in $names) { $saved[$name] = [Environment]::GetEnvironmentVariable($name, 'Process') }
$process = $null
try {
  if ($DatabaseName -notmatch '^YerbulDB_IntegrationTest_[A-Za-z0-9_]+$') { throw 'Only isolated integration database names are allowed.' }
  Set-Location $repo
  $exists = sqlcmd -S localhost -E -C -I -b -h -1 -W -Q "SET NOCOUNT ON; SELECT COUNT(*) FROM sys.databases WHERE name=N'$DatabaseName'"
  if ($LASTEXITCODE -ne 0) { throw 'SQL Server is unavailable.' }
  $existsCount = [int]($exists | Where-Object { $_.Trim() } | Select-Object -Last 1)
  if (($SkipBaseline -and $existsCount -ne 1) -or (-not $SkipBaseline -and $existsCount -ne 0)) {
    throw 'Expected isolated database state does not match SkipBaseline.'
  }
  if (-not $SkipBaseline) {
    & (Join-Path $PSScriptRoot 'run-phase2b.ps1') -DatabaseName $DatabaseName
    if ($LASTEXITCODE -ne 0) { throw 'Phase 2B browser baseline failed.' }
    foreach ($project in @('YeriConversationChecks','CampaignPublicationChecks','GlobalExceptionMiddlewareChecks','BackendStabilityChecks')) {
      dotnet run --project "tests/$project/$project.csproj" -c Release
      if ($LASTEXITCODE -ne 0) { throw "Baseline failed: $project" }
    }
    node --test tests/*.test.js
    if ($LASTEXITCODE -ne 0) { throw 'JavaScript baseline failed.' }
  } else {
    $fixturePath = Join-Path $repo 'tests/e2e/results/phase2b-fixture.json'
    if (-not (Test-Path $fixturePath) -or (Get-Content $fixturePath -Raw | ConvertFrom-Json).db -ne $DatabaseName) {
      throw 'Existing isolated database fixture does not match.'
    }
  }

  $connection = "Server=localhost;Database=$DatabaseName;Trusted_Connection=True;Encrypt=False;TrustServerCertificate=True"
  $effective = sqlcmd -S localhost -E -C -I -b -h -1 -W -d $DatabaseName -Q 'SET NOCOUNT ON; SELECT DB_NAME()'
  if ($LASTEXITCODE -ne 0 -or ($effective | Where-Object { $_.Trim() } | Select-Object -Last 1).Trim() -ne $DatabaseName) { throw 'Effective database mismatch.' }
  $publish = Join-Path $repo "artifacts/phase2c-publish-$DatabaseName"
  dotnet publish Yerbul.Web/Yerbul.Web.csproj -c Release -o $publish --nologo
  if ($LASTEXITCODE -ne 0) { throw 'Release publish failed.' }
  $env:BASE_URL = 'http://localhost:5722'
  $env:TEST_DB = $DatabaseName
  $env:TEST_UPLOAD_ROOT = Join-Path $publish 'wwwroot/uploads'
  $env:ASPNETCORE_URLS = $env:BASE_URL
  $env:ASPNETCORE_ENVIRONMENT = 'Development'
  $env:ConnectionStrings__DefaultConnection = $connection
  $env:AI__Provider = 'Ollama'
  $env:Ollama__Endpoint = if ($SkipRealOllama) { 'http://127.0.0.1:65535' } else { 'http://localhost:11434' }
  $env:Ollama__TimeoutSeconds = '90'
  $env:AuthRateLimiting__LoginPerMinutePerIp = '60'
  $env:AuthRateLimiting__RegisterPerMinutePerIp = '60'
  $results = Join-Path $repo 'tests/e2e/results'
  New-Item -ItemType Directory -Path $results -Force | Out-Null
  Set-Content -Path (Join-Path $results 'phase2c-db.txt') -Value $DatabaseName
  $process = Start-Process -FilePath 'dotnet' -ArgumentList 'Yerbul.Web.dll' -WorkingDirectory $publish `
    -PassThru -WindowStyle Hidden -RedirectStandardOutput (Join-Path $results 'phase2c-app.log') `
    -RedirectStandardError (Join-Path $results 'phase2c-app-error.log')
  $ready = $false
  for ($i = 0; $i -lt 40; $i++) {
    try { if ((Invoke-WebRequest "$env:BASE_URL/api/categories" -UseBasicParsing -TimeoutSec 2).StatusCode -eq 200) { $ready = $true; break } }
    catch { Start-Sleep -Milliseconds 500 }
  }
  if (-not $ready) { throw 'Isolated application did not become ready.' }
  node --test tests/e2e/scenarios/phase2c-ordering-views.spec.mjs
  if ($LASTEXITCODE -ne 0) { throw 'Phase 2C deterministic browser tests failed.' }
  node --test tests/e2e/scenarios/phase2c-preferences.spec.mjs
  if ($LASTEXITCODE -ne 0) { throw 'Phase 2C preference browser tests failed.' }
  node --test tests/e2e/scenarios/phase2c-premium.spec.mjs
  if ($LASTEXITCODE -ne 0) { throw 'Phase 2C premium browser tests failed.' }
  node --test tests/e2e/scenarios/phase2c-session.spec.mjs
  if ($LASTEXITCODE -ne 0) { throw 'Phase 2C inactive-session browser test failed.' }
  if (-not $SkipRealOllama) {
    try { $models = (Invoke-RestMethod 'http://localhost:11434/api/tags' -TimeoutSec 5).models.name }
    catch { throw 'Local Ollama is unavailable; deterministic tests passed.' }
    if ($models -notcontains 'qwen3:4b') { throw 'Configured qwen3:4b model is unavailable.' }
    node tests/e2e/phase2c-dataset.mjs
    if ($LASTEXITCODE -ne 0) { throw 'Phase 2C dataset creation failed.' }
    node --test tests/e2e/scenarios/phase2c-real-ollama.spec.mjs
    if ($LASTEXITCODE -ne 0) { throw 'Real Ollama conversation tests failed.' }
  }
}
finally {
  if ($process -and -not $process.HasExited) { Stop-Process -Id $process.Id -Force }
  foreach ($name in $names) { [Environment]::SetEnvironmentVariable($name, $saved[$name], 'Process') }
  Set-Location $previousLocation
}
