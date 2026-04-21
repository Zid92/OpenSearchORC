# How to Install OpenSearch (Local, Docker)

## Prerequisites

- Docker Desktop is running
- Ports `9200`, `5601`, `5432`, and `11434` are available

## Steps

1. Copy the env file:

```powershell
Copy-Item infra/.env.example infra/.env
```

2. Start infrastructure:

```powershell
docker compose --env-file infra/.env -f infra/docker-compose.yml up -d
```

3. Verify OpenSearch:

```powershell
curl http://localhost:9200
```

4. Open OpenSearch Dashboards:

- [http://localhost:5601](http://localhost:5601)

## Verify the project stack

After infrastructure is up, you can run:

```powershell
dotnet run --project src/App.Indexer/App.Indexer.csproj `
  --Indexer:EventsCount=120 `
  --Indexer:ProductsCount=220 `
  --Indexer:DocumentsCount=120
```

Then check index counts:

```powershell
(Invoke-RestMethod -Method Get -Uri "http://localhost:9200/events/_count").count
(Invoke-RestMethod -Method Get -Uri "http://localhost:9200/products/_count").count
(Invoke-RestMethod -Method Get -Uri "http://localhost:9200/documents/_count").count
```

Expected values for the current demo setup:
- `events`: `120`
- `products`: `220`
- `documents`: `120`

## Notes

- Security plugin is disabled in this MVP for local development.
- Single-node mode is enabled (`discovery.type=single-node`).
