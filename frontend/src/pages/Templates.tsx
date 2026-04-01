import { useEffect, useState } from 'react'
import Layout from '../components/Layout'
import { getTemplates, type TemplateSummaryContract } from '../api/client'

export default function Templates() {
  const [templates, setTemplates] = useState<TemplateSummaryContract[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [expanded, setExpanded] = useState<Set<string>>(new Set())

  useEffect(() => {
    getTemplates()
      .then(setTemplates)
      .catch(e => setError(e.message))
      .finally(() => setLoading(false))
  }, [])

  function toggleExpand(id: string) {
    setExpanded(prev => {
      const next = new Set(prev)
      if (next.has(id)) next.delete(id)
      else next.add(id)
      return next
    })
  }

  return (
    <Layout title="表單範本管理">
      {loading && <p>載入中...</p>}
      {error && <div className="callout callout-danger"><span className="callout-icon">!</span>{error}</div>}

      {!loading && !error && (
        <>
          <div className="section-title-row">
            <span className="section-title">所有範本</span>
            <span className="badge badge-gray">{templates.length} 個</span>
          </div>

          {templates.length === 0 && (
            <div className="callout callout-info">
              <span className="callout-icon">ℹ</span>尚無範本資料。
            </div>
          )}

          {templates.map(t => (
            <div key={t.id} className="card" style={{ marginBottom: 12 }}>
              <div className="card-header">
                <div>
                  <div className="card-title">{t.name}</div>
                  <div className="text-muted text-sm" style={{ marginTop: 2 }}>{t.code} · {t.description}</div>
                </div>
                <div style={{ display: 'flex', gap: 8, alignItems: 'center' }}>
                  <span className={`badge ${t.isActive ? 'badge-success' : 'badge-gray'}`}>
                    {t.isActive ? '啟用中' : '停用'}
                  </span>
                  <span className="badge badge-gray">{t.versionCount} 個版本</span>
                  <span className="badge badge-blue">輸出：{t.defaultOutputTarget}</span>
                  <button
                    className="btn btn-secondary btn-sm"
                    onClick={() => toggleExpand(t.id)}
                  >
                    {expanded.has(t.id) ? '收合' : '展開議題'}
                  </button>
                </div>
              </div>

              {expanded.has(t.id) && t.currentVersion && (
                <div className="card-body">
                  <div className="section-title" style={{ marginBottom: 12 }}>
                    版本 v{t.currentVersion.versionNumber}
                    <span className={`badge ${t.currentVersion.status === 'Published' ? 'badge-success' : 'badge-gray'}`} style={{ marginLeft: 8 }}>
                      {t.currentVersion.status === 'Published' ? '已發布' : '草稿'}
                    </span>
                  </div>

                  {t.currentVersion.notes && (
                    <div className="output-section" style={{ marginBottom: 12 }}>
                      <div className="output-key">版本說明</div>
                      <div className="output-val">{t.currentVersion.notes}</div>
                    </div>
                  )}

                  <div style={{ marginBottom: 16 }}>
                    <div className="text-muted text-sm" style={{ marginBottom: 8, fontWeight: 600, textTransform: 'uppercase', letterSpacing: '0.5px' }}>
                      議題清單（{t.currentVersion.topics.length} 個）
                    </div>
                    {t.currentVersion.topics.length === 0 && (
                      <p className="text-muted">無議題</p>
                    )}
                    {t.currentVersion.topics
                      .sort((a, b) => a.sortOrder - b.sortOrder)
                      .map(topic => (
                        <div key={topic.id} className="topic-item">
                          <div className="topic-header">
                            <div>
                              <div className="topic-name">{topic.name}</div>
                              <div className="topic-meta">
                                {topic.code} · {topic.ownerDepartmentHint}
                                {topic.isRequired ? ' · 必填' : ''}
                              </div>
                            </div>
                          </div>
                          {topic.description && (
                            <div className="topic-detail">{topic.description}</div>
                          )}
                        </div>
                      ))
                    }
                  </div>

                  {t.currentVersion.fields.length > 0 && (
                    <div>
                      <div className="text-muted text-sm" style={{ marginBottom: 8, fontWeight: 600, textTransform: 'uppercase', letterSpacing: '0.5px' }}>
                        自訂欄位（{t.currentVersion.fields.length} 個）
                      </div>
                      <div className="table-wrap">
                        <table>
                          <thead>
                            <tr>
                              <th>欄位 Key</th>
                              <th>標籤</th>
                              <th>類型</th>
                              <th>必填</th>
                            </tr>
                          </thead>
                          <tbody>
                            {t.currentVersion.fields.map(f => (
                              <tr key={f.id}>
                                <td className="td-muted">{f.key}</td>
                                <td>{f.label}</td>
                                <td className="td-muted">{f.fieldType}</td>
                                <td>{f.isRequired ? <span className="badge badge-warning">必填</span> : '—'}</td>
                              </tr>
                            ))}
                          </tbody>
                        </table>
                      </div>
                    </div>
                  )}
                </div>
              )}
            </div>
          ))}
        </>
      )}
    </Layout>
  )
}
