import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import Layout from '../components/Layout'
import { getCases, type CaseSummaryContract, type CaseStatus } from '../api/client'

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

const PRIORITY_LABELS: Record<string, string> = {
  Normal: '一般', High: '高', Urgent: '緊急',
}

export default function CaseList() {
  const [cases, setCases] = useState<CaseSummaryContract[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [search, setSearch] = useState('')
  const [statusFilter, setStatusFilter] = useState<string>('')

  useEffect(() => {
    getCases()
      .then(setCases)
      .catch(e => setError(e.message))
      .finally(() => setLoading(false))
  }, [])

  const filtered = cases.filter(c => {
    const matchSearch = !search ||
      c.title.toLowerCase().includes(search.toLowerCase()) ||
      c.caseNumber.toLowerCase().includes(search.toLowerCase()) ||
      c.partNumber.toLowerCase().includes(search.toLowerCase())
    const matchStatus = !statusFilter || c.status === statusFilter
    return matchSearch && matchStatus
  })

  return (
    <Layout
      title="案件列表"
      actions={<Link to="/cases/new" className="btn btn-primary btn-sm">＋ 建立案件</Link>}
    >
      {loading && <p>載入中...</p>}
      {error && <div className="callout callout-danger"><span className="callout-icon">!</span>{error}</div>}

      {!loading && !error && (
        <div className="card">
          <div className="card-header">
            <span className="card-title">共 {filtered.length} 筆</span>
            <div style={{ display: 'flex', gap: 8 }}>
              <input
                type="text"
                className="form-control"
                placeholder="搜尋案號、標題、料號..."
                value={search}
                onChange={e => setSearch(e.target.value)}
                style={{ width: 220 }}
              />
              <select
                className="form-control"
                value={statusFilter}
                onChange={e => setStatusFilter(e.target.value)}
                style={{ width: 140 }}
              >
                <option value="">全部狀態</option>
                {Object.entries(STATUS_LABELS).map(([k, v]) => (
                  <option key={k} value={k}>{v}</option>
                ))}
              </select>
            </div>
          </div>
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>案號</th>
                  <th>標題</th>
                  <th>料號</th>
                  <th>申請部門</th>
                  <th>狀態</th>
                  <th>優先度</th>
                  <th>議題進度</th>
                  <th>截止日</th>
                  <th></th>
                </tr>
              </thead>
              <tbody>
                {filtered.length === 0 && (
                  <tr>
                    <td colSpan={9} style={{ textAlign: 'center', color: 'var(--text-muted)', padding: 32 }}>
                      沒有符合條件的案件
                    </td>
                  </tr>
                )}
                {filtered.map(c => (
                  <tr key={c.id}>
                    <td className="td-muted">{c.caseNumber}</td>
                    <td>
                      <Link to={`/cases/${c.id}`} style={{ fontWeight: 500 }}>{c.title}</Link>
                    </td>
                    <td className="td-muted">{c.partNumber}</td>
                    <td className="td-muted">{c.requestingDepartment}</td>
                    <td><span className={`badge ${statusBadgeClass(c.status)}`}>{STATUS_LABELS[c.status]}</span></td>
                    <td className="td-muted">{PRIORITY_LABELS[c.priority] ?? c.priority}</td>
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
                      <Link to={`/cases/${c.id}`} className="btn btn-ghost btn-sm">查看詳情</Link>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}
    </Layout>
  )
}
