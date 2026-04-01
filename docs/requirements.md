# ConsensusFlow - Initial Requirements Draft

## 1. Business Goal
Build a workflow platform that helps departments complete structured discussion tasks after meetings or during group discussion, then write the confirmed output back into the target system.

Typical use case:
- A user starts a request such as **COF request for xxx part number**
- The system creates a discussion case based on a predefined form template
- The system creates a temporary group through an existing bot API
- Stakeholders discuss within the group
- Users or AI check whether all required topics have been confirmed
- The system generates the final structured result
- The case is closed and the group is dissolved

## 2. Product Vision
Turn unstructured group discussion into a controlled business process with:
- predefined discussion topics
- clear ownership and participants
- traceable message history
- AI-assisted gap detection
- standardized final output
- clean case closure

## 3. Primary Actors

### 3.1 Request Initiator
The person who starts the case and selects or fills in the form.

### 3.2 Discussion Participants
Cross-department members who join the group and provide answers, confirmations, or decisions.

### 3.3 Case Owner / Coordinator
The person responsible for driving the discussion to completion.

### 3.4 AI Assistant
A system component that analyzes messages, identifies unresolved topics, and proposes a structured summary.

### 3.5 Bot Platform
Existing external capability that can:
- create discussion groups
- receive group messages
- read group messages
- dissolve groups

## 4. Core Workflow

### Step 1 - Start Case
- User selects a form template
- User enters key data (example: part number, project code, requester, deadline)
- System creates a case ID
- System loads predefined discussion topics and output format

### Step 2 - Release Group
- System calls bot API to create a dedicated discussion group
- System invites or links required participants
- System posts the case background and required discussion items into the group

### Step 3 - Discussion Phase
- Participants discuss in the group
- Messages are ingested into the case timeline
- System maps messages to discussion topics where possible

### Step 4 - Completeness Check
Two possible modes:

#### 4.4.1 Manual / Active Check
- Users click a button such as "Check Pending Items"
- System lists unresolved topics, unclear statements, and missing confirmations

#### 4.4.2 AI / Passive Check
- AI continuously or periodically reviews messages
- AI detects whether required topics are answered
- AI flags uncertain or conflicting points
- AI reminds the group when there are still pending issues

### Step 5 - Generate Final Output
- System formats the final conclusion according to the predefined output structure
- Output may include:
  - summary
  - agreed decisions
  - pending risks
  - owner assignments
  - timestamps
  - supporting message references

### Step 6 - Closure
- When all required topics are complete, the case can be closed
- Final output is written back to the target system
- Discussion group is dissolved through the bot API
- Case is marked as archived/completed

## 5. Functional Requirements

### 5.1 Form Template Management
The system should support:
- predefined form templates
- topic definitions per template
- required vs optional discussion items
- output format definitions per template

Example template:
- Template name: COF Request
- Required fields:
  - part number
  - requester department
  - purpose
  - due date
- Required discussion topics:
  - technical feasibility
  - schedule impact
  - quality concerns
  - cost impact
  - responsible owner

### 5.2 Case Management
The system should support:
- create case
- edit base information before release
- view case detail
- case status transitions
- search/query cases

Suggested statuses:
- Draft
- Released
- In Discussion
- Pending Confirmation
- Ready to Close
- Closed
- Archived

### 5.3 Group Integration
The system should integrate with the existing bot API to:
- create group
- bind group ID to case ID
- receive group messages
- fetch message history if needed
- dissolve group on closure

### 5.4 Message Capture and Traceability
The system should:
- store incoming group messages
- keep sender and timestamp
- maintain message-to-case linkage
- support message search and audit trail

### 5.5 Topic Tracking
The system should:
- show all predefined discussion topics
- indicate topic status:
  - not started
  - in discussion
  - confirmed
  - blocked
- allow manual topic confirmation by authorized users
- allow AI suggestions for topic status

### 5.6 AI Assistance
The AI module should be able to:
- summarize the discussion by topic
- detect unanswered required items
- detect ambiguous or conflicting statements
- propose follow-up questions
- propose closure readiness
- generate the final structured write-back content

### 5.7 Write-Back to Target System
The system should support writing final structured data back to an existing business system.

Possible modes:
- API write-back
- database write-back
- file/export interface
- manual review and submit

### 5.8 Closure Control
The system should:
- block closure if required items are still unresolved, unless overridden
- show closure checklist
- dissolve the group after confirmed closure
- preserve logs after group dissolution

## 6. Non-Functional Requirements

### 6.1 Auditability
- Every case action should be traceable
- Group messages should be archived for review
- AI-generated conclusions should be distinguishable from human-confirmed content

### 6.2 Security and Access Control
- Only authorized users can create/release/close cases
- Only permitted participants can view case content
- Sensitive discussions should be protected

### 6.3 Reliability
- Bot API failures should be retryable
- Message ingestion should avoid duplicates
- Closure flow should prevent accidental loss of records

### 6.4 Usability
- UI should make pending topics obvious
- Final output should be easy to review before submission
- Participants should understand what still needs confirmation

### 6.5 Extensibility
- New form templates should be easy to add
- AI rules/prompts should be configurable
- Multiple target systems should be supported in the future

## 7. Suggested Data Model (High Level)

### Main entities
- FormTemplate
- TemplateTopic
- Case
- CaseParticipant
- DiscussionGroup
- GroupMessage
- TopicStatus
- FinalSummary
- WriteBackRecord

## 8. Suggested MVP Scope
To reduce risk, MVP should focus on:
- one form type first (example: COF request)
- one bot platform integration
- one target system write-back path
- manual + AI-assisted pending-topic check
- final summary generation
- closure and group dissolve flow

## 9. Open Questions
These should be clarified before design starts:
- What exact system receives the final write-back?
- Is Zoom only the trigger context, or must Zoom transcript integration be included?
- Are discussion groups created in Teams, Telegram, LINE, WeCom, or another platform?
- Can the bot API also invite members automatically?
- Is AI allowed to post reminders automatically into the group?
- Who has authority to confirm a topic as final?
- Should closure require all participants, or only designated owners?
- Should users edit the AI-generated final summary before write-back?
- What is the retention policy for group messages and AI summaries?

## 10. Recommended Next Step
The best next step is to produce a simple product design package with:
1. use case list
2. page flow / wireframe
3. case status flow
4. integration sequence diagram
5. MVP boundary
6. data table draft
