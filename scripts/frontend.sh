#!/bin/bash

# Frontend (MVC Views) launcher
# Usage: ./scripts/frontend.sh

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
PROJECT_DIR="$(dirname "$SCRIPT_DIR")"

cd "$PROJECT_DIR"

echo "============================================"
echo "  Drone Products — Frontend (MVC)"
echo "  Port : 5560"
echo "  API  : http://localhost:5560"
echo "============================================"

export PATH="$HOME/.dotnet:$PATH"
ASPNETCORE_URLS="http://localhost:5560" \
ASPNETCORE_ENVIRONMENT="Development" \
dotnet run --no-launch-profile --project "$PROJECT_DIR/DroneProductsApi.csproj" --urls "http://localhost:5560"
