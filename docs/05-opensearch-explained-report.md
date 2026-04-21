# OpenSearch in This Project: Short Beginner Report

## 1) Goal

The main goal of OpenSearch in this project is to provide fast and relevant search across three data domains:

- events
- products
- documents (including PDF content)

Instead of searching only by exact words, the system combines classic text search and semantic (meaning-based) search.

## 2) What OpenSearch does here

OpenSearch is the search engine layer between your raw data and the user interface:

- PostgreSQL stores source business data.
- OpenSearch stores search-ready indices.
- API sends structured search queries to OpenSearch.
- Web UI displays ranked results.

In practice, OpenSearch answers: "Which records are the most relevant to this user request?"

## 3) End-to-end flow

1. Data is generated/seeded into PostgreSQL (`events`, `products`, `documents`).
2. `App.Indexer` reads this data and prepares search text.
3. The indexer requests embeddings from Ollama (`/api/embeddings`).
4. The indexer writes documents to OpenSearch indices (`events`, `products`, `documents`).
5. User enters a query in the web UI.
6. `OllamaQueryParser` extracts intent and filters (for example weekday, company, month).
7. `HybridSearchService` sends a hybrid query to OpenSearch:
   - BM25 lexical match (`multi_match`)
   - vector kNN (`embedding`)
   - strict metadata filters
8. API returns ranked results to the UI.

## 4) Why this approach is useful

- Better relevance than SQL `LIKE`.
- Supports both exact matches and semantic matches.
- Fast filtering by metadata fields (`day_of_week`, `doc_type`, `is_carbonated`, etc.).
- Scales better as data volume grows.

## 5) Example from this project

User query:

`did I send Diatom an invoice for March?`

Parser output idea:

- intent: `documents`
- filters:
  - `company=diatom`
  - `docType=invoice`
  - `month=3`

OpenSearch then searches the `documents` index and returns the most relevant invoice records and linked PDF files.

## 6) Visual scheme

```mermaid
flowchart LR
    A[PostgreSQL<br/>events/products/documents] --> B[App.Indexer]
    B --> C[Ollama Embeddings<br/>/api/embeddings]
    C --> B
    B --> D[OpenSearch Indices<br/>events/products/documents]
    E[Web UI<br/>user query] --> F[App.Api]
    F --> G[OllamaQueryParser<br/>intent + filters]
    G --> F
    F --> D
    D --> F
    F --> E
```

## 7) One-line summary

In this project, OpenSearch is the core search brain: it indexes prepared data and returns the most relevant results using hybrid (text + vector + filters) search.

