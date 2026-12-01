import { useState } from 'react'
import { adminApi } from '../api/client'
import { ConfirmDialog } from '../components/Feedback'

/**
 * Status / archive / delete actions for one listing.
 * Every destructive or visibility-changing action asks for confirmation.
 * onDone(updatedVehicle | null, message) – null means the listing was deleted.
 */
export default function StatusControls({ vehicle, onDone, onError, compact = false }) {
  const [pending, setPending] = useState(null)
  const [notes, setNotes] = useState('')
  const [busy, setBusy] = useState(false)
  const { status, isArchived, title } = vehicle

  const actions = []
  if (isArchived) {
    actions.push({ key: 'restore', label: 'Restore', run: () => adminApi.restore(vehicle.id), confirm: { title: 'Restore listing?', message: `"${title}" will return to the active inventory with status ${status}.`, label: 'Restore' }, msg: 'Listing restored.' })
  } else {
    if (status === 'Draft') actions.push(statusAction('Available', 'Publish', 'btn-primary', { title: 'Publish listing?', message: `"${title}" will be visible to the public as Available.`, label: 'Publish' }))
    if (status === 'Reserved') actions.push(statusAction('Available', 'Make available', 'btn-primary'))
    if (status === 'Available') actions.push(statusAction('Reserved', 'Mark reserved', 'btn-outline'))
    if (status === 'Available' || status === 'Reserved')
      actions.push(statusAction('Sold', 'Mark as sold', 'btn-accent', { title: 'Mark as sold?', message: `"${title}" will be removed from the Available Vehicles page. You can reactivate it later if needed.`, label: 'Yes, mark sold', notes: true }))
    if (status === 'Sold')
      actions.push(statusAction('Available', 'Reactivate', 'btn-primary', { title: 'Reactivate sold vehicle?', message: `"${title}" will be listed publicly as Available again. This is recorded in the status history.`, label: 'Reactivate', notes: true }))
    if (status === 'Available' || status === 'Reserved')
      actions.push(statusAction('Draft', 'Unpublish (draft)', 'btn-ghost', { title: 'Move to draft?', message: `"${title}" will be hidden from the public website.`, label: 'Move to draft' }))
    actions.push({ key: 'archive', label: 'Archive', cls: 'btn-ghost', run: () => adminApi.archive(vehicle.id), confirm: { title: 'Archive listing?', message: `"${title}" will be hidden from the public site and from the active inventory. You can restore it from the Archived tab.`, label: 'Archive' }, msg: 'Listing archived.' })
  }
  actions.push({ key: 'delete', label: 'Delete', cls: 'btn-danger-ghost', run: () => adminApi.deleteVehicle(vehicle.id), confirm: { title: 'Delete listing?', message: `"${title}" will be removed from the admin inventory and website. Its record and history are kept in the database for reference. This cannot be undone from the dashboard.`, label: 'Delete', danger: true }, msg: 'Listing deleted.', deletes: true })

  function statusAction(to, label, cls, confirm) {
    return { key: `status-${to}`, label, cls, run: (n) => adminApi.changeStatus(vehicle.id, to, n), confirm, msg: `Status changed to ${to}.` }
  }

  async function execute(action) {
    setBusy(true)
    try {
      const res = await action.run(notes.trim() || undefined)
      onDone?.(action.deletes ? null : res, action.msg)
      setPending(null)
      setNotes('')
    } catch (e) {
      onError?.(e.message)
      setPending(null)
    } finally {
      setBusy(false)
    }
  }

  function click(a) {
    if (busy) return
    if (a.confirm) setPending(a)
    else execute(a)
  }

  const buttons = actions.map((a) => (
    <button key={a.key} type="button" className={`btn btn-sm ${a.cls || 'btn-outline'}`} onClick={() => click(a)} disabled={busy}>
      {a.label}
    </button>
  ))

  return (
    <>
      {compact ? (
        <details className="action-menu">
          <summary className="btn btn-sm btn-outline">Actions ▾</summary>
          <div className="action-menu-list">{buttons}</div>
        </details>
      ) : (
        <div className="status-controls">{buttons}</div>
      )}
      <ConfirmDialog
        open={!!pending}
        title={pending?.confirm?.title}
        message={pending?.confirm?.message}
        confirmLabel={pending?.confirm?.label}
        danger={pending?.confirm?.danger}
        busy={busy}
        onConfirm={() => execute(pending)}
        onCancel={() => { setPending(null); setNotes('') }}
      >
        {pending?.confirm?.notes && (
          <div className="field">
            <label htmlFor={`notes-${vehicle.id}`}>Note (optional)</label>
            <input id={`notes-${vehicle.id}`} value={notes} onChange={(e) => setNotes(e.target.value)} maxLength={500} placeholder="e.g. Sold to Ramesh, paid in full" />
          </div>
        )}
      </ConfirmDialog>
    </>
  )
}
