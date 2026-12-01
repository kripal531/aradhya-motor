import { useState } from 'react'
import { CONDITIONS, FUEL_TYPES, TRANSMISSIONS, VEHICLE_TYPES } from '../utils/format'

const EMPTY = {
  title: '', vehicleType: '', make: '', model: '', variant: '', modelYear: '', registrationYear: '',
  price: '', isNegotiable: false, kilometresDriven: '', fuelType: '', transmission: '', ownerCount: '',
  condition: '', colour: '', registrationLocation: '', description: '', internalNotes: '', isFeatured: false,
}

function fromVehicle(v) {
  if (!v) return EMPTY
  const out = { ...EMPTY }
  for (const k of Object.keys(EMPTY)) out[k] = v[k] === null || v[k] === undefined ? EMPTY[k] : v[k]
  return out
}

const toInt = (s) => (s === '' || s === null ? null : Number.parseInt(s, 10))
const toStr = (s) => (typeof s === 'string' && s.trim() ? s.trim() : null)

export function toPayload(f) {
  return {
    title: f.title.trim(),
    vehicleType: f.vehicleType || null,
    make: toStr(f.make), model: toStr(f.model), variant: toStr(f.variant),
    modelYear: toInt(f.modelYear), registrationYear: toInt(f.registrationYear),
    price: f.price === '' ? null : Number(f.price),
    isNegotiable: !!f.isNegotiable,
    kilometresDriven: toInt(f.kilometresDriven),
    fuelType: f.fuelType || null, transmission: f.transmission || null,
    ownerCount: toInt(f.ownerCount), condition: f.condition || null,
    colour: toStr(f.colour), registrationLocation: toStr(f.registrationLocation),
    description: toStr(f.description), internalNotes: toStr(f.internalNotes),
    isFeatured: !!f.isFeatured,
  }
}

export function validateVehicle(f) {
  const e = {}
  const maxYear = new Date().getFullYear() + 1
  const year = (k, label) => {
    if (f[k] === '') return
    const n = Number(f[k])
    if (!Number.isInteger(n) || n < 1950 || n > maxYear) e[k] = `${label} must be between 1950 and ${maxYear}.`
  }
  if (f.title.trim().length < 3) e.title = 'Title is required (at least 3 characters).'
  if (!f.vehicleType) e.vehicleType = 'Choose a vehicle type.'
  if (f.price === '' || Number.isNaN(Number(f.price))) e.price = 'Enter the asking price.'
  else if (Number(f.price) < 0) e.price = 'Price cannot be negative.'
  else if (Number(f.price) > 100000000) e.price = 'Price looks too high.'
  year('modelYear', 'Model year')
  year('registrationYear', 'Registration year')
  if (!e.modelYear && !e.registrationYear && f.modelYear !== '' && f.registrationYear !== '' && Number(f.registrationYear) < Number(f.modelYear))
    e.registrationYear = 'Registration year cannot be before model year.'
  if (f.kilometresDriven !== '' && (!Number.isInteger(Number(f.kilometresDriven)) || Number(f.kilometresDriven) < 0 || Number(f.kilometresDriven) > 5000000))
    e.kilometresDriven = 'Enter kilometres as a whole number (0 or more).'
  if (f.ownerCount !== '' && (!Number.isInteger(Number(f.ownerCount)) || Number(f.ownerCount) < 0 || Number(f.ownerCount) > 20))
    e.ownerCount = 'Owners must be between 0 and 20.'
  return e
}

/**
 * Add / edit form. `actions` is a list of submit buttons: [{ key, label, cls }].
 * onSubmit(payload, actionKey) is only called once client validation passes.
 */
export default function VehicleForm({ initial, actions, busy, serverErrors = {}, onSubmit, children }) {
  const [f, setF] = useState(() => fromVehicle(initial))
  const [errors, setErrors] = useState({})
  const allErrors = { ...serverErrors, ...errors }

  const set = (k) => (e) => {
    const value = e.target.type === 'checkbox' ? e.target.checked : e.target.value
    setF((x) => ({ ...x, [k]: value }))
    if (errors[k]) setErrors(({ [k]: _, ...rest }) => rest)
  }

  function submit(actionKey) {
    if (busy) return
    const e = validateVehicle(f)
    setErrors(e)
    if (Object.keys(e).length) {
      document.getElementById(`vf-${Object.keys(e)[0]}`)?.focus()
      return
    }
    onSubmit(toPayload(f), actionKey)
  }

  const err = (k) => allErrors[k] && <p className="field-error" id={`vf-${k}-err`}>{allErrors[k]}</p>
  const inv = (k) => ({ 'aria-invalid': !!allErrors[k], 'aria-describedby': allErrors[k] ? `vf-${k}-err` : undefined })

  return (
    <form className="form vehicle-form" onSubmit={(e) => { e.preventDefault(); submit(actions[actions.length - 1].key) }} noValidate>
      <fieldset className="card">
        <legend>Basic details</legend>
        <div className="field">
          <label htmlFor="vf-title">Listing title *</label>
          <input id="vf-title" value={f.title} onChange={set('title')} maxLength={150} placeholder="e.g. Bajaj RE Compact 4S CNG 2019" {...inv('title')} />
          {err('title')}
        </div>
        <div className="grid-3">
          <div className="field">
            <label htmlFor="vf-vehicleType">Vehicle type *</label>
            <select id="vf-vehicleType" value={f.vehicleType} onChange={set('vehicleType')} {...inv('vehicleType')}>
              <option value="">Select…</option>
              {VEHICLE_TYPES.map((t) => <option key={t.value} value={t.value}>{t.label}</option>)}
            </select>
            {err('vehicleType')}
          </div>
          <div className="field">
            <label htmlFor="vf-make">Make</label>
            <input id="vf-make" value={f.make} onChange={set('make')} maxLength={60} placeholder="Bajaj, Piaggio…" list="vf-makes" />
            <datalist id="vf-makes">{['Bajaj', 'Piaggio', 'Mahindra', 'TVS', 'Atul', 'Kinetic', 'Lohia'].map((m) => <option key={m} value={m} />)}</datalist>
          </div>
          <div className="field">
            <label htmlFor="vf-model">Model</label>
            <input id="vf-model" value={f.model} onChange={set('model')} maxLength={60} />
          </div>
          <div className="field">
            <label htmlFor="vf-variant">Variant</label>
            <input id="vf-variant" value={f.variant} onChange={set('variant')} maxLength={60} />
          </div>
          <div className="field">
            <label htmlFor="vf-modelYear">Model year</label>
            <input id="vf-modelYear" type="number" inputMode="numeric" value={f.modelYear} onChange={set('modelYear')} min="1950" {...inv('modelYear')} />
            {err('modelYear')}
          </div>
          <div className="field">
            <label htmlFor="vf-registrationYear">Registration year</label>
            <input id="vf-registrationYear" type="number" inputMode="numeric" value={f.registrationYear} onChange={set('registrationYear')} min="1950" {...inv('registrationYear')} />
            {err('registrationYear')}
          </div>
        </div>
      </fieldset>

      <fieldset className="card">
        <legend>Price</legend>
        <div className="grid-3">
          <div className="field">
            <label htmlFor="vf-price">Asking price (₹) *</label>
            <input id="vf-price" type="number" inputMode="numeric" min="0" step="500" value={f.price} onChange={set('price')} {...inv('price')} />
            {err('price')}
          </div>
          <label className="check">
            <input type="checkbox" checked={f.isNegotiable} onChange={set('isNegotiable')} /> Price negotiable
          </label>
          <label className="check">
            <input type="checkbox" checked={f.isFeatured} onChange={set('isFeatured')} /> Feature on home page
          </label>
        </div>
      </fieldset>

      <fieldset className="card">
        <legend>Specifications</legend>
        <div className="grid-3">
          <div className="field">
            <label htmlFor="vf-kilometresDriven">Kilometres driven</label>
            <input id="vf-kilometresDriven" type="number" inputMode="numeric" min="0" value={f.kilometresDriven} onChange={set('kilometresDriven')} {...inv('kilometresDriven')} />
            {err('kilometresDriven')}
          </div>
          <div className="field">
            <label htmlFor="vf-fuelType">Fuel type</label>
            <select id="vf-fuelType" value={f.fuelType} onChange={set('fuelType')}>
              <option value="">Not specified</option>
              {FUEL_TYPES.map((x) => <option key={x}>{x}</option>)}
            </select>
          </div>
          <div className="field">
            <label htmlFor="vf-transmission">Transmission</label>
            <select id="vf-transmission" value={f.transmission} onChange={set('transmission')}>
              <option value="">Not specified</option>
              {TRANSMISSIONS.map((x) => <option key={x}>{x}</option>)}
            </select>
          </div>
          <div className="field">
            <label htmlFor="vf-ownerCount">Previous owners</label>
            <input id="vf-ownerCount" type="number" inputMode="numeric" min="0" max="20" value={f.ownerCount} onChange={set('ownerCount')} {...inv('ownerCount')} />
            {err('ownerCount')}
          </div>
          <div className="field">
            <label htmlFor="vf-condition">Condition</label>
            <select id="vf-condition" value={f.condition} onChange={set('condition')}>
              <option value="">Not specified</option>
              {CONDITIONS.map((c) => <option key={c.value} value={c.value}>{c.label}</option>)}
            </select>
          </div>
          <div className="field">
            <label htmlFor="vf-colour">Colour</label>
            <input id="vf-colour" value={f.colour} onChange={set('colour')} maxLength={40} />
          </div>
          <div className="field">
            <label htmlFor="vf-registrationLocation">Registration / RTO</label>
            <input id="vf-registrationLocation" value={f.registrationLocation} onChange={set('registrationLocation')} maxLength={100} placeholder="e.g. Dungarpur (RJ-12)" />
          </div>
        </div>
      </fieldset>

      <fieldset className="card">
        <legend>Description</legend>
        <div className="field">
          <label htmlFor="vf-description">Public description</label>
          <textarea id="vf-description" rows={5} value={f.description} onChange={set('description')} maxLength={5000} placeholder="Condition, service history, papers, tyres, permits…" />
        </div>
        <div className="field">
          <label htmlFor="vf-internalNotes">Internal notes (admin only – never shown publicly)</label>
          <textarea id="vf-internalNotes" rows={3} value={f.internalNotes} onChange={set('internalNotes')} maxLength={5000} placeholder="Purchase price, seller contact, pending work…" />
        </div>
      </fieldset>

      {children}

      <div className="form-actions sticky-actions">
        {actions.map((a) => (
          <button key={a.key} type="button" className={`btn ${a.cls || 'btn-primary'}`} onClick={() => submit(a.key)} disabled={busy}>
            {busy === a.key ? 'Saving…' : a.label}
          </button>
        ))}
      </div>
    </form>
  )
}
