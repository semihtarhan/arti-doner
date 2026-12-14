#!/bin/sh
# Çalışma zamanı portunu belirler:
#   Render  -> PORT ortam değişkenini kendisi verir.
#   Yerel   -> PORT yoksa 8080 kullanılır.
set -e

PORT="${PORT:-8080}"

echo "Artı Döner başlatılıyor → http://0.0.0.0:${PORT}"

exec dotnet /app/arti-doner.dll --urls "http://0.0.0.0:${PORT}"
