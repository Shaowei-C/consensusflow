# ConsensusFlow Portal — 功能 Roadmap

> 最後更新：2026-04-02
> 待驗證 = 後端邏輯已存在，但 Portal UI 尚未完整走過驗收

---

## 模組總覽

| 模組 | 狀態 |
|---|---|
| 表單範本管理 | ✅ 已完成 |
| 案件管理 | 🔲 待驗證 |
| 案件詳情（欄位 / 議題 / 時間軸） | 🔲 待驗證 |
| AI 議題審查 | 🔲 待驗證 |
| 結案 / 最終輸出 | 🔲 待驗證 |
| 儀表板 | 🔲 待驗證 |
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

## 🔲 案件管理（`/cases`）— 待驗證

預期功能：
- 案件列表（狀態篩選、分頁）
- 新增案件（選範本、填基本資料）
- 案件詳情：欄位值、參與者、討論群組狀態
- 議題狀態追蹤
- 時間軸（訊息記錄）

---

## 🔲 AI 議題審查（`/cases/{id}/ai-check`）— 待驗證

預期功能：
- 觸發 AI 審查（呼叫 `/api/cases/{id}/ai/check`）
- 顯示各議題的 Verdict / Confidence / Reasoning
- 顯示整體 ReadinessScore

---

## 🔲 結案 / 最終輸出（`/cases/{id}/final-output`）— 待驗證

預期功能：
- 觸發生成最終輸出草稿（`/finalize`）
- 審閱 / 核准草稿
- 執行 ERP Write-back（`/close`）

---

## 🔲 儀表板（`/`）— 待驗證

預期功能：
- 服務健康狀態
- 近期案件摘要

---

## 🔲 整合設定（`/integrations`）— 待驗證

預期功能：
- 顯示 Bot / WriteBack 服務連線狀態
- Mock / 真實切換提示
