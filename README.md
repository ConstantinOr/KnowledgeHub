# KnowledgeHub

**Open source demo** of a local **RAG** pipeline: ingest documents → overlapping chunks → embeddings → **Qdrant** (with ACL metadata) → grounded answers via **Ollama**.

Not a production system — a teaching / portfolio example of retrieval-augmented generation on .NET + React with no paid API keys.

## What this demonstrates

| Piece | Implementation |
|-------|----------------|
| Document ingest | `.txt`, `.md`, `.pdf` (PdfPig text extract) |
| Chunking | Sliding window **1000** chars, overlap **200** |
| Embeddings | Ollama `nomic-embed-text` (768-dim) |
| Vector DB | Qdrant + payload indexes |
| Access metadata | `tenant_id`, `allowed_roles[]`, `allowed_user_ids[]` filtered at query time |
| Generation | Ollama `llama3.2` with retrieved context + sources |
| Architecture | Clean Architecture (Domain / Application / Infrastructure / Api) |
| UI | React + Vite console (ingest + chat) |

```text
Upload → Parse → Overlap-chunk → Embed → Upsert(Qdrant + ACL)
Query  → Embed → Filter search → Prompt + context → LLM answer + sources
```

## Stack

- **.NET 10** Minimal API
- **Qdrant** (gRPC `:6334`)
- **Ollama** (embeddings + chat)
- **React + Vite + TypeScript** (`web/`)
- Docker Compose for Qdrant + Ollama

## Project layout

```text
src/
  KnowledgeHub.Domain/          # chunks, ACL metadata, payload keys
  KnowledgeHub.Application/     # ports + DTOs
  KnowledgeHub.Infrastructure/  # Qdrant, Ollama, PdfPig, chunker, use cases
  KnowledgeHub.Api/             # HTTP endpoints
tests/
  KnowledgeHub.Infrastructure.Tests/
web/                            # React UI
docker/docker-compose.yml       # qdrant + ollama
```

## Quick start

**1. Infra**

```bash
cd docker
docker compose up -d

docker exec -it ai-ollama ollama pull nomic-embed-text
docker exec -it ai-ollama ollama pull llama3.2
```

**2. API** (http://localhost:5073)

```bash
cd src/KnowledgeHub.Api
ASPNETCORE_URLS=http://127.0.0.1:5073 dotnet run --launch-profile http
```

> On macOS, system services often own `:5000`. Prefer `5073` as above / launch profile `http`.

**3. UI** (http://localhost:5173)

```bash
cd web
npm install
npm run dev
```

Vite proxies `/api` → `http://localhost:5073`.

## Tests

```bash
dotnet test
```

Covers overlapping text chunking and Qdrant ACL filter construction.

## Web UI

1. Set **Tenant** (required). Optional **User ID** / **Roles** for filtered retrieval.
2. **Ingest** a `.txt` / `.md` / `.pdf`. Optional document ACL fields control who can retrieve it.
3. **Ask** — RAG answer with expandable source chunks.

Empty `allowedRoles` + `allowedUserIds` on upload = **public within tenant**.

## API

### `POST /api/documents`

`multipart/form-data`:

| Field | Notes |
|-------|--------|
| `file` | `.txt`, `.md`, `.pdf` (text PDFs only; no OCR) |
| `tenantId` | required |
| `documentName` | optional |
| `allowedRoles` / `allowedUserIds` | optional CSV |

### `POST /api/search` · `POST /api/rag/query`

```json
{
  "query": "what is RAG?",
  "tenantId": "acme",
  "userId": "u1",
  "roles": ["viewer"],
  "limit": 5
}
```

RAG response: `{ "answer": "...", "sources": [ ... ] }`.

## Design notes / limitations (intentional for a demo)

- ACL is **request-scoped demo metadata**, not real authentication/authorization.
- Scanned / image-only PDFs are not supported (no OCR).
- No relational document store yet — chunk metadata lives in Qdrant payload.

## License

MIT — see [LICENSE](LICENSE).
