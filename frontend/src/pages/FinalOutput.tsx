import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import Layout from '../components/Layout'
import {
  getFinalOutputDraft,
  generateFinalOutput,
  closeCase,
  getCaseDetail,
  type FinalOutputDraftContract,
  type CaseDetailContract,
} from '../api/client'

export default function FinalOutput() {
  const { id } = useParams<{ id: string }>()
  const [draft, setDraft] = useState<FinalOutputDraftContract | null>(null)
  const [detail, setDetail] = useState<CaseDetailContract | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [generating, setGenerating] = useState(false)
  const [closing, setClosing] = useState(false)

  function loadDraft() {
    if (!id) return
    setLoading(true)
    getFinalOutputDraft(id)
      .then(setDraft)
      .catch(e => {
        if (e.message.includes('404')) {
          setDraft(null)
        } else {
          setError(e.message)
        }
      })
      .finally(() => setLoading(false))
  }

  useEffect(() => {
    if (!id) return
    getCaseDetail(id).then(setDetail).catch(() => {})
    loadDraft()
  }, [id])

  async function handleGenerate() {
    if (!id) return
    setGenerating(true)
    try {
      const result = await generateFinalOutput(id)
      setDraft(result)
    } catch (e: unknown) {
      alert(e instanceof Error ? e.message : '生成失敗')
    } finally {
      setGenerating(false)
    }
  }

  async function handleClose() {
    if (!id) return
    if (!confirm('確定要結案嗎？此操作不可逆。')) return
    setClosing(true)
    try {
      await closeCase(id)
      // 重新載入案件詳情
      getCaseDetail(id).then(setDetail).catch(() => {})
      alert('已結案')
    } catch (e: unknown) {
      alert(e instanceof Error ? e.message : '結案失敗')
    } finally {
      setClosing(false)
    }
  }

  // 嘗試解析 topicConclusionsJson
  let topicConclusions: Record<string, string> = {}
  if (draft?.topicConclusionsJson) {
    try {
      topicConclusions = JSON.parse(draft.topicConclusionsJson)
    } catch {
      topicConclusions = {}
    }
  }

  const isClosed = detail?.status === 'Closed' || detail?.status === 'Archived'

  return (
    <Layout
      breadcrumb={<>
        <Link to="/cases">案件列表</Link>
        <span>/</span>
        <Link to={`/cases/${id}`}>{detail?.caseNumber ?? '...'}</Link>
        <span>/</span>
        最終輸出／結案
      </>}
      actions={
        <div style={{ display: 'flex', gap: 8 }}>
          {!isClosed && (
            <button className="btn btn-primary btn-sm" onClick={handleGenerate} disabled={generating}>
              {generating ? '生成中...' : '生成最終輸出'}
            </button>
          )}
          {draft && detail?.readyToClose && !isClosed && (
            <button className="btn btn-danger btn-sm" onClick={handleClose} disabled={closing}>
              {closing ? '結案中...' : '結案'}
            </button>
          )}
        </div>
      }
    >
      {detail && (
        <div className="tabs">
          <Link to={`/cases/${id}`} className="tab">案件詳情</Link>
          <Link to={`/cases/${id}/topics`} className="tab">議題追蹤</Link>
          <Link to={`/cases/${id}/messages`} className="tab">訊息時間軸</Link>
          <Link to={`/cases/${id}/ai`} className="tab">AI 待辦檢核</Link>
          <Link to={`/cases/${id}/finalize`} className="tab active">最終輸出／結案</Link>
        </div>
      )}

      {loading && <p>載入中...</p>}
      {error && <div className="callout callout-danger"><span className="callout-icon">!</span>{error}</div>}

      {!loading && !draft && !error && (
        <div className="callout callout-info">
          <span className="callout-icon">ℹ</span>
          尚無最終輸出草稿。請點擊「生成最終輸出」按鈕。
        </div>
      )}

      {draft && (
        <>
          {isClosed && (
            <div className="callout callout-success" style={{ marginBottom: 16 }}>
              <span className="callout-icon">✓</span>此案件已結案。
            </div>
          )}

          <div className="card" style={{ marginBottom: 16 }}>
            <div className="card-header">
              <span className="card-title">最終輸出草稿</span>
              <div style={{ display: 'flex', gap: 8, alignItems: 'center' }}>
                <span className="badge badge-gray">文件號：{draft.documentNumber || '—'}</span>
                <span className="badge badge-info">目標系統：{draft.targetSystem}</span>
                <span className={`badge ${draft.isApproved ? 'badge-success' : 'badge-warning'}`}>
                  {draft.isApproved ? '已核准' : '待核准'}
                </span>
              </div>
            </div>
            <div className="card-body">
              <div className="output-section">
                <div className="output-key">摘要</div>
                <div className="output-val">{draft.summary}</div>
              </div>

              {draft.risks && (
                <div className="output-section">
                  <div className="output-key">風險說明</div>
                  <div className="output-val" style={{ whiteSpace: 'pre-wrap' }}>{draft.risks}</div>
                </div>
              )}

              <div className="output-section">
                <div className="output-key">生成時間</div>
                <div className="output-val">{new Date(draft.generatedAtUtc).toLocaleString('zh-TW')}</div>
              </div>
            </div>
          </div>

          {Object.keys(topicConclusions).length > 0 && (
            <div className="card">
              <div className="card-header">
                <span className="card-title">議題結論</span>
              </div>
              <div className="card-body">
                {Object.entries(topicConclusions).map(([code, conclusion]) => (
                  <div key={code} className="output-section">
                    <div className="output-key">{code}</div>
                    <div className="output-val">{conclusion as string}</div>
                  </div>
                ))}
              </div>
            </div>
          )}
        </>
      )}
    </Layout>
  )
}
