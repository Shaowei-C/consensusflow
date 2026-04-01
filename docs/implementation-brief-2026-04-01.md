# ConsensusFlow — Implementation Brief (2026-04-01)

## Objective
Build the first runnable MVP of ConsensusFlow based on the approved static prototype and requirement discussions.

This is not a generic form system. It is an AI-assisted cross-department collaboration and closure workflow platform.

## Confirmed Direction
- Backend: .NET 8
- Database: PostgreSQL
- Async/event communication: RabbitMQ
- Architecture: modular monolith first
- Bot integration: mock adapter first, real integration later
- Write-back target: outbound Web API (mock first)
- Development style: use the existing `prototype/` folder as the primary product/UI reference

## Product Intent
ConsensusFlow simplifies long cross-department approval / discussion workflows.
A case starts from a versioned form template, creates a discussion context through bot integration, collects discussion progress, uses AI to evaluate completeness and readiness, then confirms and closes the case with structured write-back.

## Core Workflow
1. Admin defines a versioned form template
2. User creates a case from template
3. User selects participants and fills base fields
4. System releases case and creates discussion group through bot adapter
5. Messages are captured into timeline
6. AI/manual checks evaluate topic completeness
7. When conditions are met, system enters confirmation / closure preparation
8. Final output is generated and reviewed
9. System writes structured payload to outbound Web API
10. Group is dissolved and case is closed / archived

## MVP Scope
Implement a real runnable MVP with these modules and features:

### 1. Template module
- form templates
- template versions
- template fields
- template topics
- output definition placeholder

### 2. Case module
- create case from template
- edit draft base info
- release case
- case status flow
- case detail view data

### 3. Participant module
- assign participants
- assign roles/responsibilities
- store participant metadata

### 4. Topic tracking module
- create case topics from template topics
- track topic status: NotStarted / InDiscussion / Confirmed / Blocked
- manual confirm/update capability

### 5. Message timeline module
- store inbound messages tied to a case/group
- support mock bot message ingestion
- timeline query

### 6. AI evaluation module
- mock + placeholder AI evaluation service boundary
- produce topic evaluation result, pending items, readiness, summary draft
- keep rules configurable / replaceable later

### 7. Confirmation / closure module
- closure checklist
- readiness gate
- final output draft
- outbound write-back request
- close/archive case

### 8. Integration module
- MockZoomBotAdapter
- MockWriteBackApiClient
- queue/event handlers where useful

### 9. Audit module
- log significant actions and status changes

## Non-negotiable Engineering Constraints
- Use modular monolith structure, not microservices
- Keep external integrations behind interfaces/adapters
- Keep AI / confirmation / closure rules flexible and replaceable
- Preserve auditability
- Prefer clear domain boundaries over premature abstraction
- Deliver something runnable, not just documents

## Recommended Technical Shape
- ASP.NET Core Web API for backend
- clean modular folders/projects by domain boundary
- EF Core + PostgreSQL
- RabbitMQ for asynchronous workflows/events only
- simple API endpoints first; UI can remain prototype/static for now if needed

## Suggested Domain Modules
- ConsensusFlow.Modules.Templates
- ConsensusFlow.Modules.Cases
- ConsensusFlow.Modules.Participants
- ConsensusFlow.Modules.Topics
- ConsensusFlow.Modules.Messages
- ConsensusFlow.Modules.AI
- ConsensusFlow.Modules.Closure
- ConsensusFlow.Modules.Integrations
- ConsensusFlow.Modules.Audit

## Suggested Initial Deliverable
Build the first end-to-end vertical slice that can:
1. seed one template
2. create one case
3. assign participants
4. release case
5. create mock discussion group
6. ingest mock messages
7. run mock AI evaluation
8. generate final output draft
9. send mock write-back payload
10. close/archive case

## Guidance for the coding agent
- Read `docs/requirements.md`, `docs/project-memory.md`, and `prototype/` before changing code
- Use the prototype as the UX/domain reference
- Prefer practical implementation over speculative architecture
- If something is still ambiguous, choose a clean extension-friendly default and document it
- Create the runnable foundation first, then increment toward completeness
- Commit logical units as you progress

## Completion target for first autonomous pass
At minimum, leave behind:
- runnable .NET 8 solution
- core module/project structure
- database model/migrations or equivalent setup
- mock bot integration
- mock write-back integration
- basic API endpoints for the core workflow
- seed/sample data aligned to the prototype scenario
- concise docs on how to run the MVP locally
