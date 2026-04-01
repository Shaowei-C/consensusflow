import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import Layout from '../components/Layout'
import { getCases, type CaseSummaryContract } from '../api/client'

function statusLabel(s: string) {
  const map: Record<string, string> = {
    Draft: '草稿', Released: '已發起', InDiscussion: '討論中',
    PendingConfirmation: '待確認', ReadyToClose: '可結案',
    Closed: '已結案', Archived: '已封存',
  }
  return map[s] ?? s
}

function statusBadgeClass(s: string) {
  switch (s) {
    case 'Draft': return 'badge-gray'
    case 'Released': return 'badge-blue'
    case 'InDiscussion': return 'badge-info'
    case 'PendingConfirmation': return 'badge-warning'
    case 'ReadyToClose': return 'badge-success'
    case 'Closed': return 'badge-success'
    case 'Archived': return 'badge-gray'
    default: return 'badge-gray'
  }
}

export default function Dashboard() {
  const [cases, setCases] = useState<CaseSummaryContract[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    getCases()
      .then(setCases)
      .catch(e => setError(e.message))
      .finally(() => setLoading(false))
  }, [])

  const activeCount = cases.filter(c =>
    ['Released', 'InDiscussion', 'PendingConfirmation', 'ReadyToClose'].includes(c.status)
  ).length

  const pendingTopics = cases.reduce((sum, c) => sum + (c.topicCount - c.confirmedTopicCount), 0)

  const closedCount = cases.filter(c => c.status === 'Closed' || c.status === 'Archived').length

  const recent = [...cases]
    .sort((a, b) => a.caseNumber > b.caseNumber ? -1 : 1)
    .slice(0, 5)

  return (
    <Layout title="儀表板">
      {loading && <p>載入中...</p>}
      {error && <div className="callout callout-danger"><span className="callout-icon">!</span>{error}</div>}

      {!loading && !error && (
        <>
          <div className="stat-grid">
            <div className="stat-card">
              <div className="stat-icon">📋</div>
              <div className="stat-label">進行中案件</div>
              <div className="stat-value">{activeCount}</div>
              <div className="stat-sub">共 {cases.length} 筆案件</div>
            </div>
            <div className="stat-card">
              <div className="stat-icon">⏳</div>
              <div className="stat-label">待確認議題</div>
              <div className="stat-value">{pendingTopics}</div>
              <div className="stat-sub">跨所有進行中案件</div>
            </div>
            <div className="stat-card">
              <div className="stat-icon">🤖</div>
              <div className="stat-label">最近 AI 評估</div>
              <div className="stat-value" style={{ fontSize: 20 }}>N/A</div>
              <div className="stat-sub">需進入個別案件查看</div>
            </div>
            <div className="stat-card">
              <div className="stat-icon">✅</div>
              <div className="stat-label">已結案案件</div>
              <div className="stat-value">{closedCount}</div>
              <div className="stat-sub">含封存</div>
            </div>
          </div>

          <div className="card">
            <div className="card-header">
              <span className="card-title">近期案件</span>
              <Link to="/cases" className="btn btn-secondary btn-sm">查看全部</Link>
            </div>
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>案號</th>
                    <th>標題</th>
                    <th>部門</th>
                    <th>狀態</th>
                    <th>議題進度</th>
                    <th>截止日</th>
                    <th></th>
                  </tr>
                </thead>
                <tbody>
                  {recent.length === 0 && (
                    <tr><td colSpan={7} style={{ textAlign: 'center', color: 'var(--text-muted)' }}>尚無案件</td></tr>
                  )}
                  {recent.map(c => (
                    <tr key={c.id}>
                      <td className="td-muted">{c.caseNumber}</td>
                      <td>{c.title}</td>
                      <td className="td-muted">{c.requestingDepartment}</td>
                      <td><span className={`badge ${statusBadgeClass(c.status)}`}>{statusLabel(c.status)}</span></td>
                      <td>
                        <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
                          <div className="progress" style={{ width: 60 }}>
                            <div
                              className="progress-bar progress-bar-success"
                              style={{ width: c.topicCount > 0 ? `${(c.confirmedTopicCount / c.topicCount) * 100}%` : '0%' }}
                            />
                          </div>
                          <span className="td-muted">{c.confirmedTopicCount}/{c.topicCount}</span>
                        </div>
                      </td>
                      <td className="td-muted">{new Date(c.dueDate).toLocaleDateString('zh-TW')}</td>
                      <td>
                        <Link to={`/cases/${c.id}`} className="btn btn-ghost btn-sm">查看</Link>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        </>
      )}
    </Layout>
  )
}
