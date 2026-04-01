# ConsensusFlow

## Project Summary
ConsensusFlow is a collaboration workflow system for structured, traceable cross-department discussions. It starts from a predefined business form (for example, a COF request for a specific part number), creates a dedicated discussion group through the existing bot API, monitors the group conversation, detects unresolved items, and writes the finalized conclusions back into the system in a standardized format.

## Why this project exists
Teams often discuss requirements in Zoom or chat groups, but the final decisions are scattered across messages and are hard to write back into operational systems. ConsensusFlow turns those discussions into a guided process:

1. Start from a predefined form template
2. Open a dedicated discussion group for the stakeholders
3. Track conversation progress and pending questions
4. Summarize outcomes into a required output structure
5. Close the case and dissolve the group when everything is confirmed

## Core Idea
The system combines:
- structured forms
- temporary discussion groups
- AI-assisted issue checking and summarization
- workflow status tracking
- automated closure

## Initial Scope
- Create a case from a custom form template
- Generate and release a discussion group using the existing bot API
- Receive and archive group messages
- Check whether required discussion items are complete
- Support active/manual completion checks by users
- Support passive/AI-driven completion checks
- Produce a final structured result
- Mark the case closed and dissolve the group

## Suggested Working Name
**ConsensusFlow**

Why this name:
- "Consensus" = discussion, confirmation, alignment
- "Flow" = process-driven workflow from form -> discussion -> closure
- Easy to explain in English and Chinese contexts

---

## Static Prototype (v0 Demo)

A static HTML prototype is available in the `prototype/` folder for internal demo purposes.

**How to open:**

Simply open `prototype/index.html` in any modern browser — no server required.

```
prototype/index.html
```

All navigation links between pages work via relative paths. No internet connection needed.

**Pages included:**

| 頁面 | 檔案 |
|------|------|
| 儀表板 | `index.html` |
| 案件列表 | `cases.html` |
| 建立案件 | `case-create.html` |
| 案件詳情 | `case-detail.html` |
| 議題追蹤 | `topic-tracking.html` |
| 訊息時間軸 | `message-timeline.html` |
| AI 待辦檢核 | `ai-check.html` |
| 最終輸出／結案 | `final-output.html` |
| 表單範本管理 | `templates.html` |
| 群組整合狀態 | `group-status.html` |

All UI text is in Traditional Chinese. Fake data based on a COF request workflow scenario.
