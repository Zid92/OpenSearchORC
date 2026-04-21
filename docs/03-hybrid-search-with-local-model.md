# How to Configure Hybrid Search with a Local Model

Hybrid search in this MVP combines:

- Lexical search (BM25 / `multi_match`)
- Semantic search (`knn` on `embedding`)
- Business filters (day, month, company, carbonated flag)

## Local model stack

- LLM parser: Gemma via Ollama (`/api/generate`)
- Embeddings: local embedding model via Ollama (`/api/embeddings`)

## Configuration

API config in `src/App.Api/appsettings.json`:

- `Llm:BaseUrl` -> Ollama endpoint
- `Llm:Model` -> chat/parser model
- `Llm:EmbeddingModel` -> embedding model
- `OpenSearch:BaseUrl` -> OpenSearch endpoint

Indexer config in `src/App.Indexer/appsettings.json`:

- `Indexer:EmbeddingModel`
- `Indexer:EmbeddingDimensions`
- `Indexer:OpenSearchBaseUrl`

## Query understanding behavior

`OllamaQueryParser` returns a structured JSON:

- `intent` (`events/products/documents`)
- `rewrittenQuery`
- `filters`
- `confidence`
- `boostTerms`

If confidence is low, API performs multi-index fallback search to reduce misses.

The parser rules are tuned for English examples, including:
- events by weekday (for example, `friday`)
- drinks and non-carbonated constraints
- invoice/company/month document lookups

## Hybrid query behavior

`HybridSearchService` builds a bool query:

- `must`: lexical `multi_match`
- `should`: `knn` vector similarity
- `filter`: strict metadata filters when detected

## API smoke test

```powershell
$body = @{ query = "where can I spend time on Friday in Los Angeles?"; size = 5 } | ConvertTo-Json
Invoke-RestMethod -Method Post -Uri "http://localhost:5006/search" -ContentType "application/json" -Body $body
```
