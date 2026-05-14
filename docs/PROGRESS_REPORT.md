# ConsensusFlow 開發進度彙整 (更新: 2026-05-07)

本文件整理了截至目前為止的開發進度、系統架構變更，以及後續待解的問題，以便下次開發時能夠快速銜接。

---

## ✅ 已完成的核心開發項目

### 1. 前端 React Flow — 多節點類型流程編輯器

**專案位置**：`src/ConsensusFlow.Client/src/components/`

**新增檔案**：
- `StageNode.tsx` — 拆分為 4 種獨立節點類型 export
- `FlowEditor.tsx` — 完整重寫，支援多節點、Edge 條件編輯
- `PropertiesPanel.tsx` — 完整重寫，Tab 分頁設計
- `FieldDesigner.tsx` — 全新欄位設計器元件 (★)

**功能清單**：

| 功能 | 說明 |
|------|------|
| **4 種節點類型** | `formStage`(藍/人工審核)、`autoNode`(黃/自動)、`startNode`(綠圓)、`endNode`(紅圓) |
| **工具列快速新增** | 左側 Panel 4 顆按鈕，一鍵新增各類型節點 |
| **自訂 Edge (連線)** | 使用 `LabelledEdge` + `EdgeLabelRenderer`，支援在連線上顯示條件文字 |
| **點選連線編輯** | 點擊連線後右側面板出現「條件文字」編輯欄（例如「通過 Owner稽核」） |
| **刪除節點/連線** | 右側面板「🗑 刪除」按鈕 + 鍵盤 `Delete/Backspace` |
| **MiniMap 顏色分類** | 綠=開始、紅=結束、黃=自動、藍=人工 |
| **多 Handle 連線點** | 節點上下左右均有連接點，支援複雜分支/合流 |

### 2. 欄位設計器 (FieldDesigner)

**元件位置**：`src/ConsensusFlow.Client/src/components/FieldDesigner.tsx`

**核心資料結構**：
```typescript
interface FieldDefinition {
  key: string;
  label: string;
  type: 'text' | 'textarea' | 'number' | 'date' | 'boolean' | 'select' | 'file' | 'user';
  isRequired: boolean;   // ★ 必填 = 關卡過關門檻
  placeholder?: string;
  description?: string;
  options?: string;       // 下拉選單用，逗號分隔
}
```

**功能清單**：

| 功能 | 說明 |
|------|------|
| **8 種欄位類型** | 單行/多行文字、數字、日期、是/否、下拉選單、附件、人員選擇 |
| **必填 Toggle (★)** | 開啟後顯示 `*必填` 徽章，節點卡片上同步顯示 `✱ N 必填` |
| **欄位排序** | ↑↓ 上下移動按鈕 |
| **展開詳細設定** | 點擊展開 Placeholder、說明、下拉選項設定 |
| **刪除欄位** | ✕ 按鈕即時刪除 |

### 3. COF 表單範本 (PropertiesPanel Presets)

依照 COF 申請單圖片，預設了 **6 個關卡範本**，點擊即可一鍵套入欄位定義：

| 範本 | 負責角色 | 必填欄位說明 |
|------|----------|-------------|
| 📋 **申請內容** | 申請人 | 料號(EHNO)、ECN類型、變更原因說明、變更範圍 |
| 🔬 **RD 確認** | RD 工程師 | TapeOut版本、Layout尺寸、RD意見、確認結果 |
| 📐 **LE 稽核** | LE (Layout Engineer) | 影響層次、DRC通過、LVS通過、確認結果 |
| 🏭 **MCO 確認** | MCO (Manufacturing Control) | 製造廠商、製程節點、影響說明、確認結果 |
| 📊 **EVO 確認** | EVO | 驗證結果 |
| 🔍 **LE-COF Final PDM 檢核** | LE-COF / PDM | BOM確認、Spec一致性、圖面版本、PDM版本號、Release日期、最終核准結果 |

> **與流程整合**：標記為必填的欄位 = 此關卡的**過關門檻**，AI 評估時將確認這些欄位是否都有值，才允許流程推進到下一站。

### 4. 後端 MCP Client (已修復 Timeout 問題)

**專案位置**：`src/ConsensusFlow.Api/Modules/DataSources/DataSourcesModule.cs`

**修復內容**：
- 舊版用同一個 `HttpClient`（100s Timeout）做 SSE 長連線 → 必然 Timeout
- 新版：SSE 專用 `HttpClient { Timeout = InfiniteTimeSpan }`，POST 另用 `IHttpClientFactory` 短 Client
- 各階段加入分段 Timeout 保護：Endpoint 取得 (10s)、Initialize (15s)、Tool 執行 (60s)
- 加入詳細 Log，可追蹤到哪一步失敗

```csharp
// SSE 專用 (無 Timeout)
using var sseClient = new HttpClient(sseHandler) { Timeout = Timeout.InfiniteTimeSpan };
// POST 用 (有 Timeout)
var postClient = httpClientFactory.CreateClient("mcp");
```

---

## 🛑 目前卡關問題與除錯方向

### 問題：n8n MCP 連線 502 Bad Gateway (暫時擱置)

**現象**：`http://localhost:5123/api/datasources/mcp:VW_PDM_PART/query` 回傳 502，且 n8n 端沒有執行 log。

**已修復**：SSE Timeout 問題已解決（上方第 4 點）

**待排查**（下次開發時）：
1. 本機跑 `dotnet run`，重新呼叫端點，查看 Terminal 完整 Exception
2. 確認 n8n 是否需要 Authorization Header（Basic Auth 或 Bearer Token）
3. 確認 SSE 握手後的 `postEndpoint` URL 是否可以正常被本機 IP 訪問

---

## 📁 關鍵檔案索引

### 前端 (`src/ConsensusFlow.Client/src/`)

| 檔案 | 說明 |
|------|------|
| `components/FlowEditor.tsx` | 流程畫布主體，含工具列、節點/Edge 管理 |
| `components/StageNode.tsx` | 4 種節點元件 (export: StageNode, AutoNode, StartNode, EndNode) |
| `components/PropertiesPanel.tsx` | 右側屬性面板，含 Tab 切換與 COF 範本 |
| `components/FieldDesigner.tsx` | 欄位設計器，管理 `FieldDefinition[]` |
| `index.css` | 全部樣式，含節點/工具列/面板/FieldDesigner |
| `App.tsx` | 包裹 `ReactFlowProvider` + `FlowEditor` |

### 後端 (`src/ConsensusFlow.Api/`)

| 檔案 | 說明 |
|------|------|
| `Modules/DataSources/DataSourcesModule.cs` | MCP 代理端點 + `N8nMcpClient` |
| `Program.cs` | HttpClient("mcp") 註冊、SSL bypass |
| `Infrastructure/Persistence/ConsensusFlowDbContext.cs` | EF Core DB Context (含 DataSourceRegistry) |

---

## 🚀 下次開發建議重點

### 優先級 1 — 流程儲存 (Save/Load)
目前流程圖是 in-memory 狀態，重整就消失。
- 實作「Save Schema」按鈕，將 nodes + edges JSON POST 到 `ConsensusFlow.Api`
- API 新增 `FlowSchema` 資料表儲存 JSON
- 頁面載入時自動讀取最新流程圖

### 優先級 2 — 解決 MCP 連線
- 依上方步驟排查 n8n 連線問題
- 成功後，`FieldDesigner` 裡的 `type: 'select'` 欄位可以從 MCP 動態載入選項（例如料號下拉）

### 優先級 3 — 流程執行引擎 (Trial Run)
- 根據已設計的流程 (nodes + edges + fieldsToCollect)，實作一個「試跑」模式
- 模擬表單送簽流程，驗證必填欄位邏輯是否正確觸發關卡推進

### 優先級 4 — AI 整合
- 將每個節點的 `completionCriteria` + `fieldsToCollect` 提供給 `TemplateAiService`
- AI 可根據流程圖自動建議表單欄位映射

---

## 🌐 環境資訊

| 項目 | 值 |
|------|----|
| 前端 URL | `http://localhost:5174` (Vite dev server) |
| 後端 URL | `http://localhost:5123` |
| n8n MCP URL | `https://n8n-3.fitipower.inc/n8n/mcp/0b8bf5bd-fb80-4d08-bb31-c20c2c037f98` |
| n8n Tool Name | `VW_PDM_PART` |
