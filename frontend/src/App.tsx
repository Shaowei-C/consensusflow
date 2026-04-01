import { Routes, Route } from 'react-router-dom'
import Dashboard from './pages/Dashboard'
import CaseList from './pages/CaseList'
import CaseCreate from './pages/CaseCreate'
import CaseDetail from './pages/CaseDetail'
import TopicTracking from './pages/TopicTracking'
import MessageTimeline from './pages/MessageTimeline'
import AiCheck from './pages/AiCheck'
import FinalOutput from './pages/FinalOutput'
import Templates from './pages/Templates'
import GroupStatus from './pages/GroupStatus'

export default function App() {
  return (
    <Routes>
      <Route path="/" element={<Dashboard />} />
      <Route path="/cases" element={<CaseList />} />
      <Route path="/cases/new" element={<CaseCreate />} />
      <Route path="/cases/:id" element={<CaseDetail />} />
      <Route path="/cases/:id/topics" element={<TopicTracking />} />
      <Route path="/cases/:id/messages" element={<MessageTimeline />} />
      <Route path="/cases/:id/ai" element={<AiCheck />} />
      <Route path="/cases/:id/finalize" element={<FinalOutput />} />
      <Route path="/templates" element={<Templates />} />
      <Route path="/integrations" element={<GroupStatus />} />
    </Routes>
  )
}
