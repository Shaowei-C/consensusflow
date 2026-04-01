const API_BASE = '/api'

// ── Enum 型別 ──

export type CaseStatus = 'Draft' | 'Released' | 'InDiscussion' | 'PendingConfirmation' | 'ReadyToClose' | 'Closed' | 'Archived'
export type CasePriority = 'Normal' | 'High' | 'Urgent'
export type CaseTopicStatus = 'NotStarted' | 'InDiscussion' | 'Confirmed' | 'Blocked'
export type TopicConfirmationSource = 'Manual' | 'AI' | 'Mixed'
export type ParticipantRole = 'Initiator' | 'Coordinator' | 'Stakeholder' | 'TopicOwner' | 'Observer'
export type ParticipantJoinStatus = 'Invited' | 'Joined' | 'PendingAcceptance' | 'Offline'
export type MessageType = 'Human' | 'System' | 'AI'
export type WriteBackStatus = 'Pending' | 'Succeeded' | 'Failed'
export type TemplateFieldType = 'Text' | 'Multiline' | 'Date' | 'Select'
export type TemplateVersionStatus = 'Draft' | 'Published'
export type DiscussionGroupStatus = 'PendingProvisioning' | 'Active' | 'Dissolved' | 'Failed'

// ── Contract 型別 ──

export interface CaseSummaryContract {
  id: string
  caseNumber: string
  title: string
  partNumber: string
  requestingDepartment: string
  status: CaseStatus
  priority: CasePriority
  dueDate: string
  topicCount: number
  confirmedTopicCount: number
  discussionGroupName: string | null
  readyToClose: boolean
}

export interface CaseFieldValueContract {
  key: string
  label: string
  value: string
  sortOrder: number
}

export interface CaseParticipantContract {
  id: string
  name: string
  department: string
  roleTitle: string
  responsibility: string
  participantRole: ParticipantRole
  joinStatus: ParticipantJoinStatus
}

export interface CaseTopicContract {
  id: string
  code: string
  name: string
  description: string
  ownerDepartmentHint: string
  isRequired: boolean
  sortOrder: number
  status: CaseTopicStatus
  lastSummary: string | null
  lastConfidence: number | null
  confirmationSource: TopicConfirmationSource | null
  confirmedBy: string | null
  confirmedAtUtc: string | null
}

export interface DiscussionGroupContract {
  id: string
  provider: string
  name: string
  externalGroupId: string | null
  status: DiscussionGroupStatus
  createdAtUtc: string
  activatedAtUtc: string | null
  dissolvedAtUtc: string | null
}

export interface CaseDetailContract {
  id: string
  caseNumber: string
  title: string
  partNumber: string
  requestingDepartment: string
  background: string
  initiatorName: string
  projectCode: string | null
  templateCode: string
  templateVersionLabel: string
  status: CaseStatus
  priority: CasePriority
  dueDate: string
  createdAtUtc: string
  releasedAtUtc: string | null
  closedAtUtc: string | null
  archivedAtUtc: string | null
  fieldValues: CaseFieldValueContract[]
  participants: CaseParticipantContract[]
  topics: CaseTopicContract[]
  discussionGroup: DiscussionGroupContract | null
  latestAiSummary: string | null
  readyToClose: boolean
  hasSuccessfulWriteBack: boolean
}

export interface GroupMessageContract {
  id: string
  externalMessageId: string
  senderName: string
  senderDepartment: string | null
  content: string
  topicCode: string | null
  messageType: MessageType
  isAiGenerated: boolean
  sentAtUtc: string
}

export interface TemplateFieldContract {
  id: string
  key: string
  label: string
  fieldType: TemplateFieldType
  isRequired: boolean
  sortOrder: number
  options: string[]
}

export interface TemplateTopicContract {
  id: string
  code: string
  name: string
  description: string
  ownerDepartmentHint: string
  isRequired: boolean
  sortOrder: number
}

export interface TemplateVersionContract {
  id: string
  versionNumber: number
  status: TemplateVersionStatus
  notes: string
  outputDefinitionJson: string
  createdAtUtc: string
  fields: TemplateFieldContract[]
  topics: TemplateTopicContract[]
}

export interface TemplateSummaryContract {
  id: string
  code: string
  name: string
  description: string
  defaultOutputTarget: string
  isActive: boolean
  versionCount: number
  currentVersion: TemplateVersionContract | null
}

export interface AiTopicResultContract {
  topicCode: string
  topicName: string
  verdict: string
  reasoning: string
  confidence: number
}

export interface AiEvaluationContract {
  id: string
  caseId: string
  requestedBy: string
  summary: string
  readinessScore: number
  isReadyToClose: boolean
  executedAtUtc: string
  topicResults: AiTopicResultContract[]
}

export interface FinalOutputDraftContract {
  id: string
  caseId: string
  summary: string
  topicConclusionsJson: string
  risks: string
  targetSystem: string
  documentNumber: string
  structuredPayloadJson: string
  isApproved: boolean
  reviewedBy: string | null
  generatedAtUtc: string
  reviewedAtUtc: string | null
}

export interface CreateCaseRequest {
  templateVersionId: string
  partNumber: string
  requestingDepartment: string
  background: string
  dueDate: string
  initiatorName: string
  projectCode?: string
  priority: CasePriority
  title?: string
  participants: []
  additionalFieldValues: Record<string, string>
}

// ── API 函數 ──

async function request<T>(path: string, options?: RequestInit): Promise<T> {
  const res = await fetch(`${API_BASE}${path}`, {
    headers: { 'Content-Type': 'application/json', ...options?.headers },
    ...options,
  })
  if (!res.ok) throw new Error(`HTTP ${res.status}`)
  // 204 No Content 不解析 body
  if (res.status === 204) return undefined as unknown as T
  return res.json()
}

export async function getHealth(): Promise<unknown> {
  return request('/health')
}

export async function getTemplates(): Promise<TemplateSummaryContract[]> {
  return request('/templates')
}

export async function getCases(): Promise<CaseSummaryContract[]> {
  return request('/cases')
}

export async function getCaseDetail(id: string): Promise<CaseDetailContract> {
  return request(`/cases/${id}`)
}

export async function createCase(body: CreateCaseRequest): Promise<CaseDetailContract> {
  return request('/cases', { method: 'POST', body: JSON.stringify(body) })
}

export async function releaseCase(id: string): Promise<unknown> {
  return request(`/cases/${id}/release`, {
    method: 'POST',
    body: JSON.stringify({ requestedBy: '王志明' }),
  })
}

export async function confirmTopic(
  caseId: string,
  topicId: string,
  summary: string,
  source: TopicConfirmationSource = 'Manual'
): Promise<unknown> {
  return request(`/cases/${caseId}/topics/${topicId}/confirm`, {
    method: 'POST',
    body: JSON.stringify({ confirmedBy: '王志明', summary, source }),
  })
}

export async function getCaseMessages(id: string): Promise<GroupMessageContract[]> {
  return request(`/cases/${id}/messages`)
}

export async function triggerAiCheck(id: string): Promise<unknown> {
  return request(`/cases/${id}/ai/check`, {
    method: 'POST',
    body: JSON.stringify({ requestedBy: '王志明' }),
  })
}

export async function getLatestAiEvaluation(id: string): Promise<AiEvaluationContract> {
  return request(`/cases/${id}/ai/latest`)
}

export async function generateFinalOutput(id: string): Promise<FinalOutputDraftContract> {
  return request(`/cases/${id}/finalize`, {
    method: 'POST',
    body: JSON.stringify({ requestedBy: '王志明', targetSystem: 'ERP' }),
  })
}

export async function getFinalOutputDraft(id: string): Promise<FinalOutputDraftContract> {
  return request(`/cases/${id}/finalize`)
}

export async function closeCase(id: string): Promise<unknown> {
  return request(`/cases/${id}/close`, {
    method: 'POST',
    body: JSON.stringify({ requestedBy: '王志明' }),
  })
}

export async function getIntegrationsStatus(): Promise<unknown> {
  return request('/integrations/status')
}
