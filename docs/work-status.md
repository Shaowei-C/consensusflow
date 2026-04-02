# ConsensusFlow — 工作狀態追蹤

> 最後更新：2026-04-02
> 分支：`vex/omx-bootstrap`（相對 main 領先 N commits，尚未 push）

---

## 當前狀態：Portal 案件管理流程已驗通

| 服務 | 狀態 | Port |
|---|---|---|
| ConsensusFlow.Api | ✅ 可編譯執行 | 5123 |
| ConsensusFlow.Portal | ✅ 可編譯執行 | 5124 |
| ConsensusFlow.MockWriteBackApi | ✅ 可編譯執行 | 5281 |
| PostgreSQL（docker） | 需手動啟動 | 5432 |
| RabbitMQ（docker） | 需手動啟動，失敗 no-op | 5672 |

---

## 完成工作單元

### 早期 commit（MVP + 範本管理）

| Commit | 說明 |
|---|---|
| `e2515e0` | AI、Closure、Integrations 模組，MVP 可編譯 |
| `155d977` | 升級 .NET 10 / EF Core 9，InitialCreate migration |
| `45b5006` | ConsensusFlow.Portal ASP.NET MVC 管理介面 |
| `6f1e155` | WriteBack UseMock toggle + HttpWriteBackService + MockWriteBackApi endpoint |
| `8ce2b5f` | IAiService 介面 + MockAiService + Closure /finalize 接入 |
| `5c3097d` | HttpAiService（OpenAI-compatible Chat Completions） |
| `587f980` | 範本清單加入篩選、搜尋、分頁功能 |
| `9c7492a` | 議題新增完成條件欄位（CompletionCriteria） |

### 案件管理重構（2026-04-02）

| Commit | 說明 |
|---|---|
| `a400d6d` | 測試專案 TFM 升至 net10.0，Portal ApiModels 補 CompletionCriteria |
| `bcdf6fa` | 新增 portal-roadmap.md |
| `bbb66fb` | AI UseMock 改 false，Model 改 gpt-5.4 |
| `3a3f9b8` | **fix**: create case AsNoTracking 修 DbUpdateConcurrencyException |
| `104ce9e` | release endpoint 移除多餘 includes；Detail 頁加「發起」按鈕 |
| `2ffed99` | **fix**: release 改用 db.DiscussionGroups.Add 修 DbUpdateConcurrencyException |
| 含其中 | employees/search proxy、案件欄位重構（移除 PartNumber 等）、CaseTopicOwner entity、SeedDataInitializer 移除、auto-release、Index/Detail UI 緊湊化 |

---

## 目前 Mock / 真實 切換狀態

| 服務 | 目前 | 切換方式 |
|---|---|---|
| AI 評估（`IAiService`） | 🟡 依 config | `ConsensusFlow:AI:UseMock: false` + 設定 ApiKey，Model: gpt-5.4 |
| WriteBack（`IWriteBackService`） | 🔴 Mock（只 log） | `ConsensusFlow:WriteBack:UseMock: false` + 啟動 MockWriteBackApi |
| BotGroup（`IBotGroupService`） | 🔴 Mock（只 log） | 尚無真實實作 |
| RabbitMQ（`IWorkflowEventBus`） | 🟡 軟連線 no-op | 啟動 RabbitMQ 即自動啟用 |

---

## 下一步

### 需釐清

- [ ] **Zoom 整合接口**：案件發起後呼叫 Zoom API 建群，Zoom Bot 訊息再觸發 AI — 接口設計尚待確認（見下方說明）

### 近期

- [ ] **HttpAiService 端對端測試**：設定 `AI:ApiKey`，實際打 LLM API，確認 `EvaluateTopicReadinessAsync` JSON parse 正確
- [ ] **WriteBack 真實模式驗證**：同時啟動 Api + MockWriteBackApi，設 `WriteBack:UseMock:false`，跑 `/close` 確認成功

### 之後

- [ ] **BotGroupService 真實串接（Zoom）**：確認 Zoom API 合約，實作 `HttpBotGroupService`
- [ ] **RabbitMQ 消費端**：建立 queue binding，處理 `CaseReleasedIntegrationRequested` 事件
- [ ] **真實 ERP WriteBack**：確認目標系統 API 合約

### 目前不做

- `/ai/summarize` 等端點 — 任務文件描述的端點，codebase 中不存在，做了無法驗證
- Auth — 第一版設計決策排除

---

## Zoom 整合流程（待設計）

```
案件發起
  → API release endpoint
  → 發佈 CaseReleasedIntegrationRequested 事件（RabbitMQ）
  → [消費端] IBotGroupService.CreateGroupAsync()
     → 目前：MockBotGroupService（只 log）
     → 待實作：HttpBotGroupService → Zoom API 建立群組
  → 取得 externalGroupId，更新 DiscussionGroup.ExternalGroupId / Status=Active

群組訊息接收
  → Zoom Bot Webhook → /api/cases/{id}/messages/mock-ingest（目前測試用）
  → 待實作：真實 Webhook endpoint
  → 儲存 GroupMessage，發佈 CaseMessageIngested 事件
  → [消費端] 觸發 AI 自動分析（目前需手動 POST /ai/check）
```

**現況：** 整段流程的介面（interface）已定義，但都是 Mock。  
`IBotGroupService`, `IWorkflowEventBus`, `/api/cases/{id}/messages/mock-ingest` 都存在，  
真實串接需要確認 Zoom API credentials 和 webhook 端點設計。

---

## 已知問題 / 技術債

| 問題 | 嚴重度 | 說明 |
|---|---|---|
| CaseNumberGenerator 無加鎖 | 低 | COUNT-based，高並發可能重複號碼 |
| WriteBack `/close` 錯誤處理 | 低 | `HttpWriteBackService` 失敗拋 exception → 500，WriteBackRecord 不存 DB |
| IBotGroupService 無真實實作 | 中 | 群組建立完全假的 |
| HttpAiService JSON 解析脆弱 | 中 | LLM 非嚴格 JSON 輸出時拋 exception |
| EF Core 9 DbUpdateConcurrencyException | 已修 | 見 feedback_efcore.md |

---

## 本地啟動步驟（快速參考）

```bash
# 1. 啟動基礎設施
docker compose up -d

# 2. 啟動 Api（自動執行 migration）
dotnet run --project src/ConsensusFlow.Api

# 3. 啟動 Portal（另開 terminal）
dotnet run --project src/ConsensusFlow.Portal

# 4. 啟動 MockWriteBackApi（若需要測試 WriteBack 真實模式）
dotnet run --project src/ConsensusFlow.MockWriteBackApi
```
