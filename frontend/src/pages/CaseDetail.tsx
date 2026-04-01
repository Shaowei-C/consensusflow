import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import Layout from '../components/Layout'
import { getCaseDetail, releaseCase, type CaseDetailContract, type CaseStatus } from '../api/client'

const STATUS_FLOW: CaseStatus[] = ['Draft', 'Released', 'InDiscussion', 'PendingConfirmation', 'ReadyToClose', 'Closed']

const STATUS_LABELS: Record<CaseStatus, string> = {
  Draft: '草稿',
  Released: '已發起',
  InDiscussion: '討論中',
  PendingConfirmation: '待確認',
  ReadyToClose: '可結案',
  Closed: '已結案',
  Archived: '已封存',
}

function statusBadgeClass(s: CaseStatus) {
  switch (s) {
    case 'Draft': return 'badge-gray'
    case 'Released': return 'badge-blue'
    case 'InDiscussion': return 'badge-info'
    case 'PendingConfirmation': return 'badge-warning'
    case 'ReadyToClose': return 'badge-success'
    case 'Closed': return 'badge-success'
    case 'Archived': return 'badge-gray'
  }
}

const TOPIC_STATUS_LABELS: Record<string, string> = {
  NotStarted: '未開始', InDiscussion: '討論中', Confirmed: '已確認', Blocked: '卡關',
}

function topicBadgeClass(s: string) {
  switch (s) {
    case 'Confirmed': return 'badge-success'
    case 'InDiscussion': return 'badge-info'
    case 'Blocked': return 'badge-danger'
    default: return 'badge-gray'
  }
}

const PARTICIPANT_ROLE_LABELS: Record<string, string> = {
  Initiator: '發起人', Coordinator: '協調人', Stakeholder: '關係人',
  TopicOwner: '議題負責人', Observer: '觀察者',
}

const AVATAR_COLORS = ['avatar-blue', 'avatar-green', 'avatar-orange', 'avatar-purple', 'avatar-teal']

export default function CaseDetail() {
  const { id } = useParams<{ id: string }>()
  const [detail, setDetail] = useState<CaseDetailContract | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [releasing, setReleasing] = useState(false)

  function load() {
    if (!id) return
    setLoading(true)
    getCaseDetail(id)
      .then(setDetail)
      .catch(e => setError(e.message))
      .finally(() => setLoading(false))
  }

  useEffect(load, [id])

  async function handleRelease() {
    if (!id) return
    setReleasing(true)
    try {
      await releaseCase(id)
      load()
    } catch (e: unknown) {
      alert(e instanceof Error ? e.message : '發起失敗')
    } finally {
      setReleasing(false)
    }
  }

  const flowIndex = detail ? STATUS_FLOW.indexOf(detail.status) : -1

  return (
    <Layout
      breadcrumb={<>
        <Link to="/cases">案件列表</Link>
        <span>/</span>
        {detail ? detail.caseNumber : '載入中...'}
      </>}
      actions={
        detail && (
          <>
            {detail.status === 'Draft' && (
              <button className="btn btn-primary btn-sm" onClick={handleRelease} disabled={releasing}>
                {releasing ? '發起中...' : '發起案件'}
              </button>
            )}
          </>
        )
      }
    >
      {loading && <p>載入中...</p>}
      {error && <div className="callout callout-danger"><span className="callout-icon">!</span>{error}</div>}

      {detail && (
        <>
          {/* 案件子頁導覽 tabs */}
          <div className="tabs">
            <Link to={`/cases/${id}`} className="tab active">案件詳情</Link>
            <Link to={`/cases/${id}/topics`} className="tab">議題追蹤</Link>
            <Link to={`/cases/${id}/messages`} className="tab">訊息時間軸</Link>
            <Link to={`/cases/${id}/ai`} className="tab">AI 待辦檢核</Link>
            <Link to={`/cases/${id}/finalize`} className="tab">最終輸出／結案</Link>
          </div>

          {/* 狀態流 */}
          <div className="status-flow mb-20">
            {STATUS_FLOW.map((s, i) => (
              <span key={s}>
                <span className={`sf-step${i < flowIndex ? ' done' : ''}${i === flowIndex ? ' current' : ''}`}>
                  {STATUS_LABELS[s]}
                </span>
                {i < STATUS_FLOW.length - 1 && <span className="sf-arrow">›</span>}
              </span>
            ))}
          </div>

          <div className="grid-2" style={{ marginBottom: 16 }}>
            {/* 基本資訊 */}
            <div className="card">
              <div className="card-header">
                <span className="card-title">基本資訊</span>
                <span className={`badge ${statusBadgeClass(detail.status)}`}>{STATUS_LABELS[detail.status]}</span>
              </div>
              <div className="card-body">
                <div className="output-section">
                  <div className="output-key">標題</div>
                  <div className="output-val">{detail.title}</div>
                </div>
                <div className="form-row">
                  <div className="output-section">
                    <div className="output-key">案號</div>
                    <div className="output-val">{detail.caseNumber}</div>
                  </div>
                  <div className="output-section">
                    <div className="output-key">料號</div>
                    <div className="output-val">{detail.partNumber}</div>
                  </div>
                </div>
                <div className="form-row">
                  <div className="output-section">
                    <div className="output-key">申請部門</div>
                    <div className="output-val">{detail.requestingDepartment}</div>
                  </div>
                  <div className="output-section">
                    <div className="output-key">發起人</div>
                    <div className="output-val">{detail.initiatorName}</div>
                  </div>
                </div>
                <div className="form-row">
                  <div className="output-section">
                    <div className="output-key">截止日</div>
                    <div className="output-val">{new Date(detail.dueDate).toLocaleDateString('zh-TW')}</div>
                  </div>
                  <div className="output-section">
                    <div className="output-key">範本</div>
                    <div className="output-val">{detail.templateCode} {detail.templateVersionLabel}</div>
                  </div>
                </div>
                {detail.projectCode && (
                  <div className="output-section">
                    <div className="output-key">專案代碼</div>
                    <div className="output-val">{detail.projectCode}</div>
                  </div>
                )}
                <div className="output-section">
                  <div className="output-key">背景說明</div>
                  <div className="output-val" style={{ whiteSpace: 'pre-wrap' }}>{detail.background}</div>
                </div>
              </div>
            </div>

            {/* 討論群組 */}
            <div>
              <div className="card" style={{ marginBottom: 16 }}>
                <div className="card-header">
                  <span className="card-title">討論群組</span>
                </div>
                <div className="card-body">
                  {detail.discussionGroup ? (
                    <>
                      <div className="output-section">
                        <div className="output-key">群組名稱</div>
                        <div className="output-val">{detail.discussionGroup.name}</div>
                      </div>
                      <div className="output-section">
                        <div className="output-key">平台</div>
                        <div className="output-val">{detail.discussionGroup.provider}</div>
                      </div>
                      <div className="output-section">
                        <div className="output-key">狀態</div>
                        <div className="output-val">{detail.discussionGroup.status}</div>
                      </div>
                    </>
                  ) : (
                    <p className="text-muted">尚未建立討論群組</p>
                  )}
                </div>
              </div>

              {/* AI 摘要 */}
              {detail.latestAiSummary && (
                <div className="card">
                  <div className="card-header">
                    <span className="card-title">最新 AI 摘要</span>
                  </div>
                  <div className="card-body">
                    <p style={{ fontSize: 13.5, color: 'var(--text)' }}>{detail.latestAiSummary}</p>
                  </div>
                </div>
              )}
            </div>
          </div>

          {/* 議題列表 */}
          <div className="card" style={{ marginBottom: 16 }}>
            <div className="card-header">
              <span className="card-title">議題清單</span>
              <span className="badge badge-info">
                {detail.topics.filter(t => t.status === 'Confirmed').length}/{detail.topics.length} 已確認
              </span>
            </div>
            <div className="card-body">
              {detail.topics.length === 0 && <p className="text-muted">無議題</p>}
              {detail.topics.map(t => (
                <div key={t.id} className="topic-item">
                  <div className="topic-header">
                    <div>
                      <div className="topic-name">{t.name}</div>
                      <div className="topic-meta">{t.code} · {t.ownerDepartmentHint}{t.isRequired ? ' · 必填' : ''}</div>
                    </div>
                    <span className={`badge ${topicBadgeClass(t.status)}`}>{TOPIC_STATUS_LABELS[t.status] ?? t.status}</span>
                  </div>
                  {t.lastSummary && (
                    <div className="topic-detail">{t.lastSummary}</div>
                  )}
                </div>
              ))}
            </div>
          </div>

          {/* 參與者 */}
          <div className="card">
            <div className="card-header">
              <span className="card-title">參與者</span>
              <span className="badge badge-gray">{detail.participants.length} 人</span>
            </div>
            <div className="card-body">
              {detail.participants.length === 0 && <p className="text-muted">尚無參與者</p>}
              {detail.participants.map((p, i) => (
                <div key={p.id} className="member-row">
                  <div className={`avatar ${AVATAR_COLORS[i % AVATAR_COLORS.length]}`}>
                    {p.name.charAt(0)}
                  </div>
                  <div className="member-info">
                    <div className="member-name">{p.name}</div>
                    <div className="member-role">{p.department} · {PARTICIPANT_ROLE_LABELS[p.participantRole] ?? p.participantRole}</div>
                  </div>
                  <span className="badge badge-gray">{p.joinStatus}</span>
                </div>
              ))}
            </div>
          </div>
        </>
      )}
    </Layout>
  )
}
