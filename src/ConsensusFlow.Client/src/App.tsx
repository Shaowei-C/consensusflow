import { ReactFlowProvider } from '@xyflow/react';
import FlowEditor from './components/FlowEditor';
import './index.css';

function App() {
  return (
    <div className="app-container">
      <header className="app-header">
        <div className="header-content">
          <h1>ConsensusFlow <span className="badge">Beta</span></h1>
          <p>Generic Form Engine &amp; Flow Builder</p>
        </div>

      </header>
      
      <main className="app-main">
        <ReactFlowProvider>
          <FlowEditor />
        </ReactFlowProvider>
      </main>
    </div>
  );
}

export default App;
