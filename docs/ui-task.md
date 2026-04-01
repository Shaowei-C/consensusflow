# ConsensusFlow — UI 實作任務

## 目標
根據 `prototype/` 資料夾中的靜態 HTML prototype，為 ConsensusFlow MVP 建立一個可以對接真實 API 的前端 UI。

## API 說明
- API 已在 `http://localhost:5123` 運行
- API 根路徑為 `/api`
- 健康確認：`GET /api/health` 返回 `{ templates: 2, cases: 1 }`
- Swagger：**無**（尚未設定），需自行看 `src/ConsensusFlow.Api/` 下的 Module 檔案推斷 endpoint

## Prototype 頁面清單（`prototype/` 資料夾）
| 檔案 | 說明 |
|------|------|
| `index.html` | 儀表板：全域統計、近期案件、待辦、最近活動 |
| `cases.html` | 案件列表：可篩選表格，含狀態、進度條 |
| `case-create.html` | 建立案件：3 步驟流程（選範本→填資訊→確認發起）|
| `case-detail.html` | 案件詳情：基本資訊、狀態流、議題摘要、參與者 |
| `topic-tracking.html` | 議題追蹤：逐議題卡片、AI 摘要、確認操作 |
| `message-timeline.html` | 訊息時間軸：群組訊息、AI 標注、議題標籤 |
| `ai-check.html` | AI 待辦檢核：逐議題 AI 分析、衝突偵測、結案就緒度 |
| `final-output.html` | 最終輸出/結案：輸出草稿、結案清單、ERP 寫回、結案操作 |
| `templates.html` | 表單範本管理：範本列表、議題清單、輸出格式 |
| `group-status.html` | 群組整合狀態：Bot API 連線、活躍群組、操作記錄 |

## 技術選擇
- **React + Vite**（TypeScript）
- 路由：React Router v6（`/`, `/cases`, `/cases/new`, `/cases/:id`, `/cases/:id/topics`, 等）
- HTTP 客戶端：fetch API（或 axios，自行判斷）
- 樣式：直接移植 `prototype/style.css`，CSS 變數全部保留，不引入 Tailwind 或其他 CSS 框架
- **不需要 auth**（第一版設計決策）
- 語言：**繁體中文**（與 prototype 一致）

## 要求
1. 保持 prototype 的視覺設計幾乎不變：sidebar 深藍 `#1a2940`、強調色 `#2563eb`、AI 紫色 `#7c3aed`
2. 每個頁面從真實 API 撈資料，不再使用假資料（loading state + error state 都要有）
3. 操作要真的打 API：
   - 建立案件 → POST /api/cases
   - 發起案件 → POST /api/cases/{id}/release
   - 確認議題 → POST /api/cases/{id}/confirm-topic
   - 觸發 AI 評估 → POST /api/cases/{id}/ai/check
   - 生成最終輸出 → POST /api/cases/{id}/finalize
   - 結案 → POST /api/cases/{id}/close
4. 如果 API endpoint 不存在或回應格式不符，先做 graceful fallback（顯示空狀態），不要 crash
5. 專案放在 `frontend/` 資料夾下（`C:\Dev\ConsensusFlow\frontend\`）
6. `README.md` 更新加入前端啟動說明（`cd frontend && npm install && npm run dev`，port 5173）

## API Endpoint 對照（推斷自 Module 檔案）
需要你先讀 `src/ConsensusFlow.Api/Modules/` 下的所有 module 檔案確認實際 endpoint 路徑，再實作前端呼叫。

## 完成標準
- `npm run dev` 可以起來
- 可以瀏覽所有頁面（不 crash）
- 儀表板和案件列表從 API 撈真實資料顯示
- 建立案件流程跑通（選範本 → 填資料 → POST 建立 → 跳轉到詳情）
- 案件詳情頁可以看到 topics、participants
- 可以觸發 AI check 並看到結果

## 最後
完成後請 commit（繁體中文 commit message），並更新 `docs/project-memory.md` 的 Section 10 或新增 Section 11 記錄前端實作完成狀態。
