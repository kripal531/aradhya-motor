import { useEffect, useState } from 'react'
import { Link, Navigate, NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom'
import { Loading } from '../components/Feedback'
import { CloseIcon, MenuIcon } from '../components/Icons'
import { useAuth } from '../context/AuthContext'
import { usePageMeta } from '../utils/usePageMeta'

/** Client-side guard for UX only – every admin API endpoint is also protected on the server. */
export function ProtectedRoute({ children }) {
  const { user, checking } = useAuth()
  const location = useLocation()
  if (checking) return <Loading label="Checking sign-in…" />
  if (!user) return <Navigate to="/admin/login" replace state={{ from: location.pathname + location.search }} />
  return children
}

const NAV = [
  { to: '/admin', label: 'Dashboard', end: true },
  { to: '/admin/vehicles', label: 'Vehicles' },
  { to: '/admin/vehicles/new', label: '+ Add vehicle' },
  { to: '/admin/enquiries', label: 'Enquiries' },
  { to: '/admin/settings', label: 'Settings' },
  { to: '/admin/activity', label: 'Activity log' },
]

export default function AdminLayout() {
  const { user, logout } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const [open, setOpen] = useState(false)
  useEffect(() => {
    setOpen(false)
  }, [location.pathname])
  usePageMeta({ title: 'Admin', noindex: true })

  async function signOut() {
    await logout()
    navigate('/admin/login', { replace: true })
  }

  return (
    <div className="admin">
      <header className="admin-topbar">
        <button className="icon-btn admin-menu-btn" onClick={() => setOpen((o) => !o)} aria-label="Toggle admin menu" aria-expanded={open}>
          {open ? <CloseIcon /> : <MenuIcon />}
        </button>
        <Link to="/admin" className="admin-brand">Aradhya Motor <span>Admin</span></Link>
        <div className="admin-user">
          <Link to="/" target="_blank" className="small">View site ↗</Link>
          <span className="small muted hide-sm">{user?.userName}</span>
          <button className="btn btn-ghost btn-sm" onClick={signOut}>Sign out</button>
        </div>
      </header>
      <div className="admin-body">
        <nav className={`admin-nav ${open ? 'open' : ''}`} aria-label="Admin">
          {NAV.map((n) => (
            <NavLink key={n.to} to={n.to} end={n.end ?? n.to === '/admin/vehicles/new'}
              className={({ isActive }) => (isActive || (n.to === '/admin/vehicles' && /^\/admin\/vehicles\/\d+/.test(location.pathname)) ? 'active' : '')}>
              {n.label}
            </NavLink>
          ))}
        </nav>
        <main className="admin-main" id="main">
          <Outlet />
        </main>
      </div>
    </div>
  )
}
