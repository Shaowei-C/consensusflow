# ConsensusFlow — Project Memory

> 這份文件是為了讓未來的工作（包含 AI 輔助開發）能快速恢復上下文而寫的。
> 記錄產品目的、核心工作流程、頁面模組地圖、設計決策，與下一步建議。

---

## 1. 產品目的

ConsensusFlow 解決的問題：**跨部門討論的結論散落在群聊，難以追蹤與寫回業務系統。**

典型場景：
- 製造部提出某料號的替換請購（COF）
- 研發、品管、採購、財務分別在群組裡表態
- 討論結束後，沒人整理「最終決議」，也沒有人把它寫回 ERP

ConsensusFlow 把這個過程結構化：
1. 從表單範本建立案件，載入預定議題
2. 呼叫 Bot API 建立討論群組，把議題貼進去
3. 持續收集群組訊息，對應到議題
4. AI 偵測各議題是否已有有效回應，標記衝突與模糊
5. 所有議題確認後，生成最終輸出草稿
6. 人工確認後，寫回目標系統（ERP / MES / QMS），群組自動解散

---

## 2. 核心工作流程

```
表單範本選擇
     ↓
建立案件（填寫基本資料、選參與者）
     ↓
發起案件 → Bot API 建立討論群組，貼出議題背景
     ↓
討論階段（群組訊息持續擷取）
     ↓
AI 週期性或手動觸發議題檢核（偵測：已確認 / 待確認 / 衝突 / 未回應）
     ↓
所有必要議題確認完畢
     ↓
生成最終輸出草稿（AI 草稿 + 人工編輯）
     ↓
確認結案 → 寫回目標系統 + 群組解散 + 案件封存
```

**案件狀態流：**
`草稿 → 已發起 → 討論中 → 待確認 → 可結案 → 已結案（封存）`

---

## 3. 頁面 / 模組地圖

| 頁面 | 檔案 | 說明 | 示範案件 |
|---|---|---|---|
| 儀表板 | `index.html` | 全域統計、近期案件快覽、待辦事項、最近活動 | 多案件 |
| 案件列表 | `cases.html` | 可篩選的案件表格，含狀態、進度條、快速操作 | 多案件 |
| 建立案件 | `case-create.html` | 3 步驟流程：選範本 → 填資訊 → 確認發起 | CF-2024-0031 |
| 案件詳情 | `case-detail.html` | 案件基本資訊、狀態流、議題進度摘要、參與者、最近訊息、AI 摘要 | CF-2024-0031 |
| 議題追蹤 | `topic-tracking.html` | 逐議題卡片，含 AI 摘要、確認操作、發送提醒 | CF-2024-0031 |
| 訊息時間軸 | `message-timeline.html` | 群組訊息完整時間軸，含 AI 標注、議題標籤、篩選 | CF-2024-0031 |
| AI 待辦檢核 | `ai-check.html` | 逐議題 AI 分析、衝突偵測、建議追問、結案就緒度評估 | CF-2024-0031 |
| 最終輸出／結案 | `final-output.html` | 可編輯的最終輸出草稿、結案清單、ERP 寫回設定、結案操作 | CF-2024-0028（已就緒） |
| 表單範本管理 | `templates.html` | 範本列表（COF / ECN / MRB / 草稿）、議題清單、輸出格式設定 | — |
| 群組整合狀態 | `group-status.html` | Bot API 連線狀態、活躍群組列表、成員狀態、操作記錄 | — |

**頁籤導航（案件相關頁面共用）：**
概覽 → 議題追蹤 → 訊息時間軸 → AI 檢核 → 最終輸出

---

## 4. 原型技術說明

- **純靜態 HTML**，無框架、無 CDN、無 build 步驟
- 共用樣式：`prototype/style.css`（含 CSS 變數、layout、元件）
- 字型：系統字型堆疊（PingFang TC / Microsoft JhengHei / Segoe UI）
- 所有連結使用相對路徑，`file://` 協議直接開啟即可正常瀏覽
- UI 語言：繁體中文
- 假資料圍繞 COF 請購場景，主力示範案件：CF-2024-0031（討論中）、CF-2024-0028（可結案）

---

## 5. 設計決策

### 5.1 配色與風格
- 深藍 sidebar（`#1a2940`）+ 淺灰主內容區（`#f1f5f9`）
- 強調色：`#2563eb`（藍）— 主要操作、連結
- 狀態色：綠（已確認）/ 橙（待確認 / 警告）/ 紅（阻擋 / 危險）/ 紫（AI 生成）/ 藍（討論中）
- 克制的 admin 風格，無裝飾動畫，適合業務工作流程展示

### 5.2 AI 視覺區分
- AI 生成訊息使用紫色（`#7c3aed`）邊框與背景，與人工確認的綠色明確區分
- 信心度條（conf-bar）搭配顏色變化反映確信程度
- `badge-purple`（AI 輔助確認）vs `badge-success`（人工確認）貫穿整個 prototype

### 5.3 議題狀態視覺化
- 未開始 → 待討論 → 討論中 → 已確認 的狀態遞進有一致的 badge + border-left 顏色
- topic-item 的 `border-left` 顏色快速傳達當前緊急程度

### 5.4 案件詳情的頁籤設計
- 五個頁籤（概覽 / 議題追蹤 / 訊息時間軸 / AI 檢核 / 最終輸出）形成一條從「了解現況」到「執行結案」的自然操作路徑

---

## 6. 假資料說明

主要示範案件：
- **CF-2024-0031**（COF — PN A7730-XR5）：討論中，2/5 議題確認，有衝突陳述 → 用於展示「進行中」的複雜狀態
- **CF-2024-0028**（COF — PN C5560-MR2）：可結案，5/5 完成 → 用於展示最終輸出與結案流程
- **CF-2024-0029**（COF — PN B2210-QT8）：待確認，接近截止 → 用於展示逾期警示
- **CF-2024-0033**（MRB — LOT-2024-417）：草稿 → 用於展示早期建立流程

參與者角色：
- 王志明（PM / 製造部）— 案件發起人、協調者
- 陳雅婷（採購部）— 成本 / 供應商議題
- 李宇航（品管部）— 品質議題
- 劉建成（研發部）— 技術議題
- 張嘉惠（財務部）— 成本確認

---

## 7. 開放問題（來自 requirements.md）

尚未設計、需在後續迭代釐清的關鍵問題：

1. **群組平台**：Teams / LINE / WeCom / Telegram？Bot API 的具體介面？
2. **AI 模型**：訊息分析用何種 LLM？prompt 設計？信心度如何計算？
3. **目標系統**：ERP 寫回的具體欄位與 API 合約？
4. **確認權限**：誰有資格 sign off 某個議題？需要幾個人同意？
5. **AI 自動發訊**：AI 是否可以直接在群組發提醒，還是需人工操作？
6. **資料保留**：群組訊息和 AI 摘要的保留期限？誰可以刪除？

---

## 8. 建議下一步

按優先順序：

1. **釐清 Bot API 介面**：確認群組平台（Teams / LINE / 其他），定義 API 合約，這是整個後端架構的基礎。
2. **確認 AI 技術路線**：用 Claude / GPT / 本地模型分析群組訊息，定義 prompt 結構與信心度計算方式。
3. **設計資料模型**：按 `requirements.md §7` 的實體清單，設計具體 schema（Case, Topic, GroupMessage, TopicStatus, FinalSummary...）
4. **定義 API 合約**：前後端分離的 REST / WebSocket endpoint 清單。
5. **MVP 實作範圍**：從 COF 範本 + Teams Bot + ERP 寫回 + AI 議題檢核 開始，單一流程跑通後再擴展。
6. **使用者測試**：以本 v0 prototype 進行內部 demo，收集利害關係人對流程的回饋，特別是「議題確認」和「最終輸出草稿」的操作體驗。

---

## 9. 2026-04-01 決策補記

- 已在 `C:\Dev\ConsensusFlow` 初始化 git repository，主分支為 `main`，目前工作分支為 `vex/omx-bootstrap`。
- 已為此專案套用 **OMX project scope**，專案根目錄已生成：
  - `.codex/`
  - `.omx/`
  - `AGENTS.md`
- 後續這個專案的 AI 協作方向確定為：
  1. 先用 AI 互相協助做需求規劃與收斂
  2. 等需求與決策定稿後，再嘗試使用 **OMX + Codex** 走完整開發流程
- 技術方向新增共識：
  - Backend：`.NET 10`（原定 .NET 8，升至 10 因機器未安裝 .NET 8 runtime）
  - Database：`PostgreSQL`
  - 非同步/模組間溝通：`RabbitMQ`
  - 架構方向：優先採 **模組化單體**，保留後續演進空間
- Claude 路由偏好：此專案後續若使用 Claude 參與較大型規劃或開發任務，預設優先使用 **Opus 4.6**。

*最後更新：2026-04-01（加入 git / OMX / AI 協作開發方向）*

---

## 10. 2026-04-01 MVP 實作完成記錄

**分支：** `vex/omx-bootstrap`（共 3 個新 commit，未 push）

### 已完成的工作

**核心結構（`src/ConsensusFlow.Api/`）：**
- `Infrastructure/Persistence/ConsensusFlowDbContext.cs` — 主 DbContext，含全部 entity mapping
- `Infrastructure/Persistence/PersistenceRegistration.cs` — DI 註冊 + MigrateAsync 啟動
- `Infrastructure/Persistence/SeedDataInitializer.cs` — 2 範本（COF、ECN）+ 1 案件種子資料

**模組（每個模組含 entity + endpoint 定義在同一檔案）：**
- `Modules/Templates/TemplatesModule.cs` — FormTemplate / TemplateVersion / TemplateField / TemplateTopic；POST/GET /api/templates
- `Modules/Cases/CasesModule.cs` — ConsensusCase / CaseParticipant / CaseTopic / GroupMessage / DiscussionGroup 等；POST/GET /api/cases，release / mock-ingest / confirm-topic
- `Modules/AI/AiModule.cs` — AiEvaluation / AiTopicResult；POST /api/cases/{id}/ai/check（mock 評估）
- `Modules/Closure/ClosureModule.cs` — FinalOutputDraft / WriteBackRecord；POST /api/cases/{id}/finalize + /close
- `Modules/Integrations/IntegrationsModule.cs` — IBotGroupService / IWriteBackService / IWorkflowEventBus；mock 實作 + RabbitMQ 軟連線（失敗 fallback no-op）
- `Modules/Audit/AuditModule.cs` — AuditEntry；GET /api/cases/{id}/audit

**Migrations：**
- `Migrations/InitialCreate`（EF Core 9 / .NET 10）

**Infrastructure：**
- `docker-compose.yml` — postgres:16 + rabbitmq:3-management
- `appsettings.json` — Postgres 連線字串（cf/cf_local），RabbitMQ 設定

**README.md** — 補充 local run section（docker compose → ef database update → dotnet run → Swagger）

### 已知限制 / 待後續迭代
- Bot group 整合為 mock（console log），尚未對接真實 Bot API
- AI 議題評估為 rule-based mock，尚未接 LLM
- WriteBack 為 mock，ERP API 合約尚未確認
- 無 auth（第一版設計決策）
- launchSettings 裡 Swagger URL 設定待確認

*最後更新：2026-04-01（MVP 實作完成）*

---

## 11. 2026-04-01 Portal 管理介面實作記錄

**分支：** `vex/omx-bootstrap`

### 新增專案：`src/ConsensusFlow.Portal/`

- **框架**：ASP.NET Core MVC，`net10.0`，port 5124
- **HTTP 呼叫後端**：`IHttpClientFactory`，base address = `http://localhost:5123`
- **樣式**：直接使用 `prototype/style.css`，無 Bootstrap / Tailwind
- **已加入** `ConsensusFlow.slnx`

### 路由對應

| Controller/Action | Route | 功能 |
|---|---|---|
| HomeController.Index | `GET /` | 儀表板（呼叫 /api/health + /api/cases） |
| CasesController.Index | `GET /cases` | 案件列表 |
| CasesController.Create | `GET/POST /cases/create` | 建立案件 |
| CasesController.Detail | `GET /cases/{id}` | 案件詳情 |
| CasesController.Topics | `GET /cases/{id}/topics` | 議題追蹤 |
| CasesController.Timeline | `GET /cases/{id}/timeline` | 訊息時間軸 |
| CasesController.AiCheck | `GET/POST /cases/{id}/ai-check` | AI 待辦檢核 |
| CasesController.FinalOutput | `GET/POST /cases/{id}/final-output` | 最終輸出／結案 |
| TemplatesController.Index | `GET /templates` | 表單範本管理 |
| IntegrationsController.Index | `GET /integrations` | 群組整合狀態 |

### 設計決策
- 所有頁面 API 錯誤顯示空狀態，不 crash
- 每個頁面自行從 API 拉所需資料（無 server-side 共用 state）
- POST 操作均以 AntiForgery Token 保護

*最後更新：2026-04-01（Portal 管理介面實作完成）*

---

## 12. 2026-04-01 前端技術決策變更記錄

**分支：** `vex/omx-bootstrap`

### 決策：放棄 React SPA，改用 ASP.NET Core MVC Portal

`frontend/`（React + Vite）曾短暫實作完成，但最終決定**廢棄**，原因如下：

- 後端已有 `ConsensusFlow.Portal`（ASP.NET Core MVC）覆蓋完整的 10 個頁面路由
- 兩套 UI 並存沒有必要，且 SPA 額外增加 Node.js/npm 工具鏈、build pipeline、CORS 管理成本
- Portal 可以直接在 server-side 整合 auth、AntiForgery、middleware，比純前端 SPA 更符合目前的 MVP 需求
- 這個專案定位是內部業務工具，不需要前後端分離帶來的彈性

**結果：**
- `frontend/` 資料夾已加入 `.gitignore`，不進 repo
- 唯一 UI 入口：`ConsensusFlow.Portal`（port 5124）
- 所有後續 UI 工作在 Portal 專案內進行

### 目前 commit 歷史（vex/omx-bootstrap）

| Hash | 說明 |
|---|---|
| `8579ca6` | chore: 更新 .gitignore，加入 docs 與 tests 專案 |
| `40df4c4` | docs: 新增前端啟動說明與 React UI 實作記錄（已作廢） |
| `0cf9b0e` | feat(frontend): 實作 React + Vite TypeScript 前端完整 MVP（已廢棄） |
| `45b5006` | feat: 新增 ConsensusFlow.Portal ASP.NET Core MVC 管理介面 |
| `db6f99d` | docs: 更新 project-memory.md，記錄 Portal 實作與架構決策 |
| `155d977` | feat: 升級 .NET 10 / EF Core 9，新增 InitialCreate migration |
| `e2515e0` | feat: 新增 AI、Closure、Integrations 模組，完成 MVP 可編譯狀態 |

*最後更新：2026-04-01（前端決策變更：廢棄 React SPA，採用 ASP.NET MVC Portal）*

---

## 13. 2026-05-12 流程設計器與 AI 代理架構升級

### 技術決策：重啟 React 用於複雜設計器
雖然 Portal (MVC) 負責大部分頁面，但 **流程設計器 (Workflow Designer)** 需求日益複雜，最終決定使用 **React + React Flow** 實作設計器，並以 `<iframe>` 嵌入 Portal。

### 核心變更
- **資料模型擴充**：
    - 新增 `WorkflowTemplate`：支援流程重用。
    - `TemplateTopic` 增加 `AiInstructions` (Prompt) 與 `TriggersJson` (API/通知觸發)。
    - 支援工作流節點與範本欄位的連結 (Field Mapping)。
- **AI 代理與自動化 (n8n)**：
    - 採用 n8n 作為整合膠水，串接 ZOOM API 與 AI Agent。
    - 實作「分析型 Agent」，根據管理員在範本中定義的 Prompt 進行進度判斷與追催。

### 目前開發階段
- **Phase 1: Backend Data Model Expansion** — [DONE]
- **Phase 2: Frontend UI Upgrade (Prompts & Triggers)** — [IN PROGRESS]
- **Phase 3: CaseAiService & n8n Integration** — [PENDING]

*最後更新：2026-05-12（重啟 React 設計器，導入 AI 指令與流程範本）*

---

## 13. 2026-04-01 Mock Toggle 與 AI 服務補強記錄

**分支：** `vex/omx-bootstrap`

### 背景

`0401task.md` 指出各模組有大量 Mock 實作卻未有明確切換機制，容易混淆「看起來真實」與「真的真實」。本次工作補齊 DI toggle 與真實服務結構。

### commit `6f1e155` — WriteBack Mock Toggle

- `appsettings.json` 加 `ConsensusFlow:WriteBack:UseMock: true`
- `IntegrationsModule` 加 `HttpWriteBackService`（HTTP POST 到 ERP/mock 端點），DI 依 flag 切換
- `MockWriteBackApi/Program.cs` 補 `POST /api/mock-writeback/records`，回 202 Accepted + correlationId
- MockWriteBackApi launchSettings port 修正 5195 → **5281**（與 appsettings BaseUrl 對齊）

### commit `8ce2b5f` — IAiService 介面與 MockAiService

- 定義 `IAiService`（`EvaluateTopicReadinessAsync` + `SummarizeCaseAsync`）
- 原本寫在 endpoint handler 的 heuristic 邏輯搬入 `MockAiService`
- `appsettings.json` 加 `ConsensusFlow:AI:UseMock: true`
- Closure `/finalize` 改用 `IAiService.SummarizeCaseAsync`（取代原本 string concat）

### commit `5c3097d` — HttpAiService

- 實作 `IAiService`，使用 OpenAI Chat Completions 格式（相容 OpenAI / Azure / LM Studio / Ollama）
- `EvaluateTopicReadinessAsync`：要求 LLM 回 JSON，解析為 `CaseReadinessEvaluation`
- `SummarizeCaseAsync`：要求 LLM 回繁體中文摘要
- `ApiKey` 為空時拋出明確錯誤，不靜默降級
- appsettings 補 `AI.BaseUrl / ApiKey / Model / TimeoutSeconds`

### 發現的任務文件不一致

- `0401task.md` 說 DB 是 SQLite → 實際是 **PostgreSQL**
- `0401task.md` 列出 `/ai/summarize` 等 4 個 AI 端點 → codebase 中不存在
- `0401task.md` 說 `/finalize/review` 端點 → 不存在（`/close` 包含 write-back 邏輯）

*最後更新：2026-04-01（Mock Toggle + AI Service 補強）*
