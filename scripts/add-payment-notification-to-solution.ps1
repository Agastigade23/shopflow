# Adds the Payment and Notification projects to ShopFlow.sln (safe to re-run).
Set-Location (Join-Path $PSScriptRoot "..")

$projects = @(
    @{ Path = "src/services/payment/Payment.Domain/Payment.Domain.csproj";                   Folder = "src/services/payment" },
    @{ Path = "src/services/payment/Payment.Application/Payment.Application.csproj";         Folder = "src/services/payment" },
    @{ Path = "src/services/payment/Payment.Infrastructure/Payment.Infrastructure.csproj";   Folder = "src/services/payment" },
    @{ Path = "src/services/payment/Payment.Api/Payment.Api.csproj";                         Folder = "src/services/payment" },
    @{ Path = "src/services/notification/Notification.Domain/Notification.Domain.csproj";    Folder = "src/services/notification" },
    @{ Path = "src/services/notification/Notification.Application/Notification.Application.csproj"; Folder = "src/services/notification" },
    @{ Path = "src/services/notification/Notification.Infrastructure/Notification.Infrastructure.csproj"; Folder = "src/services/notification" },
    @{ Path = "src/services/notification/Notification.Worker/Notification.Worker.csproj";    Folder = "src/services/notification" },
    @{ Path = "tests/Payment.Tests/Payment.Tests.csproj";                                    Folder = "tests" },
    @{ Path = "tests/Notification.Tests/Notification.Tests.csproj";                          Folder = "tests" }
)

foreach ($project in $projects) {
    dotnet sln ShopFlow.sln add $project.Path --solution-folder $project.Folder
}

dotnet build ShopFlow.sln
