import { useEffect, useState } from 'react'
import { adminApi } from '../api/client'
import { Alert, ErrorState, Loading } from '../components/Feedback'
import { useSettings } from '../context/SettingsContext'

const FIELDS = [
  { k: 'businessName', label: 'Business name', max: 100, required: true },
  { k: 'ownerName', label: 'Owner name', max: 100, required: true },
  { k: 'phone', label: 'Phone (10-digit mobile)', max: 20, required: true, type: 'tel' },
  { k: 'whatsAppNumber', label: 'WhatsApp number (with or without 91)', max: 20, required: true, type: 'tel' },
  { k: 'email', label: 'Email (optional)', max: 200, type: 'email' },
  { k: 'address', label: 'Address', max: 300, required: true, area: 2 },
  { k: 'openingHours', label: 'Opening hours', max: 300, required: true, area: 2 },
  { k: 'mapUrl', label: 'Google Maps link (optional)', max: 500, type: 'url' },
]
const CONTENT = [
  { k: 'heroTitle', label: 'Home page headline', max: 150, required: true },
  { k: 'heroSubtitle', label: 'Home page sub-heading', max: 300, required: true, area: 2 },
  { k: 'aboutText', label: 'About page text', max: 5000, required: true, area: 6 },
  { k: 'privacyContent', label: 'Privacy policy', max: 10000, required: true, area: 8 },
  { k: 'termsContent', label: 'Terms of use', max: 10000, required: true, area: 8 },
]

export default function BusinessSettingsPage() {
  const { reload: reloadPublic } = useSettings()
  const [form, setForm] = useState(null)
  const [error, setError] = useState(null)
  const [errors, setErrors] = useState({})
  const [msg, setMsg] = useState({ type: null, text: '' })
  const [busy, setBusy] = useState(false)

  const load = () => {
    setError(null)
    adminApi.settings().then((s) => setForm(Object.fromEntries(Object.entries(s).map(([k, v]) => [k, v ?? ''])))).catch((e) => setError(e.message))
  }
  useEffect(load, [])

  if (error) return <ErrorState message={error} onRetry={load} />
  if (!form) return <Loading />

  const set = (k) => (e) => setForm((f) => ({ ...f, [k]: e.target.type === 'checkbox' ? e.target.checked : e.target.value }))

  async function save(e) {
    e.preventDefault()
    if (busy) return
    const errs = {}
    ;[...FIELDS, ...CONTENT].forEach((f) => { if (f.required && !String(form[f.k]).trim()) errs[f.k] = 'Required.' })
    const digits = (s) => String(s).replace(/\D/g, '')
    if (!errs.phone && !/^[6-9]\d{9}$/.test(digits(form.phone).slice(-10))) errs.phone = 'Enter a valid 10-digit mobile number.'
    if (!errs.whatsAppNumber && !/^(91)?[6-9]\d{9}$/.test(digits(form.whatsAppNumber))) errs.whatsAppNumber = 'Enter a valid WhatsApp number.'
    setErrors(errs)
    if (Object.keys(errs).length) return

    setBusy(true)
    setMsg({ type: null, text: '' })
    try {
      const body = { ...form, email: form.email || null, mapUrl: form.mapUrl || null }
      const saved = await adminApi.saveSettings(body)
      setForm(Object.fromEntries(Object.entries(saved).map(([k, v]) => [k, v ?? ''])))
      reloadPublic()
      setMsg({ type: 'success', text: 'Settings saved. The website now shows the new details.' })
    } catch (err) {
      setErrors(err.fieldErrors || {})
      setMsg({ type: 'error', text: err.message })
    } finally {
      setBusy(false)
      window.scrollTo({ top: 0, behavior: 'smooth' })
    }
  }

  const renderField = (f) => (
    <div className="field" key={f.k}>
      <label htmlFor={`bs-${f.k}`}>{f.label}{f.required && ' *'}</label>
      {f.area ? (
        <textarea id={`bs-${f.k}`} rows={f.area} value={form[f.k]} onChange={set(f.k)} maxLength={f.max} aria-invalid={!!errors[f.k]} />
      ) : (
        <input id={`bs-${f.k}`} type={f.type || 'text'} value={form[f.k]} onChange={set(f.k)} maxLength={f.max} aria-invalid={!!errors[f.k]} />
      )}
      {errors[f.k] && <p className="field-error">{errors[f.k]}</p>}
    </div>
  )

  return (
    <div>
      <div className="admin-head"><h1>Settings</h1></div>
      <Alert type={msg.type || 'info'} onClose={() => setMsg({ type: null, text: '' })}>{msg.text}</Alert>
      <form className="form" onSubmit={save} noValidate>
        <fieldset className="card">
          <legend>Business & contact details</legend>
          <div className="grid-2">{FIELDS.map(renderField)}</div>
        </fieldset>
        <fieldset className="card">
          <legend>Inventory visibility</legend>
          <label className="check"><input type="checkbox" checked={!!form.showReservedPublicly} onChange={set('showReservedPublicly')} /> Show Reserved vehicles on the public website (with a “Reserved” label)</label>
          <label className="check"><input type="checkbox" checked={!!form.showSoldArchive} onChange={set('showSoldArchive')} /> Show a public “Recently sold” archive</label>
        </fieldset>
        <fieldset className="card">
          <legend>Website content</legend>
          <p className="small muted">Leave a blank line between paragraphs.</p>
          {CONTENT.map(renderField)}
        </fieldset>
        <div className="form-actions sticky-actions">
          <button className="btn btn-primary" disabled={busy}>{busy ? 'Saving…' : 'Save settings'}</button>
        </div>
      </form>

      <ChangePasswordCard />
    </div>
  )
}

function ChangePasswordCard() {
  const [f, setF] = useState({ currentPassword: '', newPassword: '', confirm: '' })
  const [msg, setMsg] = useState({ type: null, text: '' })
  const [busy, setBusy] = useState(false)
  const set = (k) => (e) => setF((x) => ({ ...x, [k]: e.target.value }))

  async function submit(e) {
    e.preventDefault()
    if (busy) return
    if (f.newPassword.length < 10) return setMsg({ type: 'error', text: 'New password must be at least 10 characters.' })
    if (f.newPassword !== f.confirm) return setMsg({ type: 'error', text: 'New passwords do not match.' })
    setBusy(true)
    try {
      await adminApi.changePassword({ currentPassword: f.currentPassword, newPassword: f.newPassword })
      setF({ currentPassword: '', newPassword: '', confirm: '' })
      setMsg({ type: 'success', text: 'Password changed. Other devices have been signed out.' })
    } catch (err) {
      setMsg({ type: 'error', text: err.fieldErrors?.newPassword || err.message })
    } finally {
      setBusy(false)
    }
  }

  return (
    <form className="card form" onSubmit={submit} noValidate>
      <h2 className="h3">Change admin password</h2>
      <Alert type={msg.type || 'info'}>{msg.text}</Alert>
      <div className="grid-3">
        <div className="field">
          <label htmlFor="cp-cur">Current password</label>
          <input id="cp-cur" type="password" autoComplete="current-password" value={f.currentPassword} onChange={set('currentPassword')} />
        </div>
        <div className="field">
          <label htmlFor="cp-new">New password (min 10 chars)</label>
          <input id="cp-new" type="password" autoComplete="new-password" value={f.newPassword} onChange={set('newPassword')} />
        </div>
        <div className="field">
          <label htmlFor="cp-conf">Confirm new password</label>
          <input id="cp-conf" type="password" autoComplete="new-password" value={f.confirm} onChange={set('confirm')} />
        </div>
      </div>
      <div><button className="btn btn-outline" disabled={busy}>{busy ? 'Saving…' : 'Change password'}</button></div>
    </form>
  )
}
