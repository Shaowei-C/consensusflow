import { type ReactNode } from 'react'
import { Link, useLocation, useParams } from 'react-router-dom'

interface LayoutProps {
  children: ReactNode
  title?: string
  breadcrumb?: ReactNode
  actions?: ReactNode
}

export default function Layout({ children, title, breadcrumb, actions }: LayoutProps) {
  const location = useLocation()
  const { id } = useParams<{ id?: string }>()
  const path = location.pathname

  // 判斷案件相關子頁是否 active
  const isCaseActive = (suffix: string) => {
    if (!id) return false
    if (suffix === '') return path === `/cases/${id}`
    return path === `/cases/${id}${suffix}`
  }

  return (
    <div className="app">
      <aside className="sidebar">
        <div className="sidebar-logo">
          <div className="brand">⚡ ConsensusFlow</div>
          <div className="tagline">跨部門協作確認平台</div>
        </div>

        <div className="sidebar-section">主要功能</div>
        <Link to="/" className={`nav-item${path === '/' ? ' active' : ''}`}>
          <span className="icon">▦</span> 儀表板
        </Link>
        <Link to="/cases" className={`nav-item${path === '/cases' ? ' active' : ''}`}>
          <span className="icon">☰</span> 案件列表
        </Link>
        <Link to="/cases/new" className={`nav-item${path === '/cases/new' ? ' active' : ''}`}>
          <span className="icon">＋</span> 建立案件
        </Link>

        <div className="sidebar-section">案件作業</div>
        <Link
          to={id ? `/cases/${id}` : '/cases'}
          className={`nav-item${isCaseActive('') ? ' active' : ''}`}
        >
          <span className="icon">◉</span> 案件詳情
        </Link>
        <Link
          to={id ? `/cases/${id}/topics` : '/cases'}
          className={`nav-item${isCaseActive('/topics') ? ' active' : ''}`}
        >
          <span className="icon">◈</span> 議題追蹤
        </Link>
        <Link
          to={id ? `/cases/${id}/messages` : '/cases'}
          className={`nav-item${isCaseActive('/messages') ? ' active' : ''}`}
        >
          <span className="icon">◌</span> 訊息時間軸
        </Link>
        <Link
          to={id ? `/cases/${id}/ai` : '/cases'}
          className={`nav-item${isCaseActive('/ai') ? ' active' : ''}`}
        >
          <span className="icon">✦</span> AI 待辦檢核
        </Link>
        <Link
          to={id ? `/cases/${id}/finalize` : '/cases'}
          className={`nav-item${isCaseActive('/finalize') ? ' active' : ''}`}
        >
          <span className="icon">✓</span> 最終輸出／結案
        </Link>

        <div className="sidebar-section">設定</div>
        <Link to="/templates" className={`nav-item${path === '/templates' ? ' active' : ''}`}>
          <span className="icon">⊞</span> 表單範本管理
        </Link>
        <Link to="/integrations" className={`nav-item${path === '/integrations' ? ' active' : ''}`}>
          <span className="icon">⊙</span> 群組整合狀態
        </Link>

        <div className="sidebar-footer">
          <div className="avatar-sm">王</div>
          <div>
            <div className="user-name">王志明</div>
            <div className="user-info">PM／發起人</div>
          </div>
        </div>
      </aside>

      <div className="main">
        <div className="topbar">
          {breadcrumb
            ? <div className="breadcrumb">{breadcrumb}</div>
            : <div className="topbar-title">{title ?? 'ConsensusFlow'}</div>
          }
          {actions && <div className="topbar-actions">{actions}</div>}
        </div>
        <div className="content">
          {children}
        </div>
      </div>
    </div>
  )
}
