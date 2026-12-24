# Run from the repo root (D:\Projects\shopflow). Opens one window per service.
param([Parameter(Mandatory)][string]$PgPassword)

$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:DOTNET_ENVIRONMENT = "Development"
$pg = "Host=localhost;Port=5432;Username=postgres;Password=$PgPassword;Database="
$env:ConnectionStrings__IdentityDb = "${pg}identity"
$env:ConnectionStrings__CatalogDb  = "${pg}catalog"
$env:ConnectionStrings__OrderDb    = "${pg}orders"
$env:ConnectionStrings__PaymentDb  = "${pg}payments"
$env:ConnectionStrings__Redis      = "localhost:6379"

$env:Jwt__Issuer   = "http://localhost:5257"
$env:Jwt__Authority = "http://localhost:5257"
$env:Jwt__Audience = "shopflow.api"
$env:Jwt__RequireHttpsMetadata = "false"

$env:Catalog__GatewayBaseUrl = "http://localhost:8080/api/"
$env:Messaging__Provider = "RabbitMq"
$env:Messaging__RabbitMqHost = "localhost"
$env:Payment__Simulation__FailureRate = "0"

${env:ReverseProxy__Clusters__identity__Destinations__identity-api__Address} = "http://localhost:5257/"
${env:ReverseProxy__Clusters__catalog__Destinations__catalog-api__Address}   = "http://localhost:5151/"
${env:ReverseProxy__Clusters__orders__Destinations__order-api__Address}      = "http://localhost:5082/"

function Start-Service2($project, $url) {
    $env:ASPNETCORE_URLS = $url
    Start-Process powershell -ArgumentList "-NoExit", "-Command", "dotnet run --no-build --no-launch-profile --project $project"
    Start-Sleep -Seconds 3
}

dotnet build ShopFlow.sln
if ($LASTEXITCODE -ne 0) { throw "Build failed" }

Start-Service2 "src/services/identity/Identity.Api"           "http://localhost:5257"
Start-Service2 "src/services/catalog/Catalog.Api"             "http://localhost:5151"
Start-Service2 "src/gateway/ShopFlow.Gateway"                 "http://localhost:8080"
Start-Service2 "src/services/order/Order.Api"                 "http://localhost:5082"
Start-Service2 "src/services/payment/Payment.Api"             "http://localhost:5084"
Start-Service2 "src/services/notification/Notification.Worker" "http://localhost:5090"