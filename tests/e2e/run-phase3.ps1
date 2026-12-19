param(
  [string]$DatabaseName = ('YerbulDB_IntegrationTest_' + (Get-Date -Format 'yyyyMMdd_HHmmss')),
  # Reuse an existing isolated database that already passed the baseline.
  [switch]$SkipBaseline,
  # Passed through to the Phase 2C baseline (real Ollama test is skipped).
  [switch]$SkipRealOllama
)

# Execution Phase 3 runner: transactional email infrastructure.
#  1. Starts / verifies the LOCAL Mailpit sink (tools/mailpit/compose.yaml).
#  2. Runs the full 124-test baseline (Phase 2A/2B/2C + .NET checks + JS) on a
#     NEW isolated YerbulDB_IntegrationTest_* database, unless -SkipBaseline.
#  3. Re-applies migration 023 to prove it is idempotent.
#  4. Runs tests/EmailInfrastructureChecks against that database and Mailpit.
#  5. Generates template previews + Playwright screenshots (artifacts/).
#  6. Release publish, embedded template verification, startup-validation check.
#  7. Starts the published app with email -> Mailpit and runs the browser E2E.
# Never touches YerbulDB, never sends to an external SMTP server.

$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$previousLocation = (Get-Location).Path
$names = @('BASE_URL','TEST_DB','TEST_UPLOAD_ROOT','ASPNETCORE_URLS','ASPNETCORE_ENVIRONMENT',
  'ConnectionStrings__DefaultConnection','AI__Provider','Ollama__Endpoint','Ollama__TimeoutSeconds',
  'AuthRateLimiting__LoginPerMinutePerIp','AuthRateLimiting__RegisterPerMinutePerIp',
  'EMAIL_TEST_CONNECTION','MAILPIT_API','MAILPIT_SMTP_HOST','MAILPIT_SMTP_PORT',
  'Email__Enabled','Email__Provider','Email__Host','Email__Port','Email__Security','Email__SenderName','Email__SenderAddress',
  'Email__PublicBaseUrl','Email__Username','Email__Password','Email__Outbox__PollIntervalSeconds')
$saved = @{}
foreach ($name in $names) { $saved[$name] = [Environment]::GetEnvironmentVariable($name, 'Process') }
$process = $null
$mailpitApi = 'http://127.0.0.1:8025'

function Test-Mailpit {
  try { return (Invoke-WebRequest "$mailpitApi/api/v1/info" -UseBasicParsing -TimeoutSec 3).StatusCode -eq 200 } catch { return $false }
}

try {
  if ($DatabaseName -notmatch '^YerbulDB_IntegrationTest_[A-Za-z0-9_]+$') { throw 'Only isolated integration database names are allowed.' }
  Set-Location $repo

  # ---- 1. Local Mailpit ------------------------------------------------------
  if (-not (Test-Mailpit)) {
    if (-not (Get-Command docker -ErrorAction SilentlyContinue)) { throw 'Mailpit is not running and Docker is not available.' }
    docker compose -f tools/mailpit/compose.yaml up -d
    if ($LASTEXITCODE -ne 0) { throw 'Could not start Mailpit (is Docker Desktop running?).' }
    for ($i = 0; $i -lt 30 -and -not (Test-Mailpit); $i++) { Start-Sleep -Seconds 1 }
    if (-not (Test-Mailpit)) { throw 'Mailpit did not become ready on 127.0.0.1:8025.' }
  }
  Write-Host "Mailpit ready: $mailpitApi"

  # ---- 2. Baseline (creates the isolated DB and applies every migration) ------
  if (-not $SkipBaseline) {
    $baselineArgs = @{ DatabaseName = $DatabaseName }
    if ($SkipRealOllama) { $baselineArgs.SkipRealOllama = $true }
    & (Join-Path $PSScriptRoot 'run-phase2c.ps1') @baselineArgs
    if ($LASTEXITCODE -ne 0 -and $null -ne $LASTEXITCODE) { throw 'Phase 2C baseline failed.' }
  }
  $exists = sqlcmd -S localhost -E -C -I -b -h -1 -W -Q "SET NOCOUNT ON; SELECT COUNT(*) FROM sys.databases WHERE name=N'$DatabaseName'"
  if ($LASTEXITCODE -ne 0 -or [int]($exists | Where-Object { $_.Trim() } | Select-Object -Last 1) -ne 1) { throw 'Isolated database does not exist.' }

  # ---- 3. Migration 023 (idempotent re-run on the isolated DB only) ----------
  sqlcmd -S localhost -E -C -I -b -d $DatabaseName -i (Join-Path $repo 'database/023_create_email_outbox.sql') | Out-Null
  if ($LASTEXITCODE -ne 0) { throw 'Migration 023 failed.' }
  $connection = "Server=localhost;Database=$DatabaseName;Trusted_Connection=True;Encrypt=False;TrustServerCertificate=True"
  $effective = sqlcmd -S localhost -E -C -I -b -h -1 -W -d $DatabaseName -Q "SET NOCOUNT ON; SELECT DB_NAME() + '|' + CAST(CASE WHEN OBJECT_ID('dbo.EmailOutbox') IS NULL THEN 0 ELSE 1 END AS varchar(1))"
  if (($effective | Where-Object { $_.Trim() } | Select-Object -Last 1).Trim() -ne "$DatabaseName|1") { throw 'EmailOutbox missing or effective database mismatch.' }

  $results = Join-Path $repo 'tests/e2e/results'
  New-Item -ItemType Directory -Path $results -Force | Out-Null
  Set-Content -Path (Join-Path $results 'phase3-db.txt') -Value $DatabaseName

  # ---- 4. Email infrastructure checks ----------------------------------------
  $env:EMAIL_TEST_CONNECTION = $connection
  $env:MAILPIT_API = $mailpitApi
  $env:MAILPIT_SMTP_HOST = '127.0.0.1'
  $env:MAILPIT_SMTP_PORT = '1025'
  dotnet run --project tests/EmailInfrastructureChecks/EmailInfrastructureChecks.csproj -c Release -- --require-db --require-mailpit
  if ($LASTEXITCODE -ne 0) { throw 'EmailInfrastructureChecks failed.' }

  # ---- 5. Previews + screenshots (outside wwwroot) ---------------------------
  $previews = Join-Path $repo 'artifacts/email-previews'
  dotnet run --project tools/EmailPreview/EmailPreview.csproj -c Release -- $previews
  if ($LASTEXITCODE -ne 0) { throw 'Email preview generation failed.' }
  node tests/e2e/email-preview-screenshots.mjs $previews
  if ($LASTEXITCODE -ne 0) { throw 'Email preview screenshots reported layout problems.' }

  # ---- 6. Release publish + embedded resources + startup validation ----------
  $publish = Join-Path $repo "artifacts/phase3-publish-$DatabaseName"
  dotnet publish Yerbul.Web/Yerbul.Web.csproj -c Release -o $publish --nologo
  if ($LASTEXITCODE -ne 0) { throw 'Release publish failed.' }
  dotnet run --project tests/EmailInfrastructureChecks/EmailInfrastructureChecks.csproj -c Release --no-build -- --verify-published $publish
  if ($LASTEXITCODE -ne 0) { throw 'Published application is missing email resources.' }

  $env:ASPNETCORE_ENVIRONMENT = 'Development'
  $env:ConnectionStrings__DefaultConnection = $connection
  $env:AI__Provider = 'Ollama'
  $env:Ollama__Endpoint = 'http://127.0.0.1:65535'
  $env:Ollama__TimeoutSeconds = '2'
  $env:ASPNETCORE_URLS = 'http://localhost:5723'
  # Enabled but invalid (Brevo without credentials): startup must stop with a clear message.
  $env:Email__Enabled = 'true'; $env:Email__Provider = 'Brevo'; $env:Email__Host = 'smtp.invalid.test'
  $env:Email__Security = 'StartTls'; $env:Email__SenderAddress = 'no-reply@yerbulgo.test'; $env:Email__PublicBaseUrl = 'http://localhost:5723'
  $invalidOut = Join-Path $results 'phase3-invalid-config.log'
  $invalidErr = Join-Path $results 'phase3-invalid-config-error.log'
  $bad = Start-Process -FilePath 'dotnet' -ArgumentList 'Yerbul.Web.dll' -WorkingDirectory $publish -PassThru -WindowStyle Hidden `
    -RedirectStandardOutput $invalidOut -RedirectStandardError $invalidErr
  if (-not $bad.WaitForExit(60000)) { Stop-Process -Id $bad.Id -Force; throw 'Invalid email configuration did not stop startup.' }
  $badLog = (Get-Content $invalidOut -Raw) + (Get-Content $invalidErr -Raw)
  if ($bad.ExitCode -eq 0 -or $badLog -notmatch 'Email:Provider=Brevo requires Email:Username') { throw 'Startup validation message missing for invalid email configuration.' }
  Write-Host 'PASS invalid email configuration stops startup with a clear validation message'

  # ---- 7. Published app with email -> local Mailpit, browser E2E -------------
  $env:BASE_URL = 'http://localhost:5722'
  $env:TEST_DB = $DatabaseName
  $env:TEST_UPLOAD_ROOT = Join-Path $publish 'wwwroot/uploads'
  $env:ASPNETCORE_URLS = $env:BASE_URL
  $env:AuthRateLimiting__LoginPerMinutePerIp = '60'
  $env:AuthRateLimiting__RegisterPerMinutePerIp = '60'
  $env:Email__Enabled = 'true'; $env:Email__Provider = 'Mailpit'; $env:Email__Host = '127.0.0.1'; $env:Email__Port = '1025'
  $env:Email__Security = 'None'; $env:Email__SenderName = 'YerBulGo'; $env:Email__SenderAddress = 'no-reply@yerbulgo.test'
  $env:Email__PublicBaseUrl = $env:BASE_URL; $env:Email__Outbox__PollIntervalSeconds = '1'
  $process = Start-Process -FilePath 'dotnet' -ArgumentList 'Yerbul.Web.dll' -WorkingDirectory $publish `
    -PassThru -WindowStyle Hidden -RedirectStandardOutput (Join-Path $results 'phase3-app.log') `
    -RedirectStandardError (Join-Path $results 'phase3-app-error.log')
  $ready = $false
  for ($i = 0; $i -lt 60; $i++) {
    try { if ((Invoke-WebRequest "$env:BASE_URL/api/categories" -UseBasicParsing -TimeoutSec 2).StatusCode -eq 200) { $ready = $true; break } }
    catch { Start-Sleep -Milliseconds 500 }
  }
  if (-not $ready) { throw 'Isolated application did not become ready.' }
  node --test tests/e2e/scenarios/phase3-email.spec.mjs
  if ($LASTEXITCODE -ne 0) { throw 'Phase 3 email browser scenarios failed.' }
  Write-Host "Phase 3 email checks passed against $DatabaseName. Inbox: http://localhost:8025"
}
finally {
  if ($process -and -not $process.HasExited) { Stop-Process -Id $process.Id -Force }
  foreach ($name in $names) { [Environment]::SetEnvironmentVariable($name, $saved[$name], 'Process') }
  Set-Location $previousLocation
}
