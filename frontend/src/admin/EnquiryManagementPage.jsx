import { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { adminApi } from '../api/client'
import { Alert, EmptyState, ErrorState, Loading } from '../components/Feedback'
import Pagination from '../components/Pagination'
import { formatDateTime, telLink, whatsAppLink } from '../utils/format'

export default function EnquiryManagementPage() {
  const [params, setParams] = useSearchParams()
  const [data, setData] = useState(null)
  const [error, setError] = useState(null)
  const [flash, setFlash] = useState('')
  const [reload, setReload] = useState(0)
  const [busyId, setBusyId] = useState(null)

  useEffect(() => {
    setError(null)
    adminApi.enquiries(Object.fromEntries(params.entries())).then(setData).catch((e) => setError(e.message))
  }, [params, reload])

  async function update(e, body) {
    setBusyId(e.id)
    try {
      const updated = await adminApi.updateEnquiry(e.id, body)
      setData((d) => ({ ...d, items: d.items.map((x) => (x.id === e.id ? updated : x)) }))
    } catch (err) {
      setFlash(err.message)
    } finally {
      setBusyId(null)
    }
  }

  const filter = (k, v) => {
    const p = new URLSearchParams(params)
    v ? p.set(k, v) : p.delete(k)
    p.delete('page')
    setParams(p)
  }

  return (
    <div>
      <div className="admin-head"><h1>Enquiries</h1></div>
      <Alert type="error" onClose={() => setFlash('')}>{flash}</Alert>
      <div className="admin-filters">
        <label className="check"><input type="checkbox" checked={params.get('unread') === 'true'} onChange={(e) => filter('unread', e.target.checked ? 'true' : '')} /> Unread only</label>
        <select aria-label="Status" value={params.get('status') ?? ''} onChange={(e) => filter('status', e.target.value)}>
          <option value="">All statuses</option>
          <option>New</option><option>Contacted</option><option>Closed</option>
        </select>
      </div>

      {error ? (
        <ErrorState message={error} onRetry={() => setReload((r) => r + 1)} />
      ) : !data ? (
        <Loading />
      ) : data.items.length === 0 ? (
        <EmptyState title="No enquiries yet"><p>Customer messages from the website will appear here.</p></EmptyState>
      ) : (
        <>
          <ul className="enquiry-list">
            {data.items.map((e) => (
              <li key={e.id} className={`card enquiry ${e.isRead ? '' : 'unread'}`}>
                <div className="enquiry-head">
                  <div>
                    <strong>{e.customerName}</strong> · <a href={telLink(e.phone)}>{e.phone}</a>
                    <div className="small muted">{formatDateTime(e.createdAt)}</div>
                  </div>
                  <span className={`badge badge-enq-${e.status.toLowerCase()}`}>{e.status}</span>
                </div>
                {e.vehicleListingId && (
                  <p className="small">Vehicle: <Link to={`/admin/vehicles/${e.vehicleListingId}`}>{e.vehicleTitle} ({e.vehicleCode})</Link></p>
                )}
                <p className="prewrap">{e.message}</p>
                <div className="enquiry-actions">
                  <a className="btn btn-sm btn-primary" href={telLink(e.phone)}>Call</a>
                  <a className="btn btn-sm btn-whatsapp" href={whatsAppLink(e.phone, `Hello ${e.customerName}, this is Aradhya Motor replying to your enquiry${e.vehicleTitle ? ` about ${e.vehicleTitle}` : ''}.`)} target="_blank" rel="noopener noreferrer">WhatsApp</a>
                  <button className="btn btn-sm btn-ghost" disabled={busyId === e.id} onClick={() => update(e, { isRead: !e.isRead })}>{e.isRead ? 'Mark unread' : 'Mark read'}</button>
                  <label className="sr-only" htmlFor={`enq-st-${e.id}`}>Status</label>
                  <select id={`enq-st-${e.id}`} value={e.status} disabled={busyId === e.id} onChange={(ev) => update(e, { status: ev.target.value })}>
                    <option>New</option><option>Contacted</option><option>Closed</option>
                  </select>
                </div>
              </li>
            ))}
          </ul>
          <Pagination page={data.page} totalPages={data.totalPages} onChange={(p) => filter('page', String(p))} />
        </>
      )}
    </div>
  )
}
