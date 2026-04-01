import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import Layout from '../components/Layout'
import { getTemplates, createCase, type TemplateSummaryContract, type CasePriority } from '../api/client'

interface FormData {
  partNumber: string
  requestingDepartment: string
  background: string
  dueDate: string
  initiatorName: string
  projectCode: string
  priority: CasePriority
  title: string
}

const INITIAL_FORM: FormData = {
  partNumber: '',
  requestingDepartment: '',
  background: '',
  dueDate: '',
  initiatorName: '王志明',
  projectCode: '',
  priority: 'Normal',
  title: '',
}

export default function CaseCreate() {
  const navigate = useNavigate()
  const [step, setStep] = useState(1)
  const [templates, setTemplates] = useState<TemplateSummaryContract[]>([])
  const [loadingTemplates, setLoadingTemplates] = useState(true)
  const [selectedTemplate, setSelectedTemplate] = useState<TemplateSummaryContract | null>(null)
  const [form, setForm] = useState<FormData>(INITIAL_FORM)
  const [submitting, setSubmitting] = useState(false)
  const [submitError, setSubmitError] = useState<string | null>(null)

  useEffect(() => {
    getTemplates()
      .then(data => setTemplates(data.filter(t => t.isActive && t.currentVersion)))
      .catch(() => setTemplates([]))
      .finally(() => setLoadingTemplates(false))
  }, [])

  function handleFormChange(field: keyof FormData, value: string) {
    setForm(prev => ({ ...prev, [field]: value }))
  }

  async function handleSubmit() {
    if (!selectedTemplate?.currentVersion) return
    setSubmitting(true)
    setSubmitError(null)
    try {
      const result = await createCase({
        templateVersionId: selectedTemplate.currentVersion.id,
        partNumber: form.partNumber,
        requestingDepartment: form.requestingDepartment,
        background: form.background,
        dueDate: form.dueDate,
        initiatorName: form.initiatorName,
        projectCode: form.projectCode || undefined,
        priority: form.priority,
        title: form.title || undefined,
        participants: [],
        additionalFieldValues: {},
      })
      navigate(`/cases/${result.id}`)
    } catch (e: unknown) {
      setSubmitError(e instanceof Error ? e.message : '建立失敗')
    } finally {
      setSubmitting(false)
    }
  }

  const stepClass = (n: number) => {
    if (n < step) return 'step done'
    if (n === step) return 'step active'
    return 'step'
  }

  const dividerClass = (n: number) => `step-divider${n < step ? ' done' : ''}`

  return (
    <Layout
      breadcrumb={<>案件列表 <span>/</span> 建立新案件</>}
      title="建立新案件"
    >
      {/* 步驟指示器 */}
      <div className="steps" style={{ marginBottom: 28 }}>
        <div className={stepClass(1)}>
          <div className="step-num">{step > 1 ? '✓' : '1'}</div>
          <div className="step-label">選擇範本</div>
        </div>
        <div className={dividerClass(1)} />
        <div className={stepClass(2)}>
          <div className="step-num">{step > 2 ? '✓' : '2'}</div>
          <div className="step-label">填寫基本資訊</div>
        </div>
        <div className={dividerClass(2)} />
        <div className={stepClass(3)}>
          <div className="step-num">3</div>
          <div className="step-label">確認並發起</div>
        </div>
      </div>

      {/* Step 1: 選擇範本 */}
      {step === 1 && (
        <div className="card">
          <div className="card-header">
            <span className="card-title">選擇案件範本</span>
          </div>
          <div className="card-body">
            {loadingTemplates && <p>載入中...</p>}
            {!loadingTemplates && templates.length === 0 && (
              <p className="text-muted">目前沒有可用的範本</p>
            )}
            <div className="grid-2">
              {templates.map(t => (
                <div
                  key={t.id}
                  className={`template-card${selectedTemplate?.id === t.id ? ' selected' : ''}`}
                  onClick={() => setSelectedTemplate(t)}
                >
                  <div className="template-name">{t.name}</div>
                  <div className="template-desc">{t.description}</div>
                  <div className="template-meta">
                    <span className="badge badge-blue">{t.currentVersion?.versionNumber ? `v${t.currentVersion.versionNumber}` : '無版本'}</span>
                    <span className="badge badge-gray">{t.currentVersion?.topics.length ?? 0} 個議題</span>
                    <span className="badge badge-gray">輸出: {t.defaultOutputTarget}</span>
                  </div>
                </div>
              ))}
            </div>
          </div>
          <div className="card-footer" style={{ display: 'flex', justifyContent: 'flex-end' }}>
            <button
              className="btn btn-primary"
              disabled={!selectedTemplate}
              onClick={() => setStep(2)}
            >
              下一步
            </button>
          </div>
        </div>
      )}

      {/* Step 2: 填寫基本資訊 */}
      {step === 2 && (
        <div className="card">
          <div className="card-header">
            <span className="card-title">填寫基本資訊</span>
          </div>
          <div className="card-body">
            <div className="form-group">
              <label className="form-label">標題（選填）</label>
              <input
                className="form-control"
                value={form.title}
                onChange={e => handleFormChange('title', e.target.value)}
                placeholder="留空將自動產生"
              />
            </div>
            <div className="form-row">
              <div className="form-group">
                <label className="form-label">料號 <span className="required">*</span></label>
                <input
                  className="form-control"
                  value={form.partNumber}
                  onChange={e => handleFormChange('partNumber', e.target.value)}
                  placeholder="例：PN-20240001"
                />
              </div>
              <div className="form-group">
                <label className="form-label">申請部門 <span className="required">*</span></label>
                <input
                  className="form-control"
                  value={form.requestingDepartment}
                  onChange={e => handleFormChange('requestingDepartment', e.target.value)}
                  placeholder="例：製造部"
                />
              </div>
            </div>
            <div className="form-group">
              <label className="form-label">背景說明 <span className="required">*</span></label>
              <textarea
                className="form-control"
                rows={4}
                value={form.background}
                onChange={e => handleFormChange('background', e.target.value)}
                placeholder="說明此次跨部門確認的背景與目的..."
              />
            </div>
            <div className="form-row">
              <div className="form-group">
                <label className="form-label">截止日 <span className="required">*</span></label>
                <input
                  type="date"
                  className="form-control"
                  value={form.dueDate}
                  onChange={e => handleFormChange('dueDate', e.target.value)}
                />
              </div>
              <div className="form-group">
                <label className="form-label">優先程度</label>
                <select
                  className="form-control"
                  value={form.priority}
                  onChange={e => handleFormChange('priority', e.target.value as CasePriority)}
                >
                  <option value="Normal">一般</option>
                  <option value="High">高</option>
                  <option value="Urgent">緊急</option>
                </select>
              </div>
            </div>
            <div className="form-row">
              <div className="form-group">
                <label className="form-label">發起人 <span className="required">*</span></label>
                <input
                  className="form-control"
                  value={form.initiatorName}
                  onChange={e => handleFormChange('initiatorName', e.target.value)}
                />
              </div>
              <div className="form-group">
                <label className="form-label">專案代碼（選填）</label>
                <input
                  className="form-control"
                  value={form.projectCode}
                  onChange={e => handleFormChange('projectCode', e.target.value)}
                  placeholder="例：PRJ-2024-001"
                />
              </div>
            </div>
          </div>
          <div className="card-footer" style={{ display: 'flex', justifyContent: 'space-between' }}>
            <button className="btn btn-secondary" onClick={() => setStep(1)}>上一步</button>
            <button
              className="btn btn-primary"
              disabled={!form.partNumber || !form.requestingDepartment || !form.background || !form.dueDate}
              onClick={() => setStep(3)}
            >
              下一步
            </button>
          </div>
        </div>
      )}

      {/* Step 3: 確認並發起 */}
      {step === 3 && selectedTemplate && (
        <div className="card">
          <div className="card-header">
            <span className="card-title">確認並發起</span>
          </div>
          <div className="card-body">
            {submitError && (
              <div className="callout callout-danger mb-16">
                <span className="callout-icon">!</span>{submitError}
              </div>
            )}
            <div className="grid-2" style={{ marginBottom: 20 }}>
              <div>
                <div className="output-section">
                  <div className="output-key">使用範本</div>
                  <div className="output-val">{selectedTemplate.name}</div>
                </div>
                <div className="output-section">
                  <div className="output-key">料號</div>
                  <div className="output-val">{form.partNumber}</div>
                </div>
                <div className="output-section">
                  <div className="output-key">申請部門</div>
                  <div className="output-val">{form.requestingDepartment}</div>
                </div>
                <div className="output-section">
                  <div className="output-key">發起人</div>
                  <div className="output-val">{form.initiatorName}</div>
                </div>
              </div>
              <div>
                <div className="output-section">
                  <div className="output-key">截止日</div>
                  <div className="output-val">{new Date(form.dueDate).toLocaleDateString('zh-TW')}</div>
                </div>
                <div className="output-section">
                  <div className="output-key">優先程度</div>
                  <div className="output-val">{{ Normal: '一般', High: '高', Urgent: '緊急' }[form.priority]}</div>
                </div>
                {form.projectCode && (
                  <div className="output-section">
                    <div className="output-key">專案代碼</div>
                    <div className="output-val">{form.projectCode}</div>
                  </div>
                )}
                <div className="output-section">
                  <div className="output-key">背景說明</div>
                  <div className="output-val" style={{ whiteSpace: 'pre-wrap' }}>{form.background}</div>
                </div>
              </div>
            </div>

            <div className="section-title">範本議題清單</div>
            {selectedTemplate.currentVersion?.topics.map(t => (
              <div key={t.id} className="topic-item">
                <div className="topic-header">
                  <div>
                    <div className="topic-name">{t.name}</div>
                    <div className="topic-meta">{t.code} · {t.ownerDepartmentHint}{t.isRequired ? ' · 必填' : ''}</div>
                  </div>
                </div>
                {t.description && <div className="topic-detail">{t.description}</div>}
              </div>
            ))}
          </div>
          <div className="card-footer" style={{ display: 'flex', justifyContent: 'space-between' }}>
            <button className="btn btn-secondary" onClick={() => setStep(2)}>上一步</button>
            <button
              className="btn btn-primary"
              disabled={submitting}
              onClick={handleSubmit}
            >
              {submitting ? '建立中...' : '確認建立案件'}
            </button>
          </div>
        </div>
      )}
    </Layout>
  )
}
