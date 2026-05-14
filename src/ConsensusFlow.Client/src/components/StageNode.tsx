import { Handle, Position } from '@xyflow/react';

// ─── Human Stage Node (Blue) ────────────────────────────────────────────
export const StageNode = ({ data, selected }: any) => (
  <div className={`stage-node stage-node--human ${selected ? 'selected' : ''}`}>
    <Handle type="target" position={Position.Top} className="handle" id="top" />
    <Handle type="target" position={Position.Left} className="handle" id="left" />
    <div className="node-header node-header--human">
      <span className="node-icon">👤</span>
      <span className="stage-id">{data.stageId}</span>
    </div>
    <div className="node-body">
      <h3 className="stage-title">{data.title || '未命名關卡'}</h3>
      {data.ownerHint && <div className="owner-hint">{data.ownerHint}</div>}
      {data.fieldsToCollect && data.fieldsToCollect.length > 0 && (
        <div className="field-summary">
          <span className="field-total">📋 {data.fieldsToCollect.length} 欄位</span>
          {data.fieldsToCollect.filter((f: any) => f.isRequired).length > 0 && (
            <span className="field-required-count">
              ✱ {data.fieldsToCollect.filter((f: any) => f.isRequired).length} 必填
            </span>
          )}
        </div>
      )}
      <div className="node-badges">
        <span className={`badge badge--${data.consensusType === 'unanimous' ? 'red' : data.consensusType === 'any' ? 'green' : 'blue'}`}>
          {data.consensusType === 'unanimous' ? '全體同意' : data.consensusType === 'any' ? '任一即可' : '多數決'}
        </span>
        {data.parallel && <span className="badge badge--purple">平行</span>}
      </div>
    </div>
    <Handle type="source" position={Position.Bottom} className="handle" id="bottom" />
    <Handle type="source" position={Position.Right} className="handle" id="right" />
  </div>
);

// ─── Auto Stage Node (Yellow) ────────────────────────────────────────────
export const AutoNode = ({ data, selected }: any) => (
  <div className={`stage-node stage-node--auto ${selected ? 'selected' : ''}`}>
    <Handle type="target" position={Position.Top} className="handle" id="top" />
    <Handle type="target" position={Position.Left} className="handle" id="left" />
    <div className="node-header node-header--auto">
      <span className="node-icon">⚙️</span>
      <span className="stage-id">AUTO</span>
    </div>
    <div className="node-body">
      <h3 className="stage-title">{data.title || '自動處理'}</h3>
      {data.ownerHint && <div className="owner-hint">{data.ownerHint}</div>}
      {data.script && <div className="script-hint">📜 {data.script}</div>}
    </div>
    <Handle type="source" position={Position.Bottom} className="handle" id="bottom" />
    <Handle type="source" position={Position.Right} className="handle" id="right" />
  </div>
);

// ─── Start Node ──────────────────────────────────────────────────────────
export const StartNode = ({ data, selected }: any) => (
  <div className={`stage-node stage-node--start ${selected ? 'selected' : ''}`}>
    <div className="node-start-circle">
      <span>▶</span>
    </div>
    <div className="node-start-label">{data.title || '開始'}</div>
    <Handle type="source" position={Position.Bottom} className="handle" id="bottom" />
    <Handle type="source" position={Position.Right} className="handle" id="right" />
  </div>
);

// ─── End Node ────────────────────────────────────────────────────────────
export const EndNode = ({ data, selected }: any) => (
  <div className={`stage-node stage-node--end ${selected ? 'selected' : ''}`}>
    <Handle type="target" position={Position.Top} className="handle" id="top" />
    <Handle type="target" position={Position.Left} className="handle" id="left" />
    <div className="node-end-circle">
      <span>⏹</span>
    </div>
    <div className="node-end-label">{data.title || 'END'}</div>
  </div>
);

export default StageNode;
