# Docker Image — DroneProductsApi

Multi-stage Docker image for the ASP.NET Core 6.0 Drone Products store (MVC + Web API + SQLite).

> **Note:** Docker Desktop on this Mac can't start (incompatible with the installed macOS version),
> so the image could not be built here. Run the commands below on any Docker-capable machine
> (or fix Docker Desktop by upgrading macOS / installing an x86-compatible Docker version).

## Build the image

```bash
cd DroneProductsApi
docker build -t droneproductsapi:latest .
```

The multi-stage build:
1. **`sdk:6.0` stage** — restores NuGet packages (cached as long as the `.csproj` doesn't change) and publishes a Release build.
2. **`aspnet:6.0` runtime stage** — copies only the published output, runs as non-root `appuser`, stores SQLite in `/app/data`.

## Run the container

```bash
docker run -d \
  --name droneproducts-api \
  -p 5600:8080 \
  -v droneproducts-data:/app/data \
  -e ASPNETCORE_ENVIRONMENT=Development \
  droneproductsapi:latest
```

Then open:

| URL | What |
|---|---|
| http://localhost:5600/DroneProducts | Store front (MVC) |
| http://localhost:5600/OrderForm.html | Drone order form |
| http://localhost:5600/DroneProducts/Stripe_Payment | Stripe payment page |
| http://localhost:5600/swagger | API docs (Development mode) |
| http://localhost:5600/api/ApiDroneProducts | Products API |
| http://localhost:5600/api/ApiDroneProducts/bulk/price | Bulk inventory endpoints |

## Or use docker compose

```bash
docker compose up -d --build
```

## Save / share the image

```bash
# Export to a single .tar you can share or load elsewhere
docker save -o droneproductsapi.tar droneproductsapi:latest

# On the target machine
docker load -i droneproductsapi.tar

# Or push to a registry (Docker Hub)
docker tag droneproductsapi:latest <your-dockerhub-user>/droneproductsapi:latest
docker push <your-dockerhub-user>/droneproductsapi:latest
```

## Files

- `Dockerfile` — multi-stage build (SDK 6.0 → ASP.NET 6.0 runtime, non-root, healthcheck)
- `.dockerignore` — keeps `bin/`, `obj/`, logs, `.DS_Store`, and local SQLite files out of the build context
- `docker-compose.yml` — one-command run with a persistent volume for the SQLite database
