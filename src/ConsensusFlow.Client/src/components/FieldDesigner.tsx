import { useState } from 'react';

export type FieldType = 'text' | 'textarea' | 'number' | 'date' | 'boolean' | 'select' | 'file' | 'user';

export interface FieldDefinition {
  key: string;
  label: string;
  type: FieldType;
  isRequired: boolean;
  placeholder?: string;
  description?: string;
  options?: string;   // comma-separated, for 'select' type
  
  // Mapping support
  isMapped?: boolean; // If true, this field exists in the parent template
  access?: 'readonly' | 'editable'; // For mapped fields
}

const TYPE_OPTIONS: { value: FieldType; icon: string; label: string }[] = [
  { value: 'text',     icon: '𝐓',  label: '單行文字' },
  { value: 'textarea', icon: '¶',  label: '多行文字' },
  { value: 'number',   icon: '#',  label: '數字'     },
  { value: 'date',     icon: '📅', label: '日期'     },
  { value: 'boolean',  icon: '☑',  label: '是/否'    },
  { value: 'select',   icon: '▽',  label: '下拉選單' },
  { value: 'file',     icon: '📎', label: '附件上傳' },
  { value: 'user',     icon: '👤', label: '人員選擇' },
];

const BLANK_FIELD = (): FieldDefinition => ({
  key: `field_${Date.now()}`,
  label: '',
  type: 'text',
  isRequired: false,
  placeholder: '',
  description: '',
  options: '',
});

interface FieldDesignerProps {
  fields: FieldDefinition[];
  onChange: (fields: FieldDefinition[]) => void;
}

export default function FieldDesigner({ fields, onChange }: FieldDesignerProps) {
  const [expandedKey, setExpandedKey] = useState<string | null>(null);

  const addField = () => {
    const f = BLANK_FIELD();
    onChange([...fields, f]);
    setExpandedKey(f.key);
  };

  const removeField = (key: string) => {
    onChange(fields.filter((f) => f.key !== key));
    if (expandedKey === key) setExpandedKey(null);
  };

  const updateField = (key: string, patch: Partial<FieldDefinition>) => {
    onChange(fields.map((f) => (f.key === key ? { ...f, ...patch } : f)));
  };

  const toggleRequired = (key: string) => {
    onChange(fields.map((f) => (f.key === key ? { ...f, isRequired: !f.isRequired } : f)));
  };

  const moveField = (key: string, dir: -1 | 1) => {
    const idx = fields.findIndex((f) => f.key === key);
    if (idx + dir < 0 || idx + dir >= fields.length) return;
    const next = [...fields];
    [next[idx], next[idx + dir]] = [next[idx + dir], next[idx]];
    onChange(next);
  };

  return (
    <div className="field-designer">
      <div className="fd-header">
        <span className="fd-count">
          {fields.length} 欄位 · <span className="fd-req-count">{fields.filter((f) => f.isRequired).length} 必填 (*)</span>
        </span>
        <button className="fd-add-btn" onClick={addField}>+ 新增欄位</button>
      </div>

      {fields.length === 0 && (
        <div className="fd-empty">尚未定義任何欄位，點擊「新增欄位」開始設計。</div>
      )}

      <div className="fd-list">
        {fields.map((field, idx) => {
          const typeInfo = TYPE_OPTIONS.find((t) => t.value === field.type);
          const isExpanded = expandedKey === field.key;

          return (
            <div key={field.key} className={`fd-item ${isExpanded ? 'expanded' : ''} ${field.isRequired ? 'required' : ''}`}>
              {/* ── Collapsed Row ── */}
              <div className="fd-row" onClick={() => setExpandedKey(isExpanded ? null : field.key)}>
                <span className="fd-type-icon" title={typeInfo?.label}>{typeInfo?.icon}</span>
                <span className="fd-label-text">{field.label || <em className="fd-unnamed">未命名欄位</em>}</span>
                {field.isRequired && <span className="fd-req-badge">*必填</span>}
                <div className="fd-row-actions" onClick={(e) => e.stopPropagation()}>
                  <button className="fd-icon-btn" onClick={() => moveField(field.key, -1)} disabled={idx === 0} title="上移">↑</button>
                  <button className="fd-icon-btn" onClick={() => moveField(field.key, 1)} disabled={idx === fields.length - 1} title="下移">↓</button>
                  <button className="fd-icon-btn fd-icon-btn--del" onClick={() => removeField(field.key)} title="刪除">✕</button>
                </div>
                <span className="fd-chevron">{isExpanded ? '▲' : '▼'}</span>
              </div>

              {/* ── Expanded Detail ── */}
              {isExpanded && (
                <div className="fd-detail">
                  <div className="fd-detail-row">
                    <div className="fd-detail-group">
                      <label>欄位名稱 (Label)</label>
                      <input
                        value={field.label}
                        onChange={(e) => updateField(field.key, { label: e.target.value, key: e.target.value.toLowerCase().replace(/\s+/g, '_') || field.key })}
                        placeholder="例如: 審核意見"
                      />
                    </div>
                    <div className="fd-detail-group fd-detail-group--type">
                      <label>欄位類型</label>
                      <select value={field.type} onChange={(e) => updateField(field.key, { type: e.target.value as FieldType })}>
                        {TYPE_OPTIONS.map((t) => (
                          <option key={t.value} value={t.value}>{t.icon} {t.label}</option>
                        ))}
                      </select>
                    </div>
                  </div>

                  {field.type === 'select' && (
                    <div className="fd-detail-group">
                      <label>選項值 (逗號分隔)</label>
                      <input
                        value={field.options || ''}
                        onChange={(e) => updateField(field.key, { options: e.target.value })}
                        placeholder="例如: 通過, 退件, 暫緩"
                      />
                    </div>
                  )}

                  <div className="fd-detail-group">
                    <label>提示文字 (Placeholder)</label>
                    <input
                      value={field.placeholder || ''}
                      onChange={(e) => updateField(field.key, { placeholder: e.target.value })}
                      placeholder="選填"
                    />
                  </div>

                  <div className="fd-detail-group">
                    <label>欄位說明 (Description)</label>
                    <input
                      value={field.description || ''}
                      onChange={(e) => updateField(field.key, { description: e.target.value })}
                      placeholder="填寫說明或備注"
                    />
                  </div>

                  <div className="fd-req-toggle" onClick={() => toggleRequired(field.key)}>
                    <div className={`fd-toggle ${field.isRequired ? 'on' : 'off'}`}>
                      <div className="fd-toggle-thumb" />
                    </div>
                    <div>
                      <span className="fd-req-label">必填欄位 (*)</span>
                      <p className="fd-req-desc">
                        {field.isRequired
                          ? '✅ 此欄位必須填寫，才能通過此關卡進入下一站'
                          : '此欄位為選填，不影響流程推進'}
                      </p>
                    </div>
                  </div>
                </div>
              )}
            </div>
          );
        })}
      </div>
    </div>
  );
}
