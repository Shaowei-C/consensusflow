# ConsensusFlow — 工作狀態追蹤

> 最後更新：2026-04-01
> 分支：`vex/omx-bootstrap`（相對 main 領先 N commits，尚未 push）

---

## 當前狀態：可開機，可呼叫 API，mock toggle 完整

| 服務 | 狀態 | Port |
|---|---|---|
| ConsensusFlow.Api | ✅ 可編譯執行 | 5123 |
| ConsensusFlow.Portal | ✅ 可編譯執行 | 5124 |
| ConsensusFlow.MockWriteBackApi | ✅ 可編譯執行 | 5281 |
| PostgreSQL（docker） | 需手動啟動 | 5432 |
| RabbitMQ（docker） | 需手動啟動，失敗 no-op | 5672 |

---

## 完成工作單元（2026-04-01，branch: vex/omx-bootstrap）

### 早期 commit（MVP 建立）

| Commit | 說明 |
|---|---|
| `e2515e0` | AI、Closure、Integrations 模組，MVP 可編譯 |
| `155d977` | 升級 .NET 10 / EF Core 9，InitialCreate migration |
| `45b5006` | ConsensusFlow.Portal ASP.NET Core MVC 管理介面 |
| `8579ca6` | .gitignore 更新，廢棄 React SPA |
| `ddb53ef` | 移除廢棄 React SPA frontend |

### 今日 commit（mock toggle 補強）

| Commit | 說明 |
|---|---|
| `6f1e155` | WriteBack UseMock toggle + HttpWriteBackService + MockWriteBackApi endpoint |
| `8ce2b5f` | IAiService 介面 + MockAiService + Closure /finalize 接入 |
| `5c3097d` | HttpAiService（OpenAI-compatible Chat Completions） |
| `105be0d` | docs: modules.md + work-diary-2026-04-01 |

---

## 目前 Mock / 真實 切換狀態

| 服務 | 目前 | 切換方式 |
|---|---|---|
| AI 評估（`IAiService`） | 🔴 Mock（heuristic） | `ConsensusFlow:AI:UseMock: false` + 設定 ApiKey |
| WriteBack（`IWriteBackService`） | 🔴 Mock（只 log） | `ConsensusFlow:WriteBack:UseMock: false` + 啟動 MockWriteBackApi |
| BotGroup（`IBotGroupService`） | 🔴 Mock（只 log） | 尚無真實實作 |
| RabbitMQ（`IWorkflowEventBus`） | 🟡 軟連線 no-op | 啟動 RabbitMQ 即自動啟用 |

---

## 下一步（優先順序）

### 近期（下週）

- [ ] **HttpAiService 端對端測試**：設定 `AI:ApiKey`，實際打 LLM API，確認 `EvaluateTopicReadinessAsync` 的 JSON parse 正確
- [ ] **WriteBack 真實模式驗證**：同時啟動 Api + MockWriteBackApi，設 `WriteBack:UseMock:false`，跑 `/close` 確認 HTTP POST 成功
- [ ] **Migration schema 確認**：執行 `dotnet ef migrations list` 確認 Migration 完整

### 之後（下一 sprint）

- [ ] **RabbitMQ 消費端**：建立 queue binding，處理 `CaseReleasedIntegrationRequested` 事件
- [ ] **BotGroupService 真實串接**：確認群組平台（Teams / LINE / Telegram），定義 API 合約
- [ ] **真實 ERP WriteBack**：確認目標系統 API 合約，替換 MockWriteBackApi 目標

### 目前不做

- `/ai/summarize` 等端點 — 任務文件描述的端點，codebase 中不存在，做了無法驗證
- Auth — 第一版設計決策排除

---

## 已知問題 / 技術債

| 問題 | 嚴重度 | 說明 |
|---|---|---|
| 0401task.md 描述 SQLite | 低 | 實際是 PostgreSQL，任務文件有誤 |
| 0401task.md 列出不存在的 AI 端點 | 低 | `/ai/summarize` 等不存在，不需實作 |
| WriteBack `/close` 錯誤處理 | 低 | `HttpWriteBackService` 失敗會拋 exception → 500，WriteBackRecord 不會被存入 DB |
| IBotGroupService 無真實實作 | 中 | Seed data 呼叫 Mock，群組建立完全假的 |
| HttpAiService JSON 解析脆弱 | 中 | LLM 輸出非嚴格 JSON 時 `EvaluateTopicReadinessAsync` 會拋 exception |

---

## 本地啟動步驟（快速參考）

```bash
# 1. 啟動基礎設施
docker compose up -d

# 2. 啟動 Api（自動執行 migration + seed）
dotnet run --project src/ConsensusFlow.Api

# 3. 啟動 Portal（另開 terminal）
dotnet run --project src/ConsensusFlow.Portal

# 4. 啟動 MockWriteBackApi（若需要測試 WriteBack 真實模式）
dotnet run --project src/ConsensusFlow.MockWriteBackApi

# Swagger
open http://localhost:5123/swagger
```
