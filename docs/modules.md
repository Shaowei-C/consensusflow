# ConsensusFlow — 模組狀態文件

> 最後更新：2026-04-01
> 圖例：🟢 真實可用 ｜ 🟡 骨架/半真實 ｜ 🔴 Mock/假的

---

## 後端 API（`ConsensusFlow.Api`）

### 🟢 Cases 模組（`Modules/Cases/`）

- `POST /api/cases` — 建立案件，走 DB
- `GET /api/cases` / `GET /api/cases/{id}` — 查詢，走 DB
- `PUT /api/cases/{id}/assign` — 指派負責人，走 DB
- `POST /api/cases/{id}/topics` — 新增議題，走 DB
- `GET /api/cases/{id}/topics` — 取得議題列表，走 DB
- `POST /api/cases/{id}/topics/{code}/confirm` — 確認議題，走 DB
- `POST /api/cases/{id}/topics/{code}/block` — 標記阻擋，走 DB
- `POST /api/cases/{id}/messages` — 送出訊息，走 DB
- `GET /api/cases/{id}/messages` — 取得訊息，走 DB

### 🟢 Templates 模組（`Modules/Templates/`）

- `POST /api/templates` / `GET /api/templates` / `GET /api/templates/{id}` — 範本 CRUD，走 DB

### 🟢 Audit 模組（`Modules/Audit/`）

- `GET /api/cases/{id}/audit` — 查詢稽核紀錄，走 DB
- 所有模組操作自動寫入 `AuditEntry`

### 🟢 Closure 模組（`Modules/Closure/`）

- `POST /api/cases/{id}/finalize` — 生成最終輸出草稿，透過 `IAiService.SummarizeCaseAsync` 生成摘要
- `GET /api/cases/{id}/finalize` — 取得最新草稿
- `POST /api/cases/{id}/close` — 結案 + 寫回，透過 `IWriteBackService.WriteResultAsync`

### 🟡 AI 模組（`Modules/AI/`）

- `POST /api/cases/{id}/ai/check` — 議題就緒度評估，透過 `IAiService.EvaluateTopicReadinessAsync`
- `GET /api/cases/{id}/ai/latest` — 最新評估結果

**IAiService 實作切換（`ConsensusFlow:AI:UseMock`）：**

| 值 | 實作 | 說明 |
|---|---|---|
| `true`（預設）| `MockAiService` | Heuristic 統計邏輯，不呼叫 LLM |
| `false` | `HttpAiService` | OpenAI-compatible Chat Completions API |

`HttpAiService` 所需設定：
```json
"AI": {
  "UseMock": false,
  "BaseUrl": "https://api.openai.com",
  "ApiKey": "<你的 API Key>",
  "Model": "gpt-4o-mini",
  "TimeoutSeconds": 30
}
```

### 🟡/🔴 Integrations 模組（`Modules/Integrations/`）

- `GET /api/integrations/status` — 回傳當前服務實作名稱

**IWriteBackService 實作切換（`ConsensusFlow:WriteBack:UseMock`）：**

| 值 | 實作 | 說明 |
|---|---|---|
| `true`（預設）| `MockWriteBackService` | 只 log，不發 HTTP |
| `false` | `HttpWriteBackService` | POST 到 `BaseUrl + EndpointPath` |

**IBotGroupService：** 目前只有 `MockBotGroupService`，不呼叫外部系統。

---

## MockWriteBackApi（`ConsensusFlow.MockWriteBackApi`）

模擬 ERP WriteBack 接收端，port 5281。

- `GET /` — health check
- `POST /api/mock-writeback/records` — 接收回寫請求，log + 回 202 Accepted + correlationId

---

## Portal（`ConsensusFlow.Portal`）

ASP.NET MVC 前端入口，對接後端 API。

---

## 基礎設施

| 元件 | 狀態 | 說明 |
|---|---|---|
| PostgreSQL | 🟢 真實 | EF Core + Migration，startup 自動 `MigrateAsync` |
| RabbitMQ | 🟡 軟連線 | 連線失敗自動降為 no-op，消費端未建立 |
| Seed Data | 🟢 真實 | `SeedDataInitializer`，呼叫 `IBotGroupService`（目前 Mock） |

---

## 不存在的端點（0401task.md 描述有誤）

以下端點在任務文件中提及，但**實際不存在於 codebase**：

- `/api/cases/{id}/ai/summarize`
- `/api/cases/{id}/ai/suggest-topics`
- `/api/cases/{id}/ai/classify-message`
- `/api/cases/{id}/ai/draft-response`
- `/api/integrations/trigger-bot`
- `/api/integrations/writeback`
- `/api/cases/{id}/finalize/review`（`/close` 包含 write-back 邏輯）
