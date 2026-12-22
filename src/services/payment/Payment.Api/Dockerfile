FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/services/payment/Payment.Api/Payment.Api.csproj", "src/services/payment/Payment.Api/"]
COPY ["src/services/payment/Payment.Application/Payment.Application.csproj", "src/services/payment/Payment.Application/"]
COPY ["src/services/payment/Payment.Domain/Payment.Domain.csproj", "src/services/payment/Payment.Domain/"]
COPY ["src/services/payment/Payment.Infrastructure/Payment.Infrastructure.csproj", "src/services/payment/Payment.Infrastructure/"]
COPY ["src/building-blocks/ShopFlow.BuildingBlocks/ShopFlow.BuildingBlocks.csproj", "src/building-blocks/ShopFlow.BuildingBlocks/"]
COPY ["src/building-blocks/ShopFlow.Contracts/ShopFlow.Contracts.csproj", "src/building-blocks/ShopFlow.Contracts/"]
RUN dotnet restore "src/services/payment/Payment.Api/Payment.Api.csproj"

COPY . .
WORKDIR /src/src/services/payment/Payment.Api
RUN dotnet publish "Payment.Api.csproj" --configuration Release --no-restore --output /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
RUN apt-get update \
    && apt-get install --yes --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Payment.Api.dll"]
