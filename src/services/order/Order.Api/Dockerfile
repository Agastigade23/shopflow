FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/services/order/Order.Api/Order.Api.csproj", "src/services/order/Order.Api/"]
COPY ["src/services/order/Order.Application/Order.Application.csproj", "src/services/order/Order.Application/"]
COPY ["src/services/order/Order.Domain/Order.Domain.csproj", "src/services/order/Order.Domain/"]
COPY ["src/services/order/Order.Infrastructure/Order.Infrastructure.csproj", "src/services/order/Order.Infrastructure/"]
COPY ["src/building-blocks/ShopFlow.BuildingBlocks/ShopFlow.BuildingBlocks.csproj", "src/building-blocks/ShopFlow.BuildingBlocks/"]
COPY ["src/building-blocks/ShopFlow.Contracts/ShopFlow.Contracts.csproj", "src/building-blocks/ShopFlow.Contracts/"]
RUN dotnet restore "src/services/order/Order.Api/Order.Api.csproj"

COPY . .
WORKDIR /src/src/services/order/Order.Api
RUN dotnet publish "Order.Api.csproj" --configuration Release --no-restore --output /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
RUN apt-get update \
    && apt-get install --yes --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Order.Api.dll"]
