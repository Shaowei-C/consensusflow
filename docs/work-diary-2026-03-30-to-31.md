# ConsensusFlow 工作日記（2026-03-30 ~ 2026-03-31）

> 目的：回顧這兩天我在 `C:\Dev\ConsensusFlow` 被要求做了哪些事、何時做、產出是什麼、過程中遇到什麼問題。

## 2026-03-30

### 約 17:18 - 建立新專案方向與命名
**你請我做的事**
- 幫這個新產品/流程型專案想名稱
- 在 `C:\Dev` 建一個新的專案資料夾
- 先把基本說明與需求草稿建起來

**我實際做的事**
- 建立專案目錄：`C:\Dev\ConsensusFlow`
- 建立 `README.md`
- 建立 `docs\requirements.md`
- 將產品定位為：從表單 -> 建群組 -> 討論 -> AI/人工檢查 -> 結案回寫 的協作流程系統

**主要產出**
- `README.md`：專案摘要、核心概念、初始範圍、命名說明
- `docs\requirements.md`：需求草稿，含角色、流程、功能需求、非功能需求、MVP、開放問題

**當下的關鍵決策**
- 專案名稱定為 **ConsensusFlow**
- 先不急著進入技術細節，先把產品概念與需求結構寫清楚

---

### 約 17:25 - 討論產品設計方向
**你請我做的事 / 討論內容**
- 不是只做模組列表，而是希望把它看成完整流程產品
- 希望先從 end-to-end 的故事與操作場景切入

**我實際做的事**
- 把設計方向收斂成「先看完整流程，再拆模組」
- 建議先從一條完整代表性流程出發，例如：
  1. 建立 COF / 表單請求
  2. 開 case
  3. 呼叫 bot API 建群
  4. 匯入／接收群組訊息
  5. AI / 人工檢查是否還有未決事項
  6. 產出結論並結案

**當下的關鍵決策**
- 共識不是先畫很多零散模組，而是先以 **一條完整流程** 為主軸
- 後續畫面/模組都應回頭支援這條主流程

---

## 2026-03-31

### 約 17:25 - 進入 `C:\Dev\ConsensusFlow` 開始做 prototype
**你請我做的事**
- 回到 `C:\Dev\ConsensusFlow`
- 幫你做一版可以展示產品概念的 prototype
- 偏向 demo / 可點擊流程，不需要真的串 backend

**我實際做的事**
- 先讀 repo 現況
- 讀 `README.md`
- 讀 `docs\requirements.md`
- 確認 repo 當時內容還很少，適合直接做靜態展示版

**我當時規劃的 prototype 範圍**
- Dashboard / Home
- Case List
- Create Case
- Case Detail
- Topic Tracking
- Message Timeline
- AI Pending Check
- Final Output / Closure
- Template Management
- Group / Integration Status

---

### 約 17:27 - 第一次嘗試用 Codex 自動產 prototype
**你請我做的事**
- 讓我直接開始做

**我實際做的事**
- 先檢查本機有哪些 coding agent 可用（codex / claude）
- 嘗試用 **Codex** 在 `C:\Dev\ConsensusFlow` 自動產出靜態 HTML prototype

**結果**
- 只建立出空的 `prototype` 目錄
- 很久沒有完成有效輸出
- 我判斷這次 run 卡住 / 不可靠

**中途觀察**
- `prototype` 資料夾被建立，但內容是空的
- 我因此回報你：這輪看起來卡住了

**這段可檢討點**
- Codex 這次不夠穩，早期應更快止損
- 若只是靜態 prototype，也許一開始就直接 hand-code 或 Claude Code 會更有效

---

### 約 17:28 - 改用 Claude agent / Claude Code
**你請我做的事**
- 同意我改用比較穩的方式繼續做

**我實際做的事**
- 先短暫嘗試 ACP 的 Claude run
- 後續改成直接用 **Claude Code `--permission-mode bypassPermissions`** 在 repo 內生成檔案
- 額外要求它留下 `docs\project-memory.md`，方便後續續做

**這步的重要性**
- 從「嘗試 agent 自動化」轉成「要求 Claude Code 在 repo 內直接產出可用檔案」
- 這是最後成功產生成品的關鍵轉折

---

### 約 17:31 ~ 17:42 - Claude Code 完成 prototype 主體
**我實際完成的檔案**
- `prototype\index.html`
- `prototype\cases.html`
- `prototype\case-create.html`
- `prototype\case-detail.html`
- `prototype\topic-tracking.html`
- `prototype\message-timeline.html`
- `prototype\ai-check.html`
- `prototype\final-output.html`
- `prototype\templates.html`
- `prototype\group-status.html`
- `prototype\style.css`
- `docs\project-memory.md`
- `README.md`（補 prototype 開啟方式）

**內容方向**
- 全部是靜態、可直接雙擊開啟的 demo 頁面
- 使用相對連結，不依賴 CDN
- 目的是展示產品流程與模組，不是做 backend
- 使用繁中 UI 與假資料，適合內部 demo

**這一步的直接成果**
- `C:\Dev\ConsensusFlow\prototype\index.html` 已可作為入口頁
- 專案從「只有需求草稿」前進到「已有可點擊 demo」

---

### 約 17:39 - 嘗試幫你處理 IIS / 本機預覽路徑
**你請我做的事**
- 想把 prototype 掛到 IIS / localhost 路徑上

**我實際做的事**
- 嘗試讀取 IIS site 設定
- 發現目前 Telegram session 沒有足夠系統權限直接操作 IIS
- 因此改提供你可手動執行的 PowerShell 指令

**我提供的建議路徑**
- Virtual Directory 名稱：`ConsensusFlowV0`
- 實體路徑：`C:\Dev\ConsensusFlow\prototype`
- 預期網址：`http://localhost/ConsensusFlowV0/`

**這段可檢討點**
- IIS 類系統管理工作需要額外權限，無法保證在目前聊天 session 直接代做
- 若要減少來回，之後可一開始就先判斷是否需要 elevated flow

---

## 這兩天的工作主線總結

### 你主要交代我的事
1. 幫這個新產品想名字
2. 建立新專案資料夾與初始文件
3. 把產品從模組想像，拉回完整流程產品思維
4. 做一版可以展示給人看的 prototype
5. 嘗試讓 prototype 能更方便從本機路徑打開

### 我主要完成的事
1. 把專案正式命名為 **ConsensusFlow**
2. 建立需求骨架與專案說明
3. 釐清產品主流程
4. 產出一套可點擊的靜態 HTML prototype
5. 補上 `docs\project-memory.md`，讓後續接手比較容易
6. 提供 IIS 掛載建議與命令

### 明顯的轉折點
- **3/30：** 從「想名字 / 概念」進入「需求文件化」
- **3/31：** 從「需求文件」進入「可展示 prototype」
- **3/31 中段：** Codex 卡住，改用 Claude Code 才真正完成產出

---

## 後續檢討可看這幾題
1. 一開始是否太晚才放棄 Codex？
2. 對於「靜態 prototype」這類任務，最穩定的執行方式是什麼？
3. prototype 現在偏展示用途，下一步要不要補：
   - 真實資料模型
   - ASP.NET Core 專案骨架
   - bot API 介接 stub
   - AI pending check 規則設計
4. IIS / 本機預覽方式是否要標準化，避免每次重設？

---

## 可直接查看的關鍵檔案
- `C:\Dev\ConsensusFlow\README.md`
- `C:\Dev\ConsensusFlow\docs\requirements.md`
- `C:\Dev\ConsensusFlow\docs\project-memory.md`
- `C:\Dev\ConsensusFlow\docs\work-diary-2026-03-30-to-31.md`
- `C:\Dev\ConsensusFlow\prototype\index.html`
