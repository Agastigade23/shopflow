$ErrorActionPreference = "Stop"

$env:PAYMENT_FAILURE_RATE = "0"
$env:PAYMENT_DECLINE_ABOVE_AMOUNT = "100"

docker compose up -d --build
if ($LASTEXITCODE -ne 0) {
    throw "Could not start the ShopFlow stack."
}

$healthUrls = @(
    "http://localhost:8080/health/ready",
    "http://localhost:8081/health/ready",
    "http://localhost:8082/health/ready",
    "http://localhost:8083/health/ready",
    "http://localhost:8084/health/ready"
)
$deadline = (Get-Date).AddMinutes(3)
do {
    $healthy = $true
    foreach ($url in $healthUrls) {
        try {
            $null = Invoke-RestMethod -Uri $url -TimeoutSec 3
        } catch {
            $healthy = $false
            break
        }
    }

    if (-not $healthy) {
        Start-Sleep -Seconds 3
    }
} while (-not $healthy -and (Get-Date) -lt $deadline)

if (-not $healthy) {
    docker compose ps
    docker compose logs --tail 80 payment order notification
    throw "The ShopFlow services did not become healthy within three minutes."
}

Push-Location (Join-Path $PSScriptRoot "..\src\web\shopflow-web")
try {
    npm run e2e
    if ($LASTEXITCODE -ne 0) {
        throw "Playwright end-to-end tests failed."
    }
} finally {
    Pop-Location
}

$notificationLogs = (docker compose logs --no-color --since 2m notification) -join "`n"
if ($LASTEXITCODE -ne 0) {
    throw "Could not read Notification worker logs."
}
if ($notificationLogs -notmatch "Notification PaymentCompleted" -or
    $notificationLogs -notmatch "Notification PaymentFailed") {
    docker compose logs --tail 80 notification
    throw "Expected success and failure payment notifications were not logged."
}
