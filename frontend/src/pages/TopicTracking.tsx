import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import Layout from '../components/Layout'
import { getCaseDetail, confirmTopic, type CaseDetailContract, type CaseTopicContract } from '../api/client'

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

interface ConfirmState {
  topicId: string
  summary: string
  submitting: boolean
}

export default function TopicTracking() {
  const { id } = useParams<{ id: string }>()
  const [detail, setDetail] = useState<CaseDetailContract | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  // 各 topic 的確認 form 展開狀態
  const [confirmState, setConfirmState] = useState<ConfirmState | null>(null)

  function load() {
    if (!id) return
    setLoading(true)
    getCaseDetail(id)
      .then(setDetail)
      .catch(e => setError(e.message))
      .finally(() => setLoading(false))
  }

  useEffect(load, [id])

  function openConfirm(topic: CaseTopicContract) {
    setConfirmState({ topicId: topic.id, summary: topic.lastSummary ?? '', submitting: false })
  }

  function closeConfirm() {
    setConfirmState(null)
  }

  async function submitConfirm() {
    if (!id || !confirmState) return
    setConfirmState(prev => prev ? { ...prev, submitting: true } : null)
    try {
      await confirmTopic(id, confirmState.topicId, confirmState.summary, 'Manual')
      setConfirmState(null)
      load()
    } catch (e: unknown) {
      alert(e instanceof Error ? e.message : '確認失敗')
      setConfirmState(prev => prev ? { ...prev, submitting: false } : null)
    }
  }

  return (
    <Layout
      breadcrumb={<>
        <Link to="/cases">案件列表</Link>
        <span>/</span>
        <Link to={`/cases/${id}`}>{detail?.caseNumber ?? '...'}</Link>
        <span>/</span>
        議題追蹤
      </>}
    >
      {/* 子頁 tabs */}
      {detail && (
        <div className="tabs">
          <Link to={`/cases/${id}`} className="tab">案件詳情</Link>
          <Link to={`/cases/${id}/topics`} className="tab active">議題追蹤</Link>
          <Link to={`/cases/${id}/messages`} className="tab">訊息時間軸</Link>
          <Link to={`/cases/${id}/ai`} className="tab">AI 待辦檢核</Link>
          <Link to={`/cases/${id}/finalize`} className="tab">最終輸出／結案</Link>
        </div>
      )}

      {loading && <p>載入中...</p>}
      {error && <div className="callout callout-danger"><span className="callout-icon">!</span>{error}</div>}

      {detail && (
        <>
          <div className="section-title-row">
            <span className="section-title">議題追蹤</span>
            <span className="badge badge-info">
              {detail.topics.filter(t => t.status === 'Confirmed').length}/{detail.topics.length} 已確認
            </span>
          </div>

          {detail.topics.length === 0 && (
            <div className="callout callout-info">
              <span className="callout-icon">ℹ</span>此案件尚無議題。
            </div>
          )}

          {detail.topics.map(t => (
            <div key={t.id} className="topic-item">
              <div className="topic-header">
                <div style={{ flex: 1 }}>
                  <div className="topic-name">{t.name}</div>
                  <div className="topic-meta">
                    {t.code} · {t.ownerDepartmentHint}
                    {t.isRequired ? ' · 必填' : ''}
                    {t.confirmedBy && ` · 確認人：${t.confirmedBy}`}
                    {t.confirmedAtUtc && ` · ${new Date(t.confirmedAtUtc).toLocaleDateString('zh-TW')}`}
                  </div>
                </div>
                <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
                  <span className={`badge ${topicBadgeClass(t.status)}`}>{TOPIC_STATUS_LABELS[t.status] ?? t.status}</span>
                  {t.status !== 'Confirmed' && (
                    <button
                      className="btn btn-secondary btn-sm"
                      onClick={() => openConfirm(t)}
                      disabled={confirmState?.topicId === t.id}
                    >
                      確認議題
                    </button>
                  )}
                </div>
              </div>

              {t.description && (
                <div className="topic-detail">{t.description}</div>
              )}

              {t.lastSummary && t.status !== 'Confirmed' && (
                <div className="topic-detail" style={{ color: 'var(--text)' }}>
                  <strong>最新摘要：</strong>{t.lastSummary}
                  {t.lastConfidence !== null && (
                    <span className="confidence" style={{ marginLeft: 8 }}>
                      信心度 {Math.round((t.lastConfidence ?? 0) * 100)}%
                      <span className="conf-bar">
                        <span className="conf-fill" style={{ width: `${(t.lastConfidence ?? 0) * 100}%` }} />
                      </span>
                    </span>
                  )}
                </div>
              )}

              {t.status === 'Confirmed' && t.lastSummary && (
                <div className="topic-detail" style={{ color: 'var(--success)' }}>
                  <strong>確認摘要：</strong>{t.lastSummary}
                </div>
              )}

              {/* 確認 form */}
              {confirmState?.topicId === t.id && (
                <div style={{ marginTop: 12, padding: '12px', background: 'var(--accent-light)', borderRadius: 'var(--radius-sm)', border: '1px solid #bfdbfe' }}>
                  <div className="form-group" style={{ marginBottom: 10 }}>
                    <label className="form-label">確認摘要</label>
                    <textarea
                      className="form-control"
                      rows={3}
                      value={confirmState.summary}
                      onChange={e => setConfirmState(prev => prev ? { ...prev, summary: e.target.value } : null)}
                      placeholder="輸入此議題的確認結論..."
                    />
                  </div>
                  <div style={{ display: 'flex', gap: 8 }}>
                    <button
                      className="btn btn-success btn-sm"
                      onClick={submitConfirm}
                      disabled={confirmState.submitting || !confirmState.summary.trim()}
                    >
                      {confirmState.submitting ? '提交中...' : '確認'}
                    </button>
                    <button className="btn btn-secondary btn-sm" onClick={closeConfirm}>取消</button>
                  </div>
                </div>
              )}
            </div>
          ))}
        </>
      )}
    </Layout>
  )
}
