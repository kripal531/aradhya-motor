import { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { adminApi } from '../api/client'
import { Alert, EmptyState, ErrorState, Loading } from '../components/Feedback'
import Pagination from '../components/Pagination'
import StatusBadge from '../components/StatusBadge'
import { formatDate, formatPrice, STATUSES, VEHICLE_TYPES, vehicleTypeLabel } from '../utils/format'
import StatusControls from './StatusControls'

const SCOPES = [
  { value: 'active', label: 'Active' },
  { value: 'archived', label: 'Archived' },
  { value: 'all', label: 'All' },
]

export default function VehicleManagementPage() {
  const [params, setParams] = useSearchParams()
  const [data, setData] = useState(null)
  const [error, setError] = useState(null)
  const [flash, setFlash] = useState({ type: null, text: '' })
  const [reload, setReload] = useState(0)
  const [q, setQ] = useState(params.get('q') ?? '')
  const scope = params.get('scope') ?? 'active'

  useEffect(() => {
    const ctrl = new AbortController()
    setError(null)
    adminApi
      .vehicles({ pageSize: 20, ...Object.fromEntries(params.entries()) }, ctrl.signal)
      .then(setData)
      .catch((e) => e.name !== 'AbortError' && setError(e.message))
    return () => ctrl.abort()
  }, [params, reload])

  function update(next) {
    const p = new URLSearchParams(params)
    Object.entries(next).forEach(([k, v]) => (v ? p.set(k, v) : p.delete(k)))
    if (!('page' in next)) p.delete('page')
    setParams(p)
  }

  const onDone = (_, msg) => {
    setFlash({ type: 'success', text: msg })
    setReload((r) => r + 1)
  }
  const onError = (msg) => setFlash({ type: 'error', text: msg })

  return (
    <div>
      <div className="admin-head">
        <h1>Vehicles</h1>
        <Link to="/admin/vehicles/new" className="btn btn-primary">+ Add vehicle</Link>
      </div>
      <Alert type={flash.type || 'info'} onClose={() => setFlash({ type: null, text: '' })}>{flash.text}</Alert>

      <div className="tabs" role="tablist">
        {SCOPES.map((s) => (
          <button key={s.value} role="tab" aria-selected={scope === s.value} className={`tab ${scope === s.value ? 'active' : ''}`} onClick={() => update({ scope: s.value === 'active' ? '' : s.value })}>
            {s.label}
          </button>
        ))}
      </div>

      <form className="admin-filters" onSubmit={(e) => { e.preventDefault(); update({ q: q.trim() }) }}>
        <input aria-label="Search title, ref, make or model" placeholder="Search title, ref, make, model" value={q} onChange={(e) => setQ(e.target.value)} maxLength={100} />
        <select aria-label="Status" value={params.get('status') ?? ''} onChange={(e) => update({ status: e.target.value })}>
          <option value="">All statuses</option>
          {STATUSES.map((s) => <option key={s}>{s}</option>)}
        </select>
        <select aria-label="Vehicle type" value={params.get('vehicleType') ?? ''} onChange={(e) => update({ vehicleType: e.target.value })}>
          <option value="">All types</option>
          {VEHICLE_TYPES.map((t) => <option key={t.value} value={t.value}>{t.label}</option>)}
        </select>
        <label className="inline-label">From <input type="date" value={params.get('from') ?? ''} onChange={(e) => update({ from: e.target.value })} /></label>
        <label className="inline-label">To <input type="date" value={params.get('to') ?? ''} onChange={(e) => update({ to: e.target.value })} /></label>
        <button className="btn btn-outline" type="submit">Search</button>
        {[...params.keys()].some((k) => k !== 'scope') && (
          <button type="button" className="btn btn-ghost" onClick={() => { setQ(''); setParams(scope === 'active' ? {} : { scope }) }}>Reset</button>
        )}
      </form>

      {error ? (
        <ErrorState message={error} onRetry={() => setReload((r) => r + 1)} />
      ) : !data ? (
        <Loading />
      ) : data.items.length === 0 ? (
        <EmptyState title="No listings found">
          <Link className="btn btn-primary" to="/admin/vehicles/new">Add a vehicle</Link>
        </EmptyState>
      ) : (
        <>
          <p className="small muted">{data.totalCount} listing(s)</p>
          <table className="admin-table">
            <thead>
              <tr>
                <th>Vehicle</th>
                <th>Type</th>
                <th>Price</th>
                <th>Status</th>
                <th>Added</th>
                <th><span className="sr-only">Actions</span></th>
              </tr>
            </thead>
            <tbody>
              {data.items.map((v) => (
                <tr key={v.id}>
                  <td data-label="Vehicle">
                    <Link to={`/admin/vehicles/${v.id}`} className="table-vehicle">
                      {v.coverImageUrl ? <img src={v.coverImageUrl} alt="" loading="lazy" /> : <span className="mini-thumb-empty" />}
                      <span>
                        <strong>{v.title}</strong>
                        <span className="small muted">{v.listingCode}{v.isFeatured && ' · ★ Featured'}</span>
                      </span>
                    </Link>
                  </td>
                  <td data-label="Type">{vehicleTypeLabel(v.vehicleType)}</td>
                  <td data-label="Price">{formatPrice(v.price)}</td>
                  <td data-label="Status"><StatusBadge status={v.status} />{v.isArchived && <> <StatusBadge archived /></>}</td>
                  <td data-label="Added">{formatDate(v.createdAt)}</td>
                  <td className="table-actions">
                    <Link className="btn btn-sm btn-outline" to={`/admin/vehicles/${v.id}`}>Edit</Link>
                    <StatusControls vehicle={v} compact onDone={onDone} onError={onError} />
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
          <Pagination page={data.page} totalPages={data.totalPages} onChange={(p) => update({ page: String(p) })} />
        </>
      )}
    </div>
  )
}
