import { useEffect, useState } from 'react'
import Layout from '../components/Layout'
import { getIntegrationsStatus, getHealth } from '../api/client'

interface IntegrationStatusData {
  botService?: { status: string; [key: string]: unknown }
  writeBackService?: { status: string; [key: string]: unknown }
  status?: string
  [key: string]: unknown
}

interface HealthData {
  status?: string
  [key: string]: unknown
}

function statusBadge(s: string | undefined) {
  if (!s) return <span className="badge badge-gray">未知</span>
  const lower = s.toLowerCase()
  if (lower === 'healthy' || lower === 'ok' || lower === 'running') return <span className="badge badge-success">{s}</span>
  if (lower === 'degraded' || lower === 'warning') return <span className="badge badge-warning">{s}</span>
  if (lower === 'unhealthy' || lower === 'error' || lower === 'failed') return <span className="badge badge-danger">{s}</span>
  return <span className="badge badge-gray">{s}</span>
}

export default function GroupStatus() {
  const [integration, setIntegration] = useState<IntegrationStatusData | null>(null)
  const [health, setHealth] = useState<HealthData | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    Promise.all([
      getIntegrationsStatus().then(d => setIntegration(d as IntegrationStatusData)).catch(() => {}),
      getHealth().then(d => setHealth(d as HealthData)).catch(() => {}),
    ])
      .catch(e => setError(e.message))
      .finally(() => setLoading(false))
  }, [])

  return (
    <Layout title="群組整合狀態">
      {loading && <p>載入中...</p>}
      {error && <div className="callout callout-danger"><span className="callout-icon">!</span>{error}</div>}

      {!loading && (
        <>
          {/* 系統健康狀態 */}
          <div className="card" style={{ marginBottom: 16 }}>
            <div className="card-header">
              <span className="card-title">系統健康狀態</span>
            </div>
            <div className="card-body">
              {!health && <p className="text-muted">無法取得健康狀態</p>}
              {health && (
                <div style={{ display: 'flex', gap: 16, alignItems: 'center' }}>
                  <span className="output-key" style={{ marginBottom: 0 }}>API 狀態</span>
                  {statusBadge(health.status as string ?? 'Healthy')}
                </div>
              )}
            </div>
          </div>

          {/* 整合服務狀態 */}
          <div className="card">
            <div className="card-header">
              <span className="card-title">整合服務狀態</span>
            </div>
            <div className="card-body">
              {!integration && <p className="text-muted">無法取得整合狀態</p>}
              {integration && (
                <>
                  {/* 頂層 status */}
                  {integration.status && (
                    <div className="output-section" style={{ marginBottom: 12 }}>
                      <div className="output-key">整體狀態</div>
                      <div className="output-val">{statusBadge(integration.status)}</div>
                    </div>
                  )}

                  {/* botService */}
                  {integration.botService && (
                    <div className="output-section" style={{ marginBottom: 12 }}>
                      <div className="output-key">Bot 服務</div>
                      <div className="output-val" style={{ display: 'flex', gap: 8, alignItems: 'center' }}>
                        {statusBadge(integration.botService.status)}
                        {Object.entries(integration.botService)
                          .filter(([k]) => k !== 'status')
                          .map(([k, v]) => (
                            <span key={k} className="badge badge-gray">{k}: {String(v)}</span>
                          ))
                        }
                      </div>
                    </div>
                  )}

                  {/* writeBackService */}
                  {integration.writeBackService && (
                    <div className="output-section" style={{ marginBottom: 12 }}>
                      <div className="output-key">回寫服務</div>
                      <div className="output-val" style={{ display: 'flex', gap: 8, alignItems: 'center' }}>
                        {statusBadge(integration.writeBackService.status)}
                        {Object.entries(integration.writeBackService)
                          .filter(([k]) => k !== 'status')
                          .map(([k, v]) => (
                            <span key={k} className="badge badge-gray">{k}: {String(v)}</span>
                          ))
                        }
                      </div>
                    </div>
                  )}

                  {/* 其他欄位動態顯示 */}
                  {Object.entries(integration)
                    .filter(([k]) => !['status', 'botService', 'writeBackService'].includes(k))
                    .map(([k, v]) => (
                      <div key={k} className="output-section" style={{ marginBottom: 12 }}>
                        <div className="output-key">{k}</div>
                        <div className="output-val">{typeof v === 'object' ? JSON.stringify(v, null, 2) : String(v)}</div>
                      </div>
                    ))
                  }
                </>
              )}
            </div>
          </div>
        </>
      )}
    </Layout>
  )
}
