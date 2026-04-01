# ConsensusFlow Portal — ASP.NET Core MVC 實作任務

## 目標
在現有方案中新增一個 `ConsensusFlow.Portal` ASP.NET Core MVC 專案，實作管理介面。
Portal 直接 HTTP call 後端 API（`http://localhost:5123`），**server-side render，不用 SPA，不用 JavaScript 框架**。

## 專案位置
`C:\Dev\ConsensusFlow\src\ConsensusFlow.Portal\`

## 技術規格
- **Framework**：`net10.0`（與 Api 同版本）
- **Template**：ASP.NET Core MVC（`dotnet new mvc`）
- **HTTP 呼叫後端**：`HttpClient`，注入方式用 `IHttpClientFactory`，base address = `http://localhost:5123`
- **樣式**：直接把 `prototype/style.css` 複製到 `wwwroot/css/site.css`，不引入 Bootstrap / Tailwind
- **語言**：繁體中文（與 prototype 一致）
- **Port**：`5124`（launchSettings.json 設定）
- **不需要 auth**

## Solution 整合
把 Portal 加入現有 solution：
```
dotnet sln C:\Dev\ConsensusFlow\ConsensusFlow.sln add src\ConsensusFlow.Portal\ConsensusFlow.Portal.csproj
```

## 頁面對照（prototype → Controller/Action）

| Prototype 檔案 | Controller | Action | Route |
|---|---|---|---|
| `index.html` | HomeController | Index | `/` |
| `cases.html` | CasesController | Index | `/cases` |
| `case-create.html` | CasesController | Create (GET+POST) | `/cases/create` |
| `case-detail.html` | CasesController | Detail | `/cases/{id}` |
| `topic-tracking.html` | CasesController | Topics | `/cases/{id}/topics` |
| `message-timeline.html` | CasesController | Timeline | `/cases/{id}/timeline` |
| `ai-check.html` | CasesController | AiCheck (GET+POST) | `/cases/{id}/ai-check` |
| `final-output.html` | CasesController | FinalOutput (GET+POST) | `/cases/{id}/final-output` |
| `templates.html` | TemplatesController | Index | `/templates` |
| `group-status.html` | IntegrationsController | Index | `/integrations` |

## Layout
`_Layout.cshtml` 包含 prototype 的完整 sidebar + topbar。
Sidebar 的 nav-item active class 根據當前 Controller/Action 動態設定。

## API 端點（對接 `http://localhost:5123`）
先讀 `src/ConsensusFlow.Api/Modules/` 下所有 module 檔案確認實際 route，然後對應呼叫。
已知可用：
- `GET /api/health` → `{ name, utcNow, templates, cases }`
- `GET /api/templates`
- `GET /api/cases`
- `GET /api/cases/{id}`
- `POST /api/cases`
- `POST /api/cases/{id}/release`
- `POST /api/cases/{id}/close`
- `POST /api/cases/{id}/ai/check`
- 其他請自行讀 Module 檔案確認

## ViewModel 設計
每個頁面建立對應 ViewModel（放在 `Models/ViewModels/`），從 API response 反序列化。
如果 API 回 404 或錯誤，View 顯示空狀態（不 crash）。

## 完成標準
1. `dotnet build` 0 errors
2. `dotnet run` 在 port 5124 起來
3. 首頁 `/` 顯示儀表板，從 `/api/health` 拉統計數字
4. `/cases` 顯示案件列表，從 `/api/cases` 拉資料
5. `/cases/create` 可以送出表單 POST 建立案件
6. `/templates` 顯示範本列表

## 最後
完成後：
1. `git add -A && git commit -m "feat: 新增 ConsensusFlow.Portal ASP.NET Core MVC 管理介面"`
2. 更新 `docs/project-memory.md` 加入 Portal 專案說明
