FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy project files
COPY ["WalletApi.Api/WalletApi.Api.csproj", "WalletApi.Api/"]
COPY ["WalletApi.Application/WalletApi.Application.csproj", "WalletApi.Application/"]
COPY ["WalletApi.Domain/WalletApi.Domain.csproj", "WalletApi.Domain/"]
COPY ["WalletApi.Infrastructure/WalletApi.Infrastructure.csproj", "WalletApi.Infrastructure/"]

# Restore
RUN dotnet restore "WalletApi.Api/WalletApi.Api.csproj"

# Copy all source
COPY . .

# Build
WORKDIR /src/WalletApi.Api
RUN dotnet build "WalletApi.Api.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "WalletApi.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

# Health check
HEALTHCHECK --interval=30s --timeout=10s --start-period=15s --retries=3 \
  CMD curl -f http://localhost:8080/api/health || exit 1

ENTRYPOINT ["dotnet", "WalletApi.Api.dll"]
