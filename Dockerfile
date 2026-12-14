# syntax=docker/dockerfile:1

# ---------- Derleme aşaması ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Önce yalnızca proje dosyası: paket geri yüklemesi katman önbelleğine girer.
COPY arti-doner.csproj ./
RUN dotnet restore arti-doner.csproj

# Sonra kaynak kod.
COPY . .
RUN dotnet publish arti-doner.csproj \
        -c Release \
        -o /app/publish \
        /p:UseAppHost=false \
        --no-restore

# ---------- Çalışma aşaması ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Canlı ortam varsayılanları. Render bunları kendi panelinden de geçersiz kılabilir.
ENV ASPNETCORE_ENVIRONMENT=Production
ENV DOTNET_RUNNING_IN_CONTAINER=true

COPY --from=build --chown=$APP_UID /app/publish ./
COPY --chown=$APP_UID docker/entrypoint.sh ./entrypoint.sh

RUN chmod +x ./entrypoint.sh

# Root olmayan kullanıcı (aspnet imajında hazır gelir).
USER $APP_UID

EXPOSE 8080

# Port, Render'ın PORT değişkeninden okunur; yerelde 8080'e düşer.
ENTRYPOINT ["./entrypoint.sh"]
