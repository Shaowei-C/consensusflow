import React, { useState } from 'react';
import { type Node, type Edge } from '@xyflow/react';
import { type FieldDefinition } from './FieldDesigner';

interface PropertiesPanelProps {
  selectedNode: Node | null;
  selectedEdge: Edge | null;
  onNodeDataChange: (nodeId: string, newData: any) => void;
  onEdgeLabelChange: (edgeId: string, label: string) => void;
  onDeleteNode: (nodeId: string) => void;
  onDeleteEdge: (edgeId: string) => void;
  templateFields?: FieldDefinition[]; // Fields available in the parent template
}

// ─── COF Stage Preset Templates (based on the COF form) ─────────────────────
const STAGE_PRESETS: { label: string; icon: string; data: Partial<any> }[] = [
  {
    label: '申請內容',
    icon: '📋',
    data: {
      title: '申請內容',
      ownerHint: '申請人 (Requester)',
      completionCriteria: '所有必填欄位已完整填寫，料號與 ECN 類型確認無誤',
      consensusType: 'any',
      fieldsToCollect: [
        { key: 'applicant',       label: '申請人',         type: 'user',     isRequired: true,  placeholder: '請選擇申請人' },
        { key: 'apply_date',      label: '申請日期',       type: 'date',     isRequired: true,  placeholder: '' },
        { key: 'part_no',         label: '料號 (EHNO)',     type: 'text',     isRequired: true,  placeholder: '例如: BU2066CB' },
        { key: 'ecn_type',        label: 'ECN 類型',       type: 'select',   isRequired: true,  options: '工程變更,製程優化,客戶要求,品質改善,其他', placeholder: '' },
        { key: 'change_reason',   label: '變更原因說明',   type: 'textarea', isRequired: true,  placeholder: '請詳述變更原因與目的' },
        { key: 'change_scope',    label: '變更範圍',       type: 'textarea', isRequired: true,  placeholder: '請說明影響範圍' },
        { key: 'target_yield',    label: '目標良率',       type: 'text',     isRequired: false, placeholder: '例如: 95%' },
        { key: 'attached_doc',    label: '附件文件',       type: 'file',     isRequired: false, placeholder: '' },
      ] as FieldDefinition[],
    },
  },
  {
    label: 'RD 確認',
    icon: '🔬',
    data: {
      title: 'RD 確認',
      ownerHint: 'RD 工程師',
      completionCriteria: 'RD 確認 TapeOut 紀錄與版本資訊，並完成 RD 意見填寫',
      consensusType: 'unanimous',
      fieldsToCollect: [
        { key: 'rd_tapeout_ver',  label: 'TapeOut 版本',   type: 'text',     isRequired: true,  placeholder: '例如: v2.3' },
        { key: 'rd_layout_size',  label: '原始 Layout 尺寸', type: 'text',   isRequired: true,  placeholder: '例如: 3.2mm x 2.1mm' },
        { key: 'rd_die_size',     label: 'Die 尺寸',       type: 'text',     isRequired: false, placeholder: '' },
        { key: 'rd_comment',      label: 'RD 意見',        type: 'textarea', isRequired: true,  placeholder: '請填寫 RD 評估意見' },
        { key: 'rd_approve',      label: 'RD 確認結果',    type: 'select',   isRequired: true,  options: '同意,退件,需討論', placeholder: '' },
        { key: 'rd_sign_date',    label: 'RD 確認日期',    type: 'date',     isRequired: true,  placeholder: '' },
      ] as FieldDefinition[],
    },
  },
  {
    label: 'LE 稽核',
    icon: '📐',
    data: {
      title: 'LE 稽核',
      ownerHint: 'LE (Layout Engineer)',
      completionCriteria: 'LE 完成 Layout 確認並標註影響層次，所有必填欄位完成',
      consensusType: 'unanimous',
      fieldsToCollect: [
        { key: 'le_affected_layer', label: '影響層次',       type: 'text',     isRequired: true,  placeholder: '例如: Metal1, Via1' },
        { key: 'le_drc_pass',       label: 'DRC 通過',       type: 'boolean',  isRequired: true,  placeholder: '' },
        { key: 'le_lvs_pass',       label: 'LVS 通過',       type: 'boolean',  isRequired: true,  placeholder: '' },
        { key: 'le_comment',        label: 'LE 意見',        type: 'textarea', isRequired: true,  placeholder: '請填寫 LE 評估意見' },
        { key: 'le_approve',        label: 'LE 確認結果',    type: 'select',   isRequired: true,  options: '通過,退件,需修改', placeholder: '' },
        { key: 'le_sign_date',      label: 'LE 確認日期',    type: 'date',     isRequired: true,  placeholder: '' },
      ] as FieldDefinition[],
    },
  },
  {
    label: 'MCO 確認',
    icon: '🏭',
    data: {
      title: 'MCO 確認',
      ownerHint: 'MCO (Manufacturing Control)',
      completionCriteria: 'MCO 確認製造廠商與製程變更影響，填寫製程確認結果',
      consensusType: 'unanimous',
      fieldsToCollect: [
        { key: 'mco_vendor',       label: '製造廠商',        type: 'text',     isRequired: true,  placeholder: '例如: TSMC / UMC' },
        { key: 'mco_process',      label: '製程節點',        type: 'text',     isRequired: true,  placeholder: '例如: 0.18um' },
        { key: 'mco_impact',       label: '製程影響說明',    type: 'textarea', isRequired: true,  placeholder: '請說明對製程的影響' },
        { key: 'mco_approve',      label: 'MCO 確認結果',   type: 'select',   isRequired: true,  options: '同意,退件,需評估', placeholder: '' },
        { key: 'mco_sign_date',    label: 'MCO 確認日期',   type: 'date',     isRequired: true,  placeholder: '' },
      ] as FieldDefinition[],
    },
  },
  {
    label: 'EVO 確認',
    icon: '📊',
    data: {
      title: 'EVO 確認',
      ownerHint: 'EVO (Engineering Verification)',
      completionCriteria: 'EVO 完成工程驗證確認，附上驗證結果',
      consensusType: 'unanimous',
      fieldsToCollect: [
        { key: 'evo_verify_result', label: 'EVO 驗證結果',   type: 'select',   isRequired: true,  options: '通過,失敗,待驗證', placeholder: '' },
        { key: 'evo_comment',       label: 'EVO 意見',       type: 'textarea', isRequired: true,  placeholder: '請填寫驗證意見' },
        { key: 'evo_report',        label: 'EVO 報告附件',   type: 'file',     isRequired: false, placeholder: '' },
        { key: 'evo_sign_date',     label: 'EVO 確認日期',   type: 'date',     isRequired: true,  placeholder: '' },
      ] as FieldDefinition[],
    },
  },
  {
    label: 'LE-COF Final PDM 檢核',
    icon: '🔍',
    data: {
      title: 'LE-COF Final PDM 檢核',
      ownerHint: 'LE-COF / PDM',
      completionCriteria: 'PDM 最終確認所有欄位完整，資料一致性通過，方可結案',
      consensusType: 'unanimous',
      fieldsToCollect: [
        { key: 'pdm_bom_check',     label: 'BOM 確認',          type: 'boolean',  isRequired: true,  placeholder: '' },
        { key: 'pdm_spec_check',    label: 'Spec 一致性確認',   type: 'boolean',  isRequired: true,  placeholder: '' },
        { key: 'pdm_drawing_check', label: '圖面版本確認',       type: 'boolean',  isRequired: true,  placeholder: '' },
        { key: 'pdm_ver_num',       label: 'PDM 版本編號',       type: 'text',     isRequired: true,  placeholder: '例如: R3.2' },
        { key: 'pdm_release_date',  label: 'PDM Release 日期',  type: 'date',     isRequired: true,  placeholder: '' },
        { key: 'pdm_comment',       label: 'PDM 最終意見',       type: 'textarea', isRequired: false, placeholder: '選填' },
        { key: 'pdm_final_approve', label: '最終核准結果',       type: 'select',   isRequired: true,  options: '核准放行,退件修正,暫緩', placeholder: '' },
      ] as FieldDefinition[],
    },
  },
];

export default function PropertiesPanel({
  selectedNode,
  selectedEdge,
  onNodeDataChange,
  onEdgeLabelChange,
  onDeleteNode,
  onDeleteEdge,
  templateFields = [],
}: PropertiesPanelProps) {
  const [activeTab, setActiveTab] = useState<'basic' | 'fields' | 'mapping'>('basic');

  // ── Edge editing ──────────────────────────────────────────────────────
  if (selectedEdge) {
    return (
      <div className="properties-panel">
        <div className="panel-header">
          <span className="panel-icon">🔗</span>
          <h3>連線屬性</h3>
        </div>
        <div className="form-group">
          <label>條件文字 (Edge Label)</label>
          <input
            value={typeof selectedEdge.label === 'string' ? selectedEdge.label : ''}
            onChange={(e) => onEdgeLabelChange(selectedEdge.id, e.target.value)}
            placeholder="例如: COF需求單 (通過Owner稽核)"
          />
          <p className="hint">此文字會顯示在連線上，用來說明觸發條件。</p>
        </div>
        <button className="btn-danger" onClick={() => onDeleteEdge(selectedEdge.id)}>🗑 刪除此連線</button>
      </div>
    );
  }

  // ── No selection ──────────────────────────────────────────────────────
  if (!selectedNode) {
    return (
      <div className="properties-panel empty">
        <div className="empty-hint">
          <span className="empty-icon">✦</span>
          <p>點擊畫布中的節點或連線以編輯屬性</p>
        </div>
      </div>
    );
  }

  const data: Record<string, any> = selectedNode.data || {};
  const nodeType = selectedNode.type;

  const handleChange = (e: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement | HTMLSelectElement>) => {
    onNodeDataChange(selectedNode.id, { ...data, [e.target.name]: e.target.value });
  };

  const handleFieldsChange = (fields: FieldDefinition[]) => {
    onNodeDataChange(selectedNode.id, { ...data, fieldsToCollect: fields });
  };

  const applyPreset = (preset: typeof STAGE_PRESETS[0]) => {
    onNodeDataChange(selectedNode.id, { ...data, ...preset.data });
    setActiveTab('fields');
  };

  // ── Start / End nodes ─────────────────────────────────────────────────
  if (nodeType === 'startNode' || nodeType === 'endNode') {
    return (
      <div className="properties-panel">
        <div className="panel-header">
          <span className="panel-icon">{nodeType === 'startNode' ? '▶' : '⏹'}</span>
          <h3>{nodeType === 'startNode' ? '開始節點' : '結束節點'}</h3>
        </div>
        <div className="form-group">
          <label>顯示標籤</label>
          <input name="title" value={data.title || ''} onChange={handleChange} placeholder="開始 / END" />
        </div>
        <button className="btn-danger" onClick={() => onDeleteNode(selectedNode.id)}>🗑 刪除此節點</button>
      </div>
    );
  }

  // ── Auto node ──────────────────────────────────────────────────────────
  if (nodeType === 'autoNode') {
    return (
      <div className="properties-panel">
        <div className="panel-header">
          <span className="panel-icon">⚙️</span>
          <h3>自動節點屬性</h3>
        </div>
        <div className="form-group">
          <label>節點名稱</label>
          <input name="title" value={data.title || ''} onChange={handleChange} placeholder="例如: Auto Check" />
        </div>
        <div className="form-group">
          <label>執行說明 (Script / Logic)</label>
          <textarea name="script" value={data.script || ''} onChange={handleChange} rows={4}
            placeholder="例如: 自動檢查 RDSA 資料是否上傳完整" />
        </div>
        <div className="form-group">
          <label>觸發角色 / 系統</label>
          <input name="ownerHint" value={data.ownerHint || ''} onChange={handleChange} placeholder="例如: System / 後台服務" />
        </div>
        <button className="btn-danger" onClick={() => onDeleteNode(selectedNode.id)}>🗑 刪除此節點</button>
      </div>
    );
  }

  // ── Human Stage node (full field designer) ────────────────────────────
  const fields: FieldDefinition[] = Array.isArray(data.fieldsToCollect) ? data.fieldsToCollect : [];
  const requiredCount = fields.filter((f) => f.isRequired).length;

  return (
    <div className="properties-panel pp-human">
      {/* Header */}
      <div className="panel-header">
        <span className="panel-icon">👤</span>
        <div style={{ flex: 1 }}>
          <h3 style={{ margin: 0 }}>{data.title || '人工審核節點'}</h3>
          <div className="pp-field-summary">
            {fields.length} 欄位 · <span className="pp-req">{requiredCount} 必填</span>
          </div>
        </div>
      </div>

      {/* Preset Quick-Apply */}
      <div className="preset-section">
        <div className="preset-label">📑 套用 COF 表單範本</div>
        <div className="preset-grid">
          {STAGE_PRESETS.map((p) => (
            <button key={p.label} className="preset-btn" onClick={() => applyPreset(p)} title={p.label}>
              {p.icon}<span>{p.label}</span>
            </button>
          ))}
        </div>
      </div>

      {/* Tabs */}
      <div className="pp-tabs">
        <button className={`pp-tab ${activeTab === 'basic' ? 'active' : ''}`} onClick={() => setActiveTab('basic')}>
          ⚙ 基本設定
        </button>
        <button className={`pp-tab ${activeTab === 'fields' ? 'active' : ''}`} onClick={() => setActiveTab('fields')}>
          📋 自定義欄位 {requiredCount > 0 && <span className="pp-tab-badge">{requiredCount}*</span>}
        </button>
        <button className={`pp-tab ${activeTab === 'mapping' ? 'active' : ''}`} onClick={() => setActiveTab('mapping')}>
          🔗 範本欄位對應
        </button>
      </div>

      {/* ── Tab: Basic ── */}
      {activeTab === 'basic' && (
        <div className="pp-tab-content">
          <div className="form-group">
            <label>Stage ID</label>
            <input name="stageId" value={data.stageId || ''} onChange={handleChange} placeholder="例如: S1" />
          </div>
          <div className="form-group">
            <label>關卡標題</label>
            <input name="title" value={data.title || ''} onChange={handleChange} placeholder="例如: Owner稽核" />
          </div>
          <div className="form-group">
            <label>負責角色 (AI 判斷用)</label>
            <input name="ownerHint" value={data.ownerHint || ''} onChange={handleChange} placeholder="例如: LE/Owner" />
          </div>
          <div className="form-group">
            <label>過關條件說明 (AI 判斷準則)</label>
            <textarea name="completionCriteria" value={data.completionCriteria || ''} onChange={handleChange} rows={4}
              placeholder="說明此關卡的 AI 判斷標準，例如：所有必填欄位已填寫，且 LE 確認結果為通過" />
          </div>
          <div className="form-group">
            <label>過關人數要求</label>
            <select name="consensusType" value={data.consensusType || 'majority'} onChange={handleChange}>
              <option value="majority">多數決 (Majority)</option>
              <option value="unanimous">全體同意 (Unanimous)</option>
              <option value="any">任一人即可 (Any)</option>
            </select>
          </div>
          <div className="form-group form-group--checkbox">
            <label>
              <input type="checkbox" checked={!!data.parallel}
                onChange={(e) => onNodeDataChange(selectedNode.id, { ...data, parallel: e.target.checked })} />
              平行審核 (Parallel Review)
            </label>
          </div>
        </div>
      )}

      {/* ── Tab: Field Mapping ── */}
      {activeTab === 'mapping' && (
        <div className="pp-tab-content">
          <p className="fd-intro">
            從範本全域欄位中選取此關卡需要顯示或編輯的項目。
          </p>
          <div className="mapping-list">
            {templateFields.length === 0 && (
              <div className="fd-empty">此範本尚未定義全域欄位。</div>
            )}
            {templateFields.map((tf) => {
              const currentMapped = fields.find((f) => f.key === tf.key && f.isMapped);
              return (
                <div key={tf.key} className={`mapping-item ${currentMapped ? 'active' : ''}`}>
                  <div className="mapping-info">
                    <label className="mapping-checkbox">
                      <input
                        type="checkbox"
                        checked={!!currentMapped}
                        onChange={(e) => {
                          if (e.target.checked) {
                            handleFieldsChange([...fields, { ...tf, isMapped: true, access: 'readonly' }]);
                          } else {
                            handleFieldsChange(fields.filter((f) => f.key !== tf.key));
                          }
                        }}
                      />
                      <span className="tf-label">{tf.label}</span>
                      <span className="tf-key">({tf.key})</span>
                    </label>
                  </div>
                  {currentMapped && (
                    <div className="mapping-actions">
                      <select
                        value={currentMapped.access}
                        onChange={(e) => {
                          handleFieldsChange(fields.map((f) => f.key === tf.key ? { ...f, access: e.target.value as any } : f));
                        }}
                      >
                        <option value="readonly">👁 唯讀</option>
                        <option value="editable">✏ 編輯</option>
                      </select>
                      <label className="tf-req-check">
                        <input
                          type="checkbox"
                          checked={currentMapped.isRequired}
                          onChange={(e) => {
                            handleFieldsChange(fields.map((f) => f.key === tf.key ? { ...f, isRequired: e.target.checked } : f));
                          }}
                        />
                        必填
                      </label>
                    </div>
                  )}
                </div>
              );
            })}
          </div>
        </div>
      )}

      <div style={{ padding: '0 18px 18px' }}>
        <button className="btn-danger" onClick={() => onDeleteNode(selectedNode.id)}>🗑 刪除此節點</button>
      </div>
    </div>
  );
}
