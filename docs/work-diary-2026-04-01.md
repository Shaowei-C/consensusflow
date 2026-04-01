# ConsensusFlow 工作日記（2026-04-01）

> 目的：記錄今天在 `C:\Dev\ConsensusFlow` 發生的事、時間點、產出，以及踩到的坑。

---

## 約 14:28（06:28 UTC）— 嘗試用 omx 跑 MVP Foundation，**失敗**

### 任務目標
用 omx（autopilot 模式）自動執行 ConsensusFlow 第一個可執行 MVP foundation，包含：
- `.NET 8` modular monolith backend
- PostgreSQL + EF Core
- RabbitMQ（僅 async/event boundary）
- mock bot integration
- mock write-back API
- 核心 workflow endpoints
- sample seed data
- 本地執行說明

### omx 執行紀錄
omx log 顯示啟動了多個 session，均短暫結束：
- `omx-1775024887456-frpxgk`：06:28 啟動，約 5 秒即結束（`session_end`）
- `omx-1775025013987-oux7ro`：06:30 啟動，約 17 秒即結束
- `omx-1775025079923-f5eclx`：06:31 啟動（無 session_end，可能被後一個取代）
- `omx-1775026242867-19cw1b`：06:50 啟動（最後一次嘗試）

所有 session 都沒有實質產出。雖然 omx notepad 有記錄 autopilot 啟動意圖（06:33），也產生了 context snapshot（`consensusflow-mvp-foundation-20260401T064000Z.md`），但 src/ 目錄下只有骨架結構，沒有完成的 MVP 實作。

### 目前 src 狀態（omx 結束後）
- `ConsensusFlow.Api` 有基本骨架（`Program.cs`、`AppDbContext.cs`、各 Module 資料夾）
- `ConsensusFlow.MockWriteBackApi` 存在但內容未知
- 沒有可執行的 seed data、migration、run guide

### 結論
omx 這次沒有成功完成任務。原因不明確（可能是 session timeout、context 不足、或 autopilot 模式限制）。決定換用 **Claude CLI（claude code）** 繼續推進。

---

## 約 15:32 — 改用 Claude CLI 繼續

切換策略：由 Vex 直接用 `sessions_spawn(runtime="acp")` 啟動 Claude Code session，帶入完整 context，把 MVP 做到完整可用狀態。

目標不變：
1. src/ 下有可編譯、可執行的 .NET 8 modular monolith
2. EF Core migration + PostgreSQL schema
3. RabbitMQ async handler（soft-wired，本地可選）
4. Mock bot / mock write-back
5. Sample seed data
6. docker-compose 可一鍵啟動 PostgreSQL + RabbitMQ
7. README 有完整本地執行步驟

---

## 2026-04-01 下午（branch: vex/omx-bootstrap）— 補強 mock toggle 與 AI 介面

基於 0401task.md 的 P0/P1/P2 項目，由 Vex / Claude Code 執行。

### 完成項目

**commit `6f1e155`** — WriteBack mock toggle + HttpWriteBackService + MockWriteBackApi endpoint
- `appsettings.json` 加 `ConsensusFlow:WriteBack:UseMock: true`
- `IntegrationsModule` 加 `HttpWriteBackService`（真實 HTTP POST），DI 依 flag 切換
- `MockWriteBackApi/Program.cs` 補 `POST /api/mock-writeback/records`，回 202 + correlationId
- MockWriteBackApi launchSettings port 修正 5195 → **5281**（對齊 appsettings BaseUrl）

**commit `8ce2b5f`** — IAiService 介面 + MockAiService + Closure /finalize 接入
- 定義 `IAiService`（`EvaluateTopicReadinessAsync` + `SummarizeCaseAsync`）
- AiModule 的 heuristic 邏輯搬入 `MockAiService`
- `appsettings.json` 加 `ConsensusFlow:AI:UseMock: true`
- Closure `/finalize` 改用 `IAiService.SummarizeCaseAsync`

**commit `5c3097d`** — HttpAiService，支援 OpenAI-compatible Chat Completions
- `HttpAiService` 實作 `IAiService`，POST 到 `{BaseUrl}/v1/chat/completions`
- 相容 OpenAI / Azure OpenAI / LM Studio / Ollama 等端點
- appsettings 加 `AI.BaseUrl` / `AI.ApiKey` / `AI.Model` / `AI.TimeoutSeconds`
- `AI:ApiKey` 為空時拋出明確錯誤（不靜默降級）

### 目前未完成（留下週）
- `HttpAiService` 真實 LLM 端對端測試（需 ApiKey）
- `docs/modules.md`（見下一個 commit）
- 原任務文件所列其他假端點（`/ai/summarize` 等）不存在於 codebase，暫不新增

### 發現的文件與程式碼不一致
- `0401task.md` 描述 `/ai/summarize`, `/ai/suggest-topics`, `/ai/classify-message`, `/ai/draft-response` → 這些端點不存在於 AiModule
- `0401task.md` 說 DB 是 SQLite → 實際是 **PostgreSQL**
- `0401task.md` 說 `/finalize` 的 `review` 端點 → 不存在（`/close` 包含 write-back 邏輯）

---
