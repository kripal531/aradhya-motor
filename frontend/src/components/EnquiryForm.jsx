import { useState } from 'react'
import { publicApi } from '../api/client'
import { Alert } from './Feedback'

const PHONE_RE = /^(\+91[\s-]?|0)?[6-9]\d{9}$/

export default function EnquiryForm({ vehicle }) {
  const initial = {
    customerName: '',
    phone: '',
    message: vehicle ? `I am interested in ${vehicle.title} (Ref ${vehicle.listingCode}). Please share more details.` : '',
    website: '', // honeypot
  }
  const [form, setForm] = useState(initial)
  const [errors, setErrors] = useState({})
  const [status, setStatus] = useState({ type: null, text: '' })
  const [busy, setBusy] = useState(false)

  const set = (k) => (e) => setForm((f) => ({ ...f, [k]: e.target.value }))

  function validate() {
    const e = {}
    if (form.customerName.trim().length < 2) e.customerName = 'Please enter your name.'
    if (!PHONE_RE.test(form.phone.trim().replace(/\s/g, ''))) e.phone = 'Enter a valid 10-digit mobile number.'
    if (form.message.trim().length < 5) e.message = 'Please write a short message.'
    return e
  }

  async function submit(e) {
    e.preventDefault()
    if (busy) return
    const v = validate()
    setErrors(v)
    if (Object.keys(v).length) return
    setBusy(true)
    setStatus({ type: null, text: '' })
    try {
      const res = await publicApi.sendEnquiry({
        customerName: form.customerName.trim(),
        phone: form.phone.trim().replace(/\s/g, ''),
        message: form.message.trim(),
        vehicleListingId: vehicle?.id ?? null,
        website: form.website,
      })
      setStatus({ type: 'success', text: res?.message || 'Thank you! We will contact you soon.' })
      setForm({ ...initial, message: '' })
    } catch (err) {
      setErrors(err.fieldErrors || {})
      setStatus({ type: 'error', text: err.message })
    } finally {
      setBusy(false)
    }
  }

  return (
    <form className="form enquiry-form" onSubmit={submit} noValidate>
      <Alert type={status.type || 'info'}>{status.text}</Alert>
      <div className="field">
        <label htmlFor="enq-name">Your name</label>
        <input id="enq-name" value={form.customerName} onChange={set('customerName')} autoComplete="name" maxLength={100} aria-invalid={!!errors.customerName} />
        {errors.customerName && <p className="field-error">{errors.customerName}</p>}
      </div>
      <div className="field">
        <label htmlFor="enq-phone">Mobile number</label>
        <input id="enq-phone" type="tel" inputMode="tel" value={form.phone} onChange={set('phone')} autoComplete="tel" placeholder="10-digit mobile" maxLength={16} aria-invalid={!!errors.phone} />
        {errors.phone && <p className="field-error">{errors.phone}</p>}
      </div>
      {vehicle && (
        <p className="field-note">Vehicle: <strong>{vehicle.title}</strong> (Ref {vehicle.listingCode})</p>
      )}
      <div className="field">
        <label htmlFor="enq-msg">Message</label>
        <textarea id="enq-msg" rows={4} value={form.message} onChange={set('message')} maxLength={2000} aria-invalid={!!errors.message} />
        {errors.message && <p className="field-error">{errors.message}</p>}
      </div>
      {/* Honeypot: hidden from people and screen readers, bots tend to fill it. */}
      <div className="hp" aria-hidden="true">
        <label htmlFor="enq-website">Website</label>
        <input id="enq-website" tabIndex={-1} autoComplete="off" value={form.website} onChange={set('website')} />
      </div>
      <button className="btn btn-primary btn-block" type="submit" disabled={busy}>
        {busy ? 'Sending…' : 'Send enquiry'}
      </button>
      <p className="field-note">We only use your number to reply about your enquiry.</p>
    </form>
  )
}
