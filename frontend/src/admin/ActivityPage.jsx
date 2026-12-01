import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { adminApi } from '../api/client'
import { EmptyState, ErrorState, Loading } from '../components/Feedback'
import Pagination from '../components/Pagination'
import { formatDateTime } from '../utils/format'

export default function ActivityPage() {
  const [page, setPage] = useState(1)
  const [data, setData] = useState(null)
  const [error, setError] = useState(null)

  const load = () => {
    setError(null)
    adminApi.activity({ page, pageSize: 30 }).then(setData).catch((e) => setError(e.message))
  }
  useEffect(load, [page])

  return (
    <div>
      <div className="admin-head"><h1>Activity log</h1></div>
      {error ? <ErrorState message={error} onRetry={load} /> : !data ? <Loading /> : data.items.length === 0 ? (
        <EmptyState title="No activity yet" />
      ) : (
        <>
          <table className="admin-table">
            <thead><tr><th>When</th><th>Who</th><th>Action</th><th>Details</th></tr></thead>
            <tbody>
              {data.items.map((a) => (
                <tr key={a.id}>
                  <td data-label="When">{formatDateTime(a.createdAt)}</td>
                  <td data-label="Who">{a.adminUserName || 'System'}</td>
                  <td data-label="Action">{a.action} <span className="small muted">{a.entityType}</span></td>
                  <td data-label="Details">
                    {a.entityType === 'VehicleListing' && a.entityId && a.action !== 'Deleted'
                      ? <Link to={`/admin/vehicles/${a.entityId}`}>{a.details || `#${a.entityId}`}</Link>
                      : a.details}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
          <Pagination page={data.page} totalPages={data.totalPages} onChange={setPage} />
        </>
      )}
    </div>
  )
}
