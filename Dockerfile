# ═══════════════════════════════════════════
# DroneProductsApi — ASP.NET Core 6.0 MVC + Web API (SQLite)
# Multi-stage build → minimal, self-contained runtime image
#
# Build:   docker build -t droneproductsapi:latest .
# Run:     docker run -d -p 5600:8080 -e ASPNETCORE_ENVIRONMENT=Development droneproductsapi:latest
# Visit:   http://localhost:5600/DroneProducts
#
# Redis is provided by the `mcp/redis:latest` image (https://hub.docker.com/r/mcp/redis)
# see docker-compose.yml for the full stack (Redis + API).
# ═══════════════════════════════════════════

# ── Stage 1: build ─────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:6.0 AS build

WORKDIR /src

# Copy only the project file(s) first to leverage Docker layer caching:
# NuGet restore runs again only when the .csproj changes.
COPY ["DroneProductsApi.csproj", "./"]
RUN dotnet restore "DroneProductsApi.csproj"

# Copy the rest of the source and publish a release build
COPY . .
RUN dotnet publish "DroneProductsApi.csproj" \
    -c Release \
    -o /app/publish \
    --no-restore

# ── Stage 2: runtime ───────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:6.0 AS final
WORKDIR /app

# Run as a non-root user (good practice for containers)
RUN adduser --disabled-password --uid 1001 appuser && chown -R appuser /app
USER appuser

COPY --from=build /app/publish .

# SQLite database lives in /app/data — mount a volume here to persist it:
#   -v droneproducts-data:/app/data
RUN mkdir -p /app/data
VOLUME ["/app/data"]

# Expose the port the app listens on inside the container
ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    ConnectionStrings__Redis=redis:6379 \
    Redis__Url=redis://redis:6379 \
    DOTNET_EnableDiagnostics=0
EXPOSE 8080

# Health probe (uses the products endpoint as a liveness check)
HEALTHCHECK --interval=30s --timeout=5s --start-period=15s --retries=3 \
    CMD ["/bin/sh", "-c", "command -v curl >/dev/null && curl -fsS http://localhost:8080/api/ApiDroneProducts || exit 1"]

ENTRYPOINT ["dotnet", "DroneProductsApi.dll"]