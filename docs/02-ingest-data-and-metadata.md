# How to Feed Data and Metadata to OpenSearch

This project demonstrates ingestion from multiple sources by separating storage and indexing:

- Source of truth: PostgreSQL (`events`, `products`, `documents`)
- Files: local PDF folder (`storage/pdfs`)
- Search index: OpenSearch (`events`, `products`, `documents`)

## Supported metadata model

- Events: title, date/time, `day_of_week`, `month`, location, description
- Products: name, category, attributes (JSON), flavor tags, `is_carbonated`
- Documents: title, file name/path, company, `doc_type`, `month`, extracted content

## Ingestion pipeline flow

1. Seed PostgreSQL entities in English (`App.Data.Seed.DataSeeder`)
2. Generate PDF files (`App.Indexer.PdfCorpusBuilder`)
3. Extract PDF text (`App.Indexer.OpenSearchIndexer`)
4. Build `search_text` and vector embedding
5. Bulk upsert into OpenSearch with metadata fields

## Run ingestion

```powershell
dotnet run --project src/App.Indexer/App.Indexer.csproj `
  --Indexer:EventsCount=120 `
  --Indexer:ProductsCount=220 `
  --Indexer:DocumentsCount=120
```

## Mapping strategy (important)

- Use text fields for BM25: `search_text`, `description`, `content`
- Use structured fields for filtering: `day_of_week`, `month`, `company`, `doc_type`, `is_carbonated`
- Use vector field for semantic search: `embedding` (`knn_vector`)

Current demo data is localized for US/Los Angeles examples to match the UI and parser behavior.
