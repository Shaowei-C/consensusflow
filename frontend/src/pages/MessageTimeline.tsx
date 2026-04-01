import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import Layout from '../components/Layout'
import { getCaseMessages, getCaseDetail, type GroupMessageContract, type CaseDetailContract } from '../api/client'

function dotClass(type: string, isAi: boolean) {
  if (isAi) return 'dot-purple'
  switch (type) {
    case 'System': return 'dot-gray'
    case 'AI': return 'dot-purple'
    default: return ''
  }
}

function msgCardClass(type: string, isAi: boolean) {
  if (isAi || type === 'AI') return 'ai-msg'
  if (type === 'System') return 'system-msg'
  return ''
}

export default function MessageTimeline() {
  const { id } = useParams<{ id: string }>()
  const [messages, setMessages] = useState<GroupMessageContract[]>([])
  const [detail, setDetail] = useState<CaseDetailContract | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    if (!id) return
    Promise.all([
      getCaseMessages(id),
      getCaseDetail(id),
    ])
      .then(([msgs, d]) => {
        setMessages(msgs)
        setDetail(d)
      })
      .catch(e => setError(e.message))
      .finally(() => setLoading(false))
  }, [id])

  return (
    <Layout
      breadcrumb={<>
        <Link to="/cases">案件列表</Link>
        <span>/</span>
        <Link to={`/cases/${id}`}>{detail?.caseNumber ?? '...'}</Link>
        <span>/</span>
        訊息時間軸
      </>}
    >
      {detail && (
        <div className="tabs">
          <Link to={`/cases/${id}`} className="tab">案件詳情</Link>
          <Link to={`/cases/${id}/topics`} className="tab">議題追蹤</Link>
          <Link to={`/cases/${id}/messages`} className="tab active">訊息時間軸</Link>
          <Link to={`/cases/${id}/ai`} className="tab">AI 待辦檢核</Link>
          <Link to={`/cases/${id}/finalize`} className="tab">最終輸出／結案</Link>
        </div>
      )}

      {loading && <p>載入中...</p>}
      {error && <div className="callout callout-danger"><span className="callout-icon">!</span>{error}</div>}

      {!loading && !error && (
        <>
          <div className="section-title-row" style={{ marginBottom: 20 }}>
            <span className="section-title">訊息時間軸</span>
            <span className="badge badge-gray">{messages.length} 則訊息</span>
          </div>

          {messages.length === 0 && (
            <div className="callout callout-info">
              <span className="callout-icon">ℹ</span>尚無訊息記錄。
            </div>
          )}

          <div className="timeline">
            {messages.map(m => (
              <div key={m.id} className="timeline-item">
                <div className={`timeline-dot ${dotClass(m.messageType, m.isAiGenerated)}`} />
                <div className="timeline-time">
                  {new Date(m.sentAtUtc).toLocaleString('zh-TW')}
                  {m.senderDepartment && ` · ${m.senderDepartment}`}
                </div>
                <div className="timeline-body">
                  <span className="timeline-sender">
                    {m.isAiGenerated ? '🤖 ' : ''}{m.senderName}
                  </span>
                  <div className={`timeline-msg-card ${msgCardClass(m.messageType, m.isAiGenerated)}`}>
                    {m.content}
                  </div>
                  {m.topicCode && (
                    <span className="msg-tag">#{m.topicCode}</span>
                  )}
                </div>
              </div>
            ))}
          </div>
        </>
      )}
    </Layout>
  )
}
