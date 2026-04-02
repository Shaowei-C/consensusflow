# ConsensusFlow Portal — 功能 Roadmap

> 最後更新：2026-04-02
> 待驗證 = 後端邏輯已存在，但 Portal UI 尚未完整走過驗收

---

## 模組總覽

| 模組 | 狀態 |
|---|---|
| 表單範本管理 | ✅ 已完成 |
| 案件管理（建立 / 列表 / 詳情） | ✅ 已完成 |
| 議題追蹤 | ✅ 已完成 |
| 訊息時間軸 | ✅ 已完成 |
| AI 議題審查 | ✅ 已完成 |
| 結案 / 最終輸出 | ✅ 已完成 |
| 儀表板 | ✅ 已完成 |
| 整合設定 | 🔲 待驗證 |

---

## ✅ 表單範本管理（`/templates`）

### 功能清單

#### 列表頁（`GET /templates`）
- 左欄：範本清單卡片，顯示名稱、啟用狀態 badge、議題數、版本號
- 右欄：選取範本的詳情面板（基本欄位、討論議題、輸出設定）
- **搜尋**：即時搜尋框，依名稱或代碼模糊比對（Portal 端過濾）
- **篩選**：全部 / 啟用 / 停用 切換按鈕
- **分頁**：10 筆一頁，顯示上一頁 / 下一頁 / 目前頁數
- 搜尋 + 篩選 + 分頁狀態透過 query string 保持一致

#### 新增範本（`GET/POST /templates/create`）
- 基本資訊：代碼（Code）、名稱、描述、預設寫回系統、版本備註
- **基本欄位**：動態新增/刪除，緊湊單行表格式
  - Key、顯示名稱、類型（文字/多行文字/日期/下拉選單/數字）、必填、排序
- **討論議題**：動態新增/刪除，主列 + 第二行
  - 主列：Code、議題名稱、負責部門、必要、排序
  - 第二行：描述（選填）、**完成條件**（AI 判斷依據）
- 表單送出失敗時保留已填資料（JSON 注入重建動態列）
- **AI 輔助面板**（右側 slide-in）：輸入描述或問題 → 多輪對話 → AI 生成草稿 → 一鍵套用至表單

#### 編輯範本（`GET/POST /templates/{id}/edit`）
- 同新增表單（不含代碼欄位，代碼建立後不可改）
- **儲存方式**：
  - 修改現行版本（EditInPlace）：覆寫目前版本的欄位與議題，版本號不變
  - 進版（NewVersion）：保留現行版本，新建下一版本號
- AI 輔助面板自動帶入目前範本的現有定義作為對話上下文

#### 歷史版本（`GET /templates/{id}/versions`）
- 所有版本清單，最新版本預展開
- 顯示版本號、建立時間、備註、欄位清單、議題清單（唯讀）

#### 停用（`POST /templates/{id}/delete`）
- 軟刪除（`IsActive = false`），不影響引用此範本的現有案件

### 資料模型重點

**TemplateField**
- FieldType: Text / Multiline / Date / Select / Number

**TemplateTopic**
- `CompletionCriteria`：完成條件，供 AI 判斷此議題是否已達標

### API 端點（`ConsensusFlow.Api`）

| 方法 | 路徑 | 說明 |
|---|---|---|
| GET | `/api/templates` | 取得所有範本（含現行版本） |
| POST | `/api/templates` | 建立範本（含第一版） |
| GET | `/api/templates/{id}` | 取得單一範本 |
| PATCH | `/api/templates/{id}` | 更新基本資訊（不動版本） |
| DELETE | `/api/templates/{id}` | 軟刪除 |
| GET | `/api/templates/{id}/versions` | 取得所有版本 |
| POST | `/api/templates/{id}/versions` | 新增版本 |
| PUT | `/api/templates/{id}/versions/{vid}` | 原地替換版本內容 |
| POST | `/api/templates/ai/draft` | AI 生成範本草稿（多輪對話） |

---

## ✅ 案件管理（`/cases`）

### 功能清單

#### 列表頁（`GET /cases`）
- 案件表格：編號、名稱、狀態 badge、議題完成進度條、截止日期
- 作廢案件不顯示
- 可結案案件顯示「結案」按鈕，其餘顯示「查看」

#### 新增案件（`GET/POST /cases/create`）— 5 步驟
1. **Step 1**：選範本版本（下拉 + 動態描述）
2. **Step 2**：基本資料（截止日期、優先度、標題）
3. **Step 3**：範本欄位（依選定範本動態產生，支援文字/日期/下拉等類型）
4. **Step 4**：議題負責人（每個議題獨立搜尋框，員工 autocomplete，可多人）
5. **Step 5**：知會人（FYI only，員工 autocomplete）

**員工搜尋 Proxy**：`GET /cases/employees/search?q=` → Auth2Svc `/api/profile/employee/{q}/active`

**自動發起**：建立成功後立即呼叫 release，案件直接進入「已發起」狀態。

#### 案件詳情（`GET /cases/{id}`）— 概覽
- Topbar：麵包屑、AI 檢核、輸出 / 結案、作廢（非終態）、**發起**（草稿狀態才顯示）
- 案件標頭：CaseNumber badge + 範本 badge + 狀態 badge、標題、截止日、狀態流程條
- 基本資訊：發起人、建立時間、討論群組、FieldValues（來自範本欄位，動態）
- 頁籤：概覽 / 議題追蹤 / 訊息時間軸 / AI 檢核 / 最終輸出
- 概覽卡片：議題進度條、參與者列表、最近訊息、AI 檢核摘要

#### 議題追蹤（`GET /cases/{id}/topics`）
- 議題清單：名稱、必要標記、狀態 badge、負責部門、負責人員清單
- 人工確認按鈕（確認、解除確認）

#### 訊息時間軸（`GET /cases/{id}/timeline`）
- 按日期分組顯示訊息，AI 產生訊息以紫色圓點標示

#### AI 議題審查（`GET /cases/{id}/ai-check`）
- 顯示最新 AiEvaluation：整體 ReadinessScore、各議題 Verdict/Confidence/Reasoning
- 「執行 AI 檢核」按鈕（POST 觸發）

#### 結案 / 最終輸出（`GET /cases/{id}/final-output`）
- 顯示 FinalOutputDraft：摘要、議題結論、風險、目標系統、文件編號
- 結案按鈕（POST /cases/{id}/final-output）

### 資料模型重點

**ConsensusCase**
- 移除：`PartNumber`, `RequestingDepartment`, `Background`（demo 遺留，已刪）
- 所有表單欄位統一走 `CaseFieldValues`

**CaseParticipant**
- `ParticipantRole`: 僅剩 `FYI`（知會者）
- `JoinStatus`: Invited / Joined / PendingAcceptance / Offline

**CaseTopicOwner**（新）
- 每個議題可指定多位負責人
- 欄位：`EmployeeId`, `Name`, `Department`

### API 端點

| 方法 | 路徑 | 說明 |
|---|---|---|
| GET | `/api/cases` | 取得所有案件摘要 |
| POST | `/api/cases` | 建立案件 |
| GET | `/api/cases/{id}` | 取得案件詳情 |
| POST | `/api/cases/{id}/release` | 發起（Draft → Released） |
| POST | `/api/cases/{id}/void` | 作廢 |
| POST | `/api/cases/{id}/close` | 結案 |
| GET | `/api/cases/{id}/messages` | 取得訊息 |
| POST | `/api/cases/{id}/ai/check` | 執行 AI 議題審查 |
| GET | `/api/cases/{id}/ai/latest` | 取得最新 AI 評估結果 |
| GET | `/api/cases/{id}/finalize` | 產生最終輸出草稿 |

---

## ✅ 儀表板（`/`）

- 服務健康狀態（API 連線、Templates 數、Cases 數）
- 近期案件摘要（排除作廢案件）
- 各狀態統計卡片

---

## 🔲 整合設定（`/integrations`）— 待驗證

預期功能：
- 顯示 Bot / WriteBack 服務連線狀態
- Mock / 真實切換提示

---

## 已知技術問題

| 問題 | 說明 |
|---|---|
| EF Core 9 + Npgsql DbUpdateConcurrencyException | AsNoTracking + db.DbSet.Add 已修，見 feedback_efcore.md |
| CaseNumberGenerator 無加鎖 | COUNT-based，高並發可能重複；目前低流量環境忽略 |
| HttpAiService JSON 解析脆弱 | LLM 輸出非嚴格 JSON 時 `EvaluateTopicReadinessAsync` 會拋 exception |
