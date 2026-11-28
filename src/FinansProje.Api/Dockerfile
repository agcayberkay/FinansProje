# API imajı — çok aşamalı (multi-stage) build: derleme SDK'da, çalışma küçük runtime imajında.
# Build context: repo kökü (docker compose: context ".", dockerfile "src/FinansProje.Api/Dockerfile").

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Önce sadece proje dosyaları: kod değişse bile paket restore katmanı önbellekten gelir.
COPY src/FinansProje.Domain/FinansProje.Domain.csproj src/FinansProje.Domain/
COPY src/FinansProje.Application/FinansProje.Application.csproj src/FinansProje.Application/
COPY src/FinansProje.Infrastructure/FinansProje.Infrastructure.csproj src/FinansProje.Infrastructure/
COPY src/FinansProje.Api/FinansProje.Api.csproj src/FinansProje.Api/
RUN dotnet restore src/FinansProje.Api/FinansProje.Api.csproj

COPY src/ src/
RUN dotnet publish src/FinansProje.Api/FinansProje.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app .

# Root olmayan kullanıcı (imajdaki hazır "app" kullanıcısı).
USER $APP_UID
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "FinansProje.Api.dll"]
