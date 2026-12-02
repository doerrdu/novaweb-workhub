param(
    [string]$BaseUrl = "http://localhost:30080",
    [string]$ExpectedEnvironment = "STAGING"
)

$ErrorActionPreference = "Stop"
Write-Host "==> Starte Smoke-Test gegen $BaseUrl (Erwartete Umgebung: $ExpectedEnvironment)" -ForegroundColor Cyan

$ready = $false
for ($i = 1; $i -le 15; $i++) {
    try {
        $resp = Invoke-RestMethod -Uri "$BaseUrl/health/ready" -TimeoutSec 3
        if ($resp -eq "Healthy") {
            $ready = $true
            break
        }
    } catch {
        Write-Host "Warte auf Readiness-Probe ($i/15)..."
        Start-Sleep -Seconds 2
    }
}

if (-not $ready) {
    throw "Readiness-Probe unter $BaseUrl/health/ready nicht erreichbar."
}

$live = Invoke-RestMethod -Uri "$BaseUrl/health/live"
$info = Invoke-RestMethod -Uri "$BaseUrl/api/info"
$html = (Invoke-WebRequest -Uri "$BaseUrl/" -UseBasicParsing).Content

Write-Host "Liveness:  $live"
Write-Host "Umgebung:  $($info.environmentName) | Version: $($info.version) | Pod/Host: $($info.podOrHostName)"

if ($info.environmentName -ne $ExpectedEnvironment) {
    throw "Erwartete Umgebung '$ExpectedEnvironment', erhalten: '$($info.environmentName)'"
}

if ($html -notmatch "NovaWeb WorkHub") {
    throw "Startseite enthält nicht den erwarteten Titel 'NovaWeb WorkHub'."
}

Write-Host "==> Smoke-Test für $ExpectedEnvironment erfolgreich bestanden!" -ForegroundColor Green
