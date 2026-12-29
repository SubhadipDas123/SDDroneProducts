#!/bin/bash

# Backend API launcher — runs the .NET API on port 5200
# Usage: ./scripts/backend.sh

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
PROJECT_DIR="$(dirname "$SCRIPT_DIR")"

cd "$PROJECT_DIR"

echo "============================================"
echo "  Drone Products — Backend API"
echo "  Port : 5570"
echo "=====a======================================="

export PATH="$HOME/.dotnet:$PATH"
ASPNETCORE_URLS="http://localhost:5570" \
ASPNETCORE_ENVIRONMENT="Development" \
dotnet run --no-launch-profile --project "$PROJECT_DIR/DroneProductsApi.csproj" --urls "http://localhost:5570"
