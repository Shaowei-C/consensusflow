import React, { useCallback, useEffect } from 'react';
import {
  ReactFlow,
  MiniMap,
  Controls,
  Background,
  useNodesState,
  useEdgesState,
  addEdge,
  useOnSelectionChange,
  BackgroundVariant,
  Panel,
  EdgeLabelRenderer,
  BaseEdge,
  getBezierPath,
  type Connection,
  type Node,
  type Edge,
} from '@xyflow/react';
import '@xyflow/react/dist/style.css';
import { StageNode, AutoNode, StartNode, EndNode } from './StageNode';
import PropertiesPanel from './PropertiesPanel';

// ─── Custom Labelled Edge ────────────────────────────────────────────────────
function LabelledEdge({
  id, sourceX, sourceY, targetX, targetY, sourcePosition, targetPosition, label, markerEnd, style, selected,
}: any) {
  const [edgePath, labelX, labelY] = getBezierPath({ sourceX, sourceY, sourcePosition, targetX, targetY, targetPosition });
  return (
    <>
      <BaseEdge id={id} path={edgePath} markerEnd={markerEnd} style={{
        ...style,
        stroke: selected ? '#f59e0b' : '#64748b',
        strokeWidth: selected ? 2 : 1.5,
      }} />
      {label && (
        <EdgeLabelRenderer>
          <div
            className="edge-label"
            style={{ transform: `translate(-50%, -50%) translate(${labelX}px,${labelY}px)` }}
          >
            {label}
          </div>
        </EdgeLabelRenderer>
      )}
    </>
  );
}

const nodeTypes = {
  formStage: StageNode,
  autoNode: AutoNode,
  startNode: StartNode,
  endNode: EndNode,
};

const edgeTypes = {
  labelled: LabelledEdge,
};

const initialNodes: Node[] = [
  {
    id: 'start',
    type: 'startNode',
    position: { x: 300, y: 20 },
    data: { title: '填寫申請單' },
  },
  {
    id: 'owner',
    type: 'formStage',
    position: { x: 270, y: 160 },
    data: {
      stageId: 'S1',
      title: 'Owner稽核',
      ownerHint: 'Owner / LE',
      completionCriteria: 'Owner 已確認並通過審核',
      fieldsToCollect: [
        { key: 'owner_comment', label: '審核意見', type: 'text', isRequired: true },
      ],
      consensusType: 'unanimous',
      parallel: false,
    },
  },
  {
    id: 'auto1',
    type: 'autoNode',
    position: { x: 270, y: 330 },
    data: { title: '自動送簽', ownerHint: 'System', script: '自動將表單送至下一關卡' },
  },
  {
    id: 'approve',
    type: 'formStage',
    position: { x: 270, y: 470 },
    data: {
      stageId: 'S2',
      title: 'Final Approve',
      ownerHint: '主管',
      completionCriteria: '主管最終核准',
      fieldsToCollect: [
        { key: 'approve_sign', label: '簽核結果', type: 'text', isRequired: true },
      ],
      consensusType: 'unanimous',
      parallel: false,
    },
  },
  {
    id: 'end',
    type: 'endNode',
    position: { x: 310, y: 640 },
    data: { title: 'END' },
  },
];

const mkEdge = (id: string, source: string, target: string, label = '') => ({
  id, source, target, type: 'labelled', label, animated: false,
  markerEnd: { type: 'arrowclosed' as const, color: '#64748b' },
});

const initialEdges: Edge[] = [
  mkEdge('e-start-owner', 'start', 'owner', '填寫完成'),
  mkEdge('e-owner-auto1', 'owner', 'auto1', '通過Owner稽核'),
  mkEdge('e-auto1-approve', 'auto1', 'approve', ''),
  mkEdge('e-approve-end', 'approve', 'end', '通過 Approve'),
];

let nodeCounter = 10;

export default function FlowEditor() {
  const [nodes, setNodes, onNodesChange] = useNodesState(initialNodes);
  const [edges, setEdges, onEdgesChange] = useEdgesState(initialEdges);
  const [selectedNode, setSelectedNode] = React.useState<Node | null>(null);
  const [selectedEdge, setSelectedEdge] = React.useState<Edge | null>(null);
  const [templateFields, setTemplateFields] = React.useState<any[]>([]);

  // ── Context Detection ──────────────────────────────────────────────
  const searchParams = new URLSearchParams(window.location.search);
  const templateId = searchParams.get('templateId') || '00000000-0000-0000-0000-000000000001';
  const versionId = searchParams.get('versionId') || '00000000-0000-0000-0000-000000000002';
  const apiBaseUrl = searchParams.get('apiBaseUrl') || `${window.location.protocol}//${window.location.hostname}:5123`;

  // ── Load flow and fields from API ──────────────────────────────────
  useEffect(() => {
    const loadData = async () => {
      try {
        const response = await fetch(`${apiBaseUrl}/api/templates/${templateId}/versions/${versionId}`);
        if (response.ok) {
          const version = await response.json();
          
          // Load Fields
          if (version && version.fields) {
            const mappedFields = version.fields.map((f: any) => ({
              key: f.key,
              label: f.label,
              type: f.fieldType === 0 ? 'text' : f.fieldType === 1 ? 'textarea' : f.fieldType === 2 ? 'date' : f.fieldType === 3 ? 'select' : 'text',
              isRequired: f.isRequired,
              options: f.options ? f.options.join(',') : ''
            }));
            setTemplateFields(mappedFields);
          }

          // Load Workflow
          if (version && version.workflowJson) {
            try {
              const flowData = JSON.parse(version.workflowJson);
              if (flowData.nodes) setNodes(flowData.nodes);
              if (flowData.edges) setEdges(flowData.edges);
              console.log('✅ 流程載入成功');
            } catch (e) {
              console.error('Parse workflow error:', e);
            }
          }
        }
      } catch (error) {
        console.error('Load data error:', error);
      }
    };
    
    loadData();
  }, [apiBaseUrl, templateId, versionId, setNodes, setEdges]);

  // ── Selection tracking ──────────────────────────────────────────────
  useOnSelectionChange({
    onChange: ({ nodes: selNodes }) => {
      setSelectedNode(selNodes.length === 1 ? selNodes[0] : null);
      if (selNodes.length > 0) setSelectedEdge(null);
    },
  });

  // ── Add various node types ──────────────────────────────────────────
  const addNode = useCallback((type: 'formStage' | 'autoNode' | 'startNode' | 'endNode') => {
    nodeCounter++;
    const id = `node_${nodeCounter}`;
    const defaults: Record<string, any> = {
      formStage: { stageId: `S${nodeCounter}`, title: '新審核關卡', ownerHint: '', completionCriteria: '', fieldsToCollect: [], consensusType: 'majority', parallel: false },
      autoNode: { title: '自動處理', ownerHint: 'System', script: '' },
      startNode: { title: '開始' },
      endNode: { title: 'END' },
    };
    const newNode: Node = {
      id,
      type,
      position: { x: 150 + Math.random() * 200, y: 150 + Math.random() * 200 },
      data: defaults[type],
    };
    setNodes((nds) => [...nds, newNode]);
  }, [setNodes]);

  // ── Update node data ────────────────────────────────────────────────
  const updateNodeData = useCallback((nodeId: string, newData: any) => {
    setNodes((nds) => nds.map((n) => n.id === nodeId ? { ...n, data: newData } : n));
    setSelectedNode((prev) => prev?.id === nodeId ? { ...prev, data: newData } : prev);
  }, [setNodes]);

  // ── Delete node ─────────────────────────────────────────────────────
  const deleteNode = useCallback((nodeId: string) => {
    setNodes((nds) => nds.filter((n) => n.id !== nodeId));
    setEdges((eds) => eds.filter((e) => e.source !== nodeId && e.target !== nodeId));
    setSelectedNode(null);
  }, [setNodes, setEdges]);

  // ── Edge label update ───────────────────────────────────────────────
  const updateEdgeLabel = useCallback((edgeId: string, label: string) => {
    setEdges((eds) => eds.map((e) => e.id === edgeId ? { ...e, label } : e));
    setSelectedEdge((prev) => prev?.id === edgeId ? { ...prev, label } : prev);
  }, [setEdges]);

  // ── Delete edge ─────────────────────────────────────────────────────
  const deleteEdge = useCallback((edgeId: string) => {
    setEdges((eds) => eds.filter((e) => e.id !== edgeId));
    setSelectedEdge(null);
  }, [setEdges]);

  // ── Connect nodes ───────────────────────────────────────────────────
  const onConnect = useCallback((params: Connection) => {
    setEdges((eds) => addEdge({
      ...params,
      type: 'labelled',
      label: '',
      animated: false,
      markerEnd: { type: 'arrowclosed' as const, color: '#64748b' },
    }, eds));
  }, [setEdges]);

  // ── Click edge to select it ─────────────────────────────────────────
  const onEdgeClick = useCallback((_: React.MouseEvent, edge: Edge) => {
    setSelectedEdge(edge);
    setSelectedNode(null);
  }, []);

  // ── Click canvas blank area → deselect edge ─────────────────────────
  const onPaneClick = useCallback(() => {
    setSelectedEdge(null);
  }, []);

  // ── Save flow to API ───────────────────────────────────────────────
  const saveFlow = useCallback(async () => {
    const flowData = { nodes, edges };
    const workflowJson = JSON.stringify(flowData);
    
    // Extract fields and topics from nodes
    const fieldsMap = new Map();
    const topics: any[] = [];
    
    nodes.forEach((node) => {
      if (node.type === 'formStage') {
        const data = node.data as any;
        // Collect fields
        if (data.fieldsToCollect && Array.isArray(data.fieldsToCollect)) {
          data.fieldsToCollect.forEach((f: any) => {
            if (!fieldsMap.has(f.key)) {
              fieldsMap.set(f.key, {
                key: f.key,
                label: f.label,
                fieldType: f.type === 'text' ? 0 : f.type === 'number' ? 4 : 0, // Simplified mapping
                isRequired: f.isRequired || false,
                sortOrder: fieldsMap.size + 1,
                options: Array.isArray(f.options) ? f.options.map((opt: any) => String(opt)) : []
              });
            }
          });
        }
        
        // Collect topics
        topics.push({
          code: data.stageId || node.id,
          name: data.title || '無標題關卡',
          description: data.title || '',
          ownerDepartmentHint: data.ownerHint || '',
          completionCriteria: data.completionCriteria || '',
          isRequired: true,
          sortOrder: topics.length + 1
        });
      } else if (node.type === 'autoNode') {
        const data = node.data as any;
        topics.push({
          code: node.id,
          name: data.title || '自動節點',
          description: data.script || '',
          ownerDepartmentHint: 'System',
          completionCriteria: '自動執行',
          isRequired: true,
          sortOrder: topics.length + 1
        });
      }
    });

    const fields = Array.from(fieldsMap.values());

    try {
      // If we are in topic context, we might save to a different endpoint in the future
      // For now, we update the template version's default workflow
      const response = await fetch(`${apiBaseUrl}/api/templates/${templateId}/versions/${versionId}`, {
        method: 'PUT',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          notes: 'Updated via Workflow Designer',
          outputDefinitionJson: '{}',
          workflowJson: workflowJson,
          subjectTemplate: '',
          subjectVariablesJson: '{}',
          fields: fields,
          topics: topics
        }),
      });

      if (response.ok) {
        alert('✅ 流程與表單範本儲存成功！');
      } else {
        const err = await response.json();
        alert(`❌ 儲存失敗: ${err.message || response.statusText}`);
      }
    } catch (error) {
      console.error('Save error:', error);
      alert('❌ 發生錯誤，請檢查 API 連線');
    }
  }, [apiBaseUrl, nodes, edges, templateId, versionId]);

  return (
    <div style={{ display: 'flex', width: '100%', height: 'calc(100vh - 68px)' }}>
      {/* ── Canvas ── */}
      <div style={{ flex: 1, position: 'relative' }}>
        <ReactFlow
          nodes={nodes}
          edges={edges}
          onNodesChange={onNodesChange}
          onEdgesChange={onEdgesChange}
          onConnect={onConnect}
          onEdgeClick={onEdgeClick}
          onPaneClick={onPaneClick}
          nodeTypes={nodeTypes}
          edgeTypes={edgeTypes}
          fitView
          deleteKeyCode={['Backspace', 'Delete']}
        >
          <Controls style={{
            backgroundColor: '#1e293b',
            boxShadow: '0 4px 15px rgba(0,0,0,0.3)',
            borderRadius: '8px',
            border: '1px solid rgba(255,255,255,0.1)',
          }} />
          <MiniMap
            nodeColor={(n) => {
              if (n.type === 'startNode') return '#22c55e';
              if (n.type === 'endNode') return '#ef4444';
              if (n.type === 'autoNode') return '#f59e0b';
              return '#3b82f6';
            }}
            maskColor="rgba(15,23,42,0.7)"
            style={{
              backgroundColor: '#1e293b',
              boxShadow: '0 4px 15px rgba(0,0,0,0.3)',
              borderRadius: '8px',
              border: '1px solid rgba(255,255,255,0.1)',
            }}
          />
          <Background variant={BackgroundVariant.Dots} gap={20} size={1} color="#334155" />

          {/* ── Toolbar Panel ── */}
          <Panel position="top-left">
            <div className="toolbar">
              <span className="toolbar-label">新增節點</span>
              <button className="toolbar-btn toolbar-btn--human" onClick={() => addNode('formStage')}>
                👤 人工審核
              </button>
              <button className="toolbar-btn toolbar-btn--auto" onClick={() => addNode('autoNode')}>
                ⚙️ 自動節點
              </button>
              <button className="toolbar-btn toolbar-btn--start" onClick={() => addNode('startNode')}>
                ▶ 開始
              </button>
              <button className="toolbar-btn toolbar-btn--end" onClick={() => addNode('endNode')}>
                ⏹ 結束
              </button>
              <div style={{ width: '1px', height: '24px', background: 'rgba(255,255,255,0.1)', margin: '0 8px' }} />
              <button className="toolbar-btn" style={{ backgroundColor: '#22c55e', color: 'white' }} onClick={saveFlow}>
                💾 儲存流程
              </button>
              <span className="toolbar-hint">拖曳節點底部的 ● 可建立連線</span>
            </div>
          </Panel>
        </ReactFlow>
      </div>

      {/* ── Properties Panel ── */}
      <div className="properties-sidebar">
        <PropertiesPanel
          selectedNode={selectedNode}
          selectedEdge={selectedEdge}
          onNodeDataChange={updateNodeData}
          onEdgeLabelChange={updateEdgeLabel}
          onDeleteNode={deleteNode}
          onDeleteEdge={deleteEdge}
          templateFields={templateFields}
        />
      </div>
    </div>
  );
}
