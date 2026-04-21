param(
    [switch]$NoBuild
)

$ErrorActionPreference = "Stop"

Write-Host "Preparing environment files..."
if (!(Test-Path "infra/.env")) {
    Copy-Item "infra/.env.example" "infra/.env"
}

Write-Host "Starting infrastructure (Postgres/OpenSearch/Ollama)..."
docker compose --env-file "infra/.env" -f "infra/docker-compose.yml" up -d

Write-Host "Pulling Ollama models..."
docker exec hs_ollama ollama pull gemma3:4b
docker exec hs_ollama ollama pull nomic-embed-text

if (-not $NoBuild) {
    Write-Host "Building solution..."
    dotnet build OpenSearchORC.slnx
}

Write-Host "Running migrations + seed + indexing..."
dotnet run --project "src/App.Indexer/App.Indexer.csproj"

Write-Host "Starting API..."
Start-Process powershell -ArgumentList "-NoExit", "-Command", "cd '$PSScriptRoot\..'; dotnet run --project src/App.Api/App.Api.csproj"

Write-Host "Starting Web..."
Start-Process powershell -ArgumentList "-NoExit", "-Command", "cd '$PSScriptRoot\..'; dotnet run --project src/App.Web/App.Web.csproj"

Write-Host "Demo started."
Write-Host "API:  http://localhost:5006"
Write-Host "Web:  http://localhost:5007"
