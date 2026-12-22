FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/services/identity/Identity.Api/Identity.Api.csproj", "src/services/identity/Identity.Api/"]
COPY ["src/services/identity/Identity.Application/Identity.Application.csproj", "src/services/identity/Identity.Application/"]
COPY ["src/services/identity/Identity.Domain/Identity.Domain.csproj", "src/services/identity/Identity.Domain/"]
COPY ["src/services/identity/Identity.Infrastructure/Identity.Infrastructure.csproj", "src/services/identity/Identity.Infrastructure/"]
COPY ["src/building-blocks/ShopFlow.BuildingBlocks/ShopFlow.BuildingBlocks.csproj", "src/building-blocks/ShopFlow.BuildingBlocks/"]
COPY ["src/building-blocks/ShopFlow.Contracts/ShopFlow.Contracts.csproj", "src/building-blocks/ShopFlow.Contracts/"]
RUN dotnet restore "src/services/identity/Identity.Api/Identity.Api.csproj"

COPY . .
WORKDIR /src/src/services/identity/Identity.Api
RUN dotnet publish "Identity.Api.csproj" --configuration Release --no-restore --output /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
RUN apt-get update \
    && apt-get install --yes --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Identity.Api.dll"]
