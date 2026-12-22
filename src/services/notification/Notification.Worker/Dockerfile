FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/services/notification/Notification.Worker/Notification.Worker.csproj", "src/services/notification/Notification.Worker/"]
COPY ["src/services/notification/Notification.Application/Notification.Application.csproj", "src/services/notification/Notification.Application/"]
COPY ["src/services/notification/Notification.Domain/Notification.Domain.csproj", "src/services/notification/Notification.Domain/"]
COPY ["src/services/notification/Notification.Infrastructure/Notification.Infrastructure.csproj", "src/services/notification/Notification.Infrastructure/"]
COPY ["src/building-blocks/ShopFlow.BuildingBlocks/ShopFlow.BuildingBlocks.csproj", "src/building-blocks/ShopFlow.BuildingBlocks/"]
COPY ["src/building-blocks/ShopFlow.Contracts/ShopFlow.Contracts.csproj", "src/building-blocks/ShopFlow.Contracts/"]
RUN dotnet restore "src/services/notification/Notification.Worker/Notification.Worker.csproj"

COPY . .
WORKDIR /src/src/services/notification/Notification.Worker
RUN dotnet publish "Notification.Worker.csproj" --configuration Release --no-restore --output /app/publish /p:UseAppHost=false

# The shared building blocks reference Microsoft.AspNetCore.App, so the ASP.NET runtime image is required.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "Notification.Worker.dll"]
