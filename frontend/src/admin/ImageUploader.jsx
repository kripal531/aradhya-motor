import { useEffect, useRef, useState } from 'react'
import { adminApi } from '../api/client'
import { Alert, ConfirmDialog } from '../components/Feedback'
import { compressImage, MAX_FILE_MB, validateImageFile } from '../utils/compressImage'

const MAX_PHOTOS = 20

function PhotoGrid({ items, busy, onCover, onMove, onRemove }) {
  if (items.length === 0) return <p className="muted small">No photos yet. The first photo becomes the cover image.</p>
  return (
    <ul className="photo-grid">
      {items.map((it, i) => (
        <li key={it.key} className={`photo-item ${it.isCover ? 'is-cover' : ''}`}>
          <img src={it.url} alt={`Photo ${i + 1}`} />
          {it.isCover && <span className="photo-cover-tag">Cover</span>}
          <div className="photo-tools">
            <button type="button" className="btn btn-xs" onClick={() => onMove(i, -1)} disabled={busy || i === 0} aria-label={`Move photo ${i + 1} earlier`}>◀</button>
            <button type="button" className="btn btn-xs" onClick={() => onMove(i, 1)} disabled={busy || i === items.length - 1} aria-label={`Move photo ${i + 1} later`}>▶</button>
            {!it.isCover && <button type="button" className="btn btn-xs" onClick={() => onCover(i)} disabled={busy}>Set cover</button>}
            <button type="button" className="btn btn-xs btn-danger-ghost" onClick={() => onRemove(i)} disabled={busy} aria-label={`Remove photo ${i + 1}`}>✕</button>
          </div>
        </li>
      ))}
    </ul>
  )
}

function FilePickerButton({ onFiles, disabled, label = 'Add photos' }) {
  const ref = useRef(null)
  return (
    <>
      <input
        ref={ref}
        type="file"
        accept="image/jpeg,image/png,image/webp"
        multiple
        hidden
        onChange={(e) => {
          onFiles([...e.target.files])
          e.target.value = ''
        }}
      />
      <button type="button" className="btn btn-outline" onClick={() => ref.current?.click()} disabled={disabled}>
        📷 {label}
      </button>
    </>
  )
}

async function prepareFiles(files, existingCount) {
  const errors = []
  const ok = []
  for (const f of files) {
    const err = validateImageFile(f)
    if (err) errors.push(err)
    else ok.push(f)
  }
  const room = MAX_PHOTOS - existingCount
  if (ok.length > room) {
    errors.push(`Only ${MAX_PHOTOS} photos are allowed per vehicle; ${ok.length - room} not added.`)
    ok.length = Math.max(0, room)
  }
  const compressed = await Promise.all(ok.map(compressImage))
  return { files: compressed, errors }
}

/** Add page: photos are previewed locally and uploaded after the listing is saved. */
export function LocalImagePicker({ items, onChange }) {
  const [errors, setErrors] = useState([])
  const [busy, setBusy] = useState(false)

  // Free preview URLs when the page closes.
  const itemsRef = useRef(items)
  useEffect(() => {
    itemsRef.current = items
  }, [items])
  useEffect(() => () => itemsRef.current.forEach((i) => URL.revokeObjectURL(i.url)), [])

  async function add(files) {
    setBusy(true)
    const { files: ready, errors: errs } = await prepareFiles(files, items.length)
    setErrors(errs)
    const hasCover = items.some((i) => i.isCover)
    const added = ready.map((file, idx) => ({
      key: `${Date.now()}-${idx}-${file.name}`,
      file,
      url: URL.createObjectURL(file),
      isCover: !hasCover && idx === 0,
    }))
    onChange([...items, ...added])
    setBusy(false)
  }

  const move = (i, d) => {
    const next = [...items]
    ;[next[i], next[i + d]] = [next[i + d], next[i]]
    onChange(next)
  }
  const cover = (i) => onChange(items.map((it, j) => ({ ...it, isCover: j === i })))
  const remove = (i) => {
    URL.revokeObjectURL(items[i].url)
    const next = items.filter((_, j) => j !== i)
    if (items[i].isCover && next.length) next[0] = { ...next[0], isCover: true }
    onChange(next)
  }

  return (
    <fieldset className="card">
      <legend>Photos</legend>
      <p className="small muted">JPG, PNG or WEBP, up to {MAX_FILE_MB} MB each (large photos are resized automatically). Photos upload when you save.</p>
      {errors.length > 0 && <Alert type="error" onClose={() => setErrors([])}>{errors.map((e) => <div key={e}>{e}</div>)}</Alert>}
      <PhotoGrid items={items} busy={busy} onCover={cover} onMove={move} onRemove={remove} />
      <FilePickerButton onFiles={add} disabled={busy || items.length >= MAX_PHOTOS} label={busy ? 'Preparing…' : 'Add photos'} />
    </fieldset>
  )
}

/** Edit page: every change is saved to the server immediately. */
export function ServerImageManager({ vehicleId, images, onChange }) {
  const [busy, setBusy] = useState(false)
  const [msg, setMsg] = useState({ type: null, text: '' })
  const [removeIndex, setRemoveIndex] = useState(null)
  const sorted = [...images].sort((a, b) => a.displayOrder - b.displayOrder)
  const items = sorted.map((i) => ({ key: i.id, url: i.url, isCover: i.isCover, id: i.id }))

  async function run(fn, success) {
    setBusy(true)
    setMsg({ type: null, text: '' })
    try {
      const res = await fn()
      onChange(res)
      if (success) setMsg({ type: 'success', text: success })
    } catch (e) {
      setMsg({ type: 'error', text: e.message })
    } finally {
      setBusy(false)
    }
  }

  async function add(files) {
    setBusy(true)
    const { files: ready, errors } = await prepareFiles(files, images.length)
    setBusy(false)
    if (errors.length) setMsg({ type: 'error', text: errors.join(' ') })
    if (ready.length) await run(() => adminApi.uploadImages(vehicleId, ready), `${ready.length} photo(s) uploaded.`)
  }

  const move = (i, d) => {
    const ids = items.map((x) => x.id)
    ;[ids[i], ids[i + d]] = [ids[i + d], ids[i]]
    run(() => adminApi.reorderImages(vehicleId, ids))
  }
  const cover = (i) => run(() => adminApi.setCover(vehicleId, items[i].id), 'Cover photo updated.')

  return (
    <section className="card">
      <div className="card-head">
        <h2 className="h3">Photos ({images.length}/{MAX_PHOTOS})</h2>
        <FilePickerButton onFiles={add} disabled={busy || images.length >= MAX_PHOTOS} label={busy ? 'Working…' : 'Upload photos'} />
      </div>
      <p className="small muted">JPG, PNG or WEBP up to {MAX_FILE_MB} MB. Use ◀ ▶ to reorder. The cover photo is shown on listing cards.</p>
      <Alert type={msg.type || 'info'} onClose={() => setMsg({ type: null, text: '' })}>{msg.text}</Alert>
      <PhotoGrid items={items} busy={busy} onCover={cover} onMove={move} onRemove={setRemoveIndex} />
      <ConfirmDialog
        open={removeIndex !== null}
        title="Remove this photo?"
        message="The photo will be deleted from this listing."
        confirmLabel="Remove"
        danger
        busy={busy}
        onCancel={() => setRemoveIndex(null)}
        onConfirm={async () => {
          const id = items[removeIndex].id
          await run(() => adminApi.deleteImage(vehicleId, id), 'Photo removed.')
          setRemoveIndex(null)
        }}
      />
    </section>
  )
}
