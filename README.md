# ConsensusFlow

## Project Summary
ConsensusFlow is a collaboration workflow system for structured, traceable cross-department discussions. It starts from a predefined business form (for example, a COF request for a specific part number), creates a dedicated discussion group through the existing bot API, monitors the group conversation, detects unresolved items, and writes the finalized conclusions back into the system in a standardized format.

## Why this project exists
Teams often discuss requirements in Zoom or chat groups, but the final decisions are scattered across messages and are hard to write back into operational systems. ConsensusFlow turns those discussions into a guided process:

1. Start from a predefined form template
2. Open a dedicated discussion group for the stakeholders
3. Track conversation progress and pending questions
4. Summarize outcomes into a required output structure
5. Close the case and dissolve the group when everything is confirmed

## Core Idea
The system combines:
- structured forms
- temporary discussion groups
- AI-assisted issue checking and summarization
- workflow status tracking
- automated closure

## Initial Scope
- Create a case from a custom form template
- Generate and release a discussion group using the existing bot API
- Receive and archive group messages
- Check whether required discussion items are complete
- Support active/manual completion checks by users
- Support passive/AI-driven completion checks
- Produce a final structured result
- Mark the case closed and dissolve the group

## Suggested Working Name
**ConsensusFlow**

Why this name:
- "Consensus" = discussion, confirmation, alignment
- "Flow" = process-driven workflow from form -> discussion -> closure
- Easy to explain in English and Chinese contexts

---

## Static Prototype (v0 Demo)

A static HTML prototype is available in the `prototype/` folder for internal demo purposes.

**How to open:**

Simply open `prototype/index.html` in any modern browser — no server required.

```
prototype/index.html
```

All navigation links between pages work via relative paths. No internet connection needed.

**Pages included:**

| 頁面 | 檔案 |
|------|------|
| 儀表板 | `index.html` |
| 案件列表 | `cases.html` |
| 建立案件 | `case-create.html` |
| 案件詳情 | `case-detail.html` |
| 議題追蹤 | `topic-tracking.html` |
| 訊息時間軸 | `message-timeline.html` |
| AI 待辦檢核 | `ai-check.html` |
| 最終輸出／結案 | `final-output.html` |
| 表單範本管理 | `templates.html` |
| 群組整合狀態 | `group-status.html` |

All UI text is in Traditional Chinese. Fake data based on a COF request workflow scenario.

---

## Local Development Setup

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/)

### 1. Start infrastructure services

```bash
docker compose up -d
```

This starts:
- PostgreSQL 16 on port 5432 (db: `consensusflow`, user: `cf`, password: `cf_local`)
- RabbitMQ 3 with management UI on ports 5672 / 15672

RabbitMQ management UI: http://localhost:15672 (guest/guest)

### 2. Apply database migrations

```bash
dotnet ef database update --project src/ConsensusFlow.Api
```

This runs the `InitialCreate` migration and seeds 2 templates + 1 sample case automatically on first startup.

### 3. Run the API

```bash
dotnet run --project src/ConsensusFlow.Api
```

The API starts on:
- https://localhost:7001 (HTTPS)
- http://localhost:5001 (HTTP)

### 4. Swagger UI

Open in browser: **http://localhost:5001/swagger**

Available endpoint groups:
- **Templates** — POST/GET /api/templates
- **Cases** — POST/GET /api/cases, GET /api/cases/{id}
- **Cases** — POST /api/cases/{id}/release, /messages/mock-ingest, /topics/{topicId}/confirm
- **AI** — POST /api/cases/{id}/ai/check
- **Closure** — POST /api/cases/{id}/finalize, /close
- **Audit** — GET /api/cases/{id}/audit
- **Integrations** — GET /api/integrations/status

### Notes
- RabbitMQ connection is optional — the app falls back to a no-op publisher if RabbitMQ is unavailable
- Bot group integration and write-back are mock implementations (console log only)
- Seed data is inserted automatically if the database is empty

---

## Frontend UI (React)

A React + Vite + TypeScript frontend is available in the `frontend/` folder. It connects to the API at `http://localhost:5123` and provides a full UI for all pages in the prototype.

### Prerequisites
- Node.js 18+

### Run the frontend

```bash
cd frontend && npm install && npm run dev
```

Opens at **http://localhost:5173**

The frontend proxies `/api` requests to `http://localhost:5123`, so the API must be running first.

### Pages

| Route | 說明 |
|-------|------|
| `/` | 儀表板 |
| `/cases` | 案件列表 |
| `/cases/new` | 建立案件（3 步驟） |
| `/cases/:id` | 案件詳情 |
| `/cases/:id/topics` | 議題追蹤 |
| `/cases/:id/messages` | 訊息時間軸 |
| `/cases/:id/ai` | AI 待辦檢核 |
| `/cases/:id/finalize` | 最終輸出／結案 |
| `/templates` | 表單範本管理 |
| `/integrations` | 群組整合狀態 |
