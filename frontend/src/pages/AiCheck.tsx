import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import Layout from '../components/Layout'
import { getLatestAiEvaluation, triggerAiCheck, getCaseDetail, type AiEvaluationContract, type CaseDetailContract } from '../api/client'

export default function AiCheck() {
  const { id } = useParams<{ id: string }>()
  const [evaluation, setEvaluation] = useState<AiEvaluationContract | null>(null)
  const [detail, setDetail] = useState<CaseDetailContract | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [triggering, setTriggering] = useState(false)

  function loadDetail() {
    if (!id) return
    getCaseDetail(id).then(setDetail).catch(() => {})
  }

  function loadEvaluation() {
    if (!id) return
    setLoading(true)
    getLatestAiEvaluation(id)
      .then(setEvaluation)
      .catch(e => {
        // 404 表示尚無評估，不視為錯誤
        if (e.message.includes('404')) {
          setEvaluation(null)
        } else {
          setError(e.message)
        }
      })
      .finally(() => setLoading(false))
  }

  useEffect(() => {
    loadDetail()
    loadEvaluation()
  }, [id])

  async function handleTrigger() {
    if (!id) return
    setTriggering(true)
    try {
      await triggerAiCheck(id)
      // 等一秒讓後端處理
      await new Promise(r => setTimeout(r, 1000))
      loadEvaluation()
    } catch (e: unknown) {
      alert(e instanceof Error ? e.message : 'AI 檢核失敗')
    } finally {
      setTriggering(false)
    }
  }

  function verdictClass(verdict: string) {
    switch (verdict?.toLowerCase()) {
      case 'confirmed':
      case 'resolved': return 'resolved'
      case 'pending': return 'pending'
      case 'risk':
      case 'blocked': return 'risk'
      default: return 'ai'
    }
  }

  return (
    <Layout
      breadcrumb={<>
        <Link to="/cases">案件列表</Link>
        <span>/</span>
        <Link to={`/cases/${id}`}>{detail?.caseNumber ?? '...'}</Link>
        <span>/</span>
        AI 待辦檢核
      </>}
      actions={
        <button className="btn btn-primary btn-sm" onClick={handleTrigger} disabled={triggering}>
          {triggering ? '檢核中...' : '觸發 AI 檢核'}
        </button>
      }
    >
      {detail && (
        <div className="tabs">
          <Link to={`/cases/${id}`} className="tab">案件詳情</Link>
          <Link to={`/cases/${id}/topics`} className="tab">議題追蹤</Link>
          <Link to={`/cases/${id}/messages`} className="tab">訊息時間軸</Link>
          <Link to={`/cases/${id}/ai`} className="tab active">AI 待辦檢核</Link>
          <Link to={`/cases/${id}/finalize`} className="tab">最終輸出／結案</Link>
        </div>
      )}

      {loading && <p>載入中...</p>}
      {error && <div className="callout callout-danger"><span className="callout-icon">!</span>{error}</div>}

      {!loading && !evaluation && !error && (
        <div className="callout callout-info">
          <span className="callout-icon">ℹ</span>
          尚無 AI 評估結果。點擊右上角「觸發 AI 檢核」按鈕開始分析。
        </div>
      )}

      {evaluation && (
        <>
          <div className="card" style={{ marginBottom: 16 }}>
            <div className="card-header">
              <span className="card-title">整體評估結果</span>
              <span className={`badge ${evaluation.isReadyToClose ? 'badge-success' : 'badge-warning'}`}>
                {evaluation.isReadyToClose ? '可結案' : '尚未就緒'}
              </span>
            </div>
            <div className="card-body">
              <div className="form-row" style={{ marginBottom: 16 }}>
                <div className="stat-card">
                  <div className="stat-label">就緒分數</div>
                  <div className="stat-value">{Math.round(evaluation.readinessScore * 100)}<span style={{ fontSize: 16, fontWeight: 400 }}>%</span></div>
                </div>
                <div className="stat-card">
                  <div className="stat-label">執行時間</div>
                  <div className="stat-value" style={{ fontSize: 16 }}>{new Date(evaluation.executedAtUtc).toLocaleString('zh-TW')}</div>
                </div>
              </div>
              <div className="output-section">
                <div className="output-key">AI 摘要</div>
                <div className="output-val">{evaluation.summary}</div>
              </div>
            </div>
          </div>

          <div className="section-title">各議題 AI 分析</div>
          {evaluation.topicResults.map(r => (
            <div key={r.topicCode} className={`ai-result-item ${verdictClass(r.verdict)}`}>
              <div className="ai-result-title">{r.topicName} <span className="text-muted text-sm">({r.topicCode})</span></div>
              <div className="ai-result-body">{r.reasoning}</div>
              <div className="confidence">
                信心度 {Math.round(r.confidence * 100)}%
                <span className="conf-bar">
                  <span className="conf-fill" style={{ width: `${r.confidence * 100}%` }} />
                </span>
                <span className="badge badge-gray" style={{ marginLeft: 8 }}>{r.verdict}</span>
              </div>
            </div>
          ))}
        </>
      )}
    </Layout>
  )
}
