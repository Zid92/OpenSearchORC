# Practical Hybrid Search Examples

## Example 1: Events by day

Input:

- `where can I spend time on Friday in Los Angeles?`

Expected parser output:

- `intent=events`
- `filters.dayOfWeek=friday`

Expected result:

- Friday events ranked by lexical + semantic score with Los Angeles locations

## Example 2: Products by taste + constraints

Input:

- `I want an orange drink that is not carbonated`

Expected parser output:

- `intent=products`
- `filters.isCarbonated=false`
- query rewrite includes orange drink semantics

Expected result:

- Orange juice or similar non-carbonated drinks

## Example 3: Document lookup by company + period

Input:

- `did I send Diatom an invoice for March?`

Expected parser output:

- `intent=documents`
- `filters.company=diatom`
- `filters.docType=invoice`
- `filters.month=3`

Expected result:

- Invoice PDF(s) for Diatom in March with direct file path

## Quick API test

```powershell
Invoke-RestMethod -Uri "http://localhost:5006/search" `
  -Method Post `
  -ContentType "application/json" `
  -Body '{"query":"I want an orange drink that is not carbonated","size":5}'
```

## Troubleshooting

- If no semantic hits: ensure embedding model is pulled in Ollama.
- If PDF docs are missing: run indexer again and verify files exist in `storage/pdfs`.
- If filters are too strict: inspect parsed JSON block in UI and relax parser prompt.
