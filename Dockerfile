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

# curl dipakai untuk HEALTHCHECK (image default tidak menyertakannya)
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

# Copy seluruh source (bin/obj/publish dibuang oleh .dockerignore)
COPY --from=build /app/publish .

# Default port di dalam container
ENV ASPNETCORE_URLS=http://+:5000
ENV ASPNETCORE_ENVIRONMENT=Production
ENV DOTNET_CLI_TELEMETRY_OPTOUT=1

EXPOSE 5000

HEALTHCHECK --interval=30s --timeout=5s --start-period=30s --retries=5 \
  CMD curl -fsS http://127.0.0.1:5000/health >/dev/null || exit 1

ENTRYPOINT ["dotnet", "GuruAI.API.dll"]
