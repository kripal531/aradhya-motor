import { useEffect, useState } from 'react'
import { Link, useLocation, useNavigate, useParams } from 'react-router-dom'
import { adminApi } from '../api/client'
import { Alert, ErrorState, Loading } from '../components/Feedback'
import StatusBadge from '../components/StatusBadge'
import { formatDateTime } from '../utils/format'
import { LocalImagePicker, ServerImageManager } from './ImageUploader'
import StatusControls from './StatusControls'
import VehicleForm from './VehicleForm'

export function AddVehiclePage() {
  const navigate = useNavigate()
  const [photos, setPhotos] = useState([])
  const [busy, setBusy] = useState(null)
  const [error, setError] = useState('')
  const [fieldErrors, setFieldErrors] = useState({})

  async function submit(payload, action) {
    setBusy(action)
    setError('')
    setFieldErrors({})
    let created
    try {
      created = await adminApi.createVehicle({ ...payload, status: action === 'publish' ? 'Available' : 'Draft' })
    } catch (e) {
      setError(e.message)
      setFieldErrors(e.fieldErrors || {})
      setBusy(null)
      window.scrollTo({ top: 0, behavior: 'smooth' })
      return
    }

    let note = action === 'publish' ? 'Vehicle published.' : 'Draft saved.'
    if (photos.length) {
      try {
        const uploaded = await adminApi.uploadImages(created.id, photos.map((p) => p.file))
        const coverIdx = photos.findIndex((p) => p.isCover)
        const sorted = [...uploaded].sort((a, b) => a.displayOrder - b.displayOrder)
        if (coverIdx > 0 && sorted[coverIdx]) await adminApi.setCover(created.id, sorted[coverIdx].id)
      } catch (e) {
        note += ` But the photos could not be uploaded: ${e.message} Please add them again below.`
      }
    }
    navigate(`/admin/vehicles/${created.id}`, { replace: true, state: { flash: note } })
  }

  return (
    <div>
      <div className="admin-head">
        <h1>Add vehicle</h1>
        <Link to="/admin/vehicles" className="btn btn-ghost">Cancel</Link>
      </div>
      <Alert type="error">{error}</Alert>
      <VehicleForm
        busy={busy}
        serverErrors={fieldErrors}
        onSubmit={submit}
        actions={[
          { key: 'draft', label: 'Save as draft', cls: 'btn-outline' },
          { key: 'publish', label: 'Publish as available', cls: 'btn-primary' },
        ]}
      >
        <LocalImagePicker items={photos} onChange={setPhotos} />
      </VehicleForm>
    </div>
  )
}

export function EditVehiclePage() {
  const { id } = useParams()
  const location = useLocation()
  const navigate = useNavigate()
  const [v, setV] = useState(null)
  const [history, setHistory] = useState([])
  const [loadError, setLoadError] = useState(null)
  const [flash, setFlash] = useState({ type: location.state?.flash ? 'success' : null, text: location.state?.flash || '' })
  const [fieldErrors, setFieldErrors] = useState({})
  const [busy, setBusy] = useState(null)
  const [formKey, setFormKey] = useState(0)

  const load = () => {
    setLoadError(null)
    adminApi.vehicle(id).then(setV).catch(setLoadError)
    adminApi.history(id).then(setHistory).catch(() => {})
  }
  useEffect(load, [id])

  async function save(payload) {
    setBusy('save')
    setFieldErrors({})
    try {
      const updated = await adminApi.updateVehicle(id, payload)
      setV(updated)
      setFlash({ type: 'success', text: 'Changes saved.' })
    } catch (e) {
      setFlash({ type: 'error', text: e.message })
      setFieldErrors(e.fieldErrors || {})
    } finally {
      setBusy(null)
      window.scrollTo({ top: 0, behavior: 'smooth' })
    }
  }

  if (loadError) return <ErrorState message={loadError.status === 404 ? 'This listing was not found (it may have been deleted).' : loadError.message} onRetry={load} />
  if (!v) return <Loading />

  const publicUrl = `/vehicles/${v.slug}`
  const isPublic = !v.isArchived && (v.status === 'Available' || v.status === 'Reserved')

  return (
    <div>
      <div className="admin-head">
        <div>
          <h1>{v.title}</h1>
          <p className="small muted">
            {v.listingCode} · <StatusBadge status={v.status} /> {v.isArchived && <StatusBadge archived />}
            {isPublic && <> · <a href={publicUrl} target="_blank" rel="noreferrer">View public page ↗</a></>}
          </p>
        </div>
        <Link to="/admin/vehicles" className="btn btn-ghost">← All vehicles</Link>
      </div>

      <Alert type={flash.type || 'info'} onClose={() => setFlash({ type: null, text: '' })}>{flash.text}</Alert>

      <section className="card">
        <h2 className="h3">Status</h2>
        <p className="small muted">
          Created {formatDateTime(v.createdAt)}{v.createdBy && ` by ${v.createdBy}`} · Updated {formatDateTime(v.updatedAt)}{v.updatedBy && ` by ${v.updatedBy}`}
          {v.publishedAt && ` · Published ${formatDateTime(v.publishedAt)}`}
          {v.soldAt && ` · Sold ${formatDateTime(v.soldAt)}`}
        </p>
        <StatusControls
          vehicle={v}
          onDone={(updated, msg) => {
            if (!updated) {
              navigate('/admin/vehicles', { replace: true })
              return
            }
            setV(updated)
            setFormKey((k) => k + 1)
            setFlash({ type: 'success', text: msg })
            adminApi.history(id).then(setHistory).catch(() => {})
          }}
          onError={(m) => setFlash({ type: 'error', text: m })}
        />
      </section>

      <ServerImageManager vehicleId={v.id} images={v.images} onChange={(images) => setV((x) => ({ ...x, images }))} />

      <VehicleForm key={formKey} initial={v} busy={busy} serverErrors={fieldErrors} onSubmit={save} actions={[{ key: 'save', label: 'Save changes', cls: 'btn-primary' }]} />

      <section className="card">
        <h2 className="h3">Status history</h2>
        {history.length === 0 ? (
          <p className="muted small">No status changes recorded.</p>
        ) : (
          <ul className="activity-list">
            {history.map((h) => (
              <li key={h.id}>
                <span className="small muted">{formatDateTime(h.changedAt)}</span>
                <span>
                  {h.oldStatus ? <><StatusBadge status={h.oldStatus} /> → </> : 'Created as '}
                  <StatusBadge status={h.newStatus} />
                  {h.changedBy && <> by <strong>{h.changedBy}</strong></>}
                  {h.notes && <> – {h.notes}</>}
                </span>
              </li>
            ))}
          </ul>
        )}
      </section>
    </div>
  )
}
