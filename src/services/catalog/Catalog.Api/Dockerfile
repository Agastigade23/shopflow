FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/services/catalog/Catalog.Api/Catalog.Api.csproj", "src/services/catalog/Catalog.Api/"]
COPY ["src/services/catalog/Catalog.Application/Catalog.Application.csproj", "src/services/catalog/Catalog.Application/"]
COPY ["src/services/catalog/Catalog.Domain/Catalog.Domain.csproj", "src/services/catalog/Catalog.Domain/"]
COPY ["src/services/catalog/Catalog.Infrastructure/Catalog.Infrastructure.csproj", "src/services/catalog/Catalog.Infrastructure/"]
COPY ["src/building-blocks/ShopFlow.BuildingBlocks/ShopFlow.BuildingBlocks.csproj", "src/building-blocks/ShopFlow.BuildingBlocks/"]
COPY ["src/building-blocks/ShopFlow.Contracts/ShopFlow.Contracts.csproj", "src/building-blocks/ShopFlow.Contracts/"]
RUN dotnet restore "src/services/catalog/Catalog.Api/Catalog.Api.csproj"

COPY . .
WORKDIR /src/src/services/catalog/Catalog.Api
RUN dotnet publish "Catalog.Api.csproj" --configuration Release --no-restore --output /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
RUN apt-get update \
    && apt-get install --yes --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Catalog.Api.dll"]
