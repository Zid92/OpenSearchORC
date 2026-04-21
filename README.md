# Hybrid Search MVP (.NET + OpenSearch + Ollama)

## Quick start

1. Ensure Docker Desktop is running.
2. Run:

```powershell
.\scripts\run-demo.ps1
```

This script:
- starts PostgreSQL, OpenSearch, Dashboards, Ollama
- pulls Gemma and embedding models
- migrates and seeds data
- generates PDF files
- builds OpenSearch indices and runs full reindex
- starts API and Web app

## Endpoints

- API health: `http://localhost:5006/health`
- Search endpoint: `POST http://localhost:5006/search`
- Web UI: `http://localhost:5007`
- OpenSearch Dashboards: `http://localhost:5601`

## Verification queries

- `where can I spend time on Friday in Los Angeles?`
- `I want an orange drink that is not carbonated`
- `did I send Diatom an invoice for March?`

## Documentation pack

- `docs/01-install-opensearch.md`
- `docs/02-ingest-data-and-metadata.md`
- `docs/03-hybrid-search-with-local-model.md`
- `docs/04-practical-examples.md`
