import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { adminApi } from '../api/client'
import { ErrorState, Loading } from '../components/Feedback'
import StatusBadge from '../components/StatusBadge'
import { formatDateTime, formatPrice } from '../utils/format'

export default function DashboardPage() {
  const [data, setData] = useState(null)
  const [error, setError] = useState(null)

  const load = () => {
    setError(null)
    adminApi.dashboard().then(setData).catch((e) => setError(e.message))
  }
  useEffect(load, [])

  if (error) return <ErrorState message={error} onRetry={load} />
  if (!data) return <Loading />

  const c = data.counts
  const cards = [
    { label: 'Total listings', value: c.total, to: '/admin/vehicles' },
    { label: 'Available', value: c.available, to: '/admin/vehicles?status=Available', cls: 'available' },
    { label: 'Reserved', value: c.reserved, to: '/admin/vehicles?status=Reserved', cls: 'reserved' },
    { label: 'Sold', value: c.sold, to: '/admin/vehicles?status=Sold', cls: 'sold' },
    { label: 'Draft', value: c.draft, to: '/admin/vehicles?status=Draft', cls: 'draft' },
    { label: 'Unread enquiries', value: c.unreadEnquiries, to: '/admin/enquiries?unread=true', cls: 'enquiries' },
  ]

  return (
    <div>
      <div className="admin-head">
        <h1>Dashboard</h1>
        <Link to="/admin/vehicles/new" className="btn btn-primary">+ Add vehicle</Link>
      </div>

      <div className="stat-grid">
        {cards.map((s) => (
          <Link key={s.label} to={s.to} className={`stat-card ${s.cls || ''}`}>
            <span className="stat-value">{s.value}</span>
            <span className="stat-label">{s.label}</span>
          </Link>
        ))}
      </div>
      {c.archived > 0 && <p className="small muted">{c.archived} archived listing(s) not counted above. <Link to="/admin/vehicles?scope=archived">View archived</Link></p>}

      <div className="admin-two-col">
        <section className="card">
          <div className="card-head">
            <h2 className="h3">Recently updated</h2>
            <Link to="/admin/vehicles" className="small">All vehicles →</Link>
          </div>
          {data.recentListings.length === 0 ? (
            <p className="muted">No listings yet. <Link to="/admin/vehicles/new">Add your first vehicle</Link>.</p>
          ) : (
            <ul className="mini-list">
              {data.recentListings.map((v) => (
                <li key={v.id}>
                  <Link to={`/admin/vehicles/${v.id}`} className="mini-list-link">
                    {v.coverImageUrl ? <img src={v.coverImageUrl} alt="" /> : <span className="mini-thumb-empty" />}
                    <span className="mini-list-main">
                      <strong>{v.title}</strong>
                      <span className="small muted">{v.listingCode} · {formatPrice(v.price)}</span>
                    </span>
                    <StatusBadge status={v.status} archived={v.isArchived} />
                  </Link>
                </li>
              ))}
            </ul>
          )}
        </section>

        <section className="card">
          <div className="card-head">
            <h2 className="h3">Recent activity</h2>
            <Link to="/admin/activity" className="small">Full log →</Link>
          </div>
          {data.recentActivity.length === 0 ? (
            <p className="muted">No activity yet.</p>
          ) : (
            <ul className="activity-list">
              {data.recentActivity.map((a) => (
                <li key={a.id}>
                  <span className="small muted">{formatDateTime(a.createdAt)}</span>
                  <span><strong>{a.adminUserName || 'System'}</strong> · {a.action} {a.details && <>– {a.details}</>}</span>
                </li>
              ))}
            </ul>
          )}
        </section>
      </div>
    </div>
  )
}
