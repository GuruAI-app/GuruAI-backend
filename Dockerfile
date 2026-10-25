# ============================================================
# GuruAI Backend — multi-stage build (ASP.NET Core / .NET 10)
# Build : docker build -t ghcr.io/guruai-app/guruai-backend:latest .
# Run   : docker run -p 5000:5000 \
#           -e ConnectionStrings__DefaultConnection="Host=host.docker.internal;Port=5433;Database=GuruAIDb;Username=postgres;Password=mysecretpassword" \
#           ghcr.io/guruai-app/guruai-backend:latest
# ============================================================

# ---------- Stage 1: restore + publish ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore dulu agar layer cache dipakai saat hanya kode berubah
COPY GuruAI.API.csproj ./
RUN dotnet restore GuruAI.API.csproj

# Copy seluruh source (bin/obj/publish dibuang oleh .dockerignore)
COPY . .
RUN dotnet publish GuruAI.API.csproj -c Release -o /app/publish /p:UseAppHost=false

# ---------- Stage 2: runtime ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# NuGet package Pgvector butuh native lib dll; cukup salin hasil publish
COPY --from=build /app/publish .

# Default port di dalam container
ENV ASPNETCORE_URLS=http://+:5000
ENV ASPNETCORE_ENVIRONMENT=Production
ENV DOTNET_CLI_TELEMETRY_OPTOUT=1

EXPOSE 5000

HEALTHCHECK --interval=30s --timeout=5s --start-period=20s --retries=5 \
  CMD sh -c 'exec 3<>/dev/tcp/127.0.0.1/5000 && printf "GET /chapters HTTP/1.0\r\n\r\n" >&3 && head -1 <&3 | grep -q 200'

ENTRYPOINT ["dotnet", "GuruAI.API.dll"]
