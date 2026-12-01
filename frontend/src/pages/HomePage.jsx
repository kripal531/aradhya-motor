import { useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { publicApi } from '../api/client'
import { EmptyState, ErrorState, Loading } from '../components/Feedback'
import { ClockIcon, EyeIcon, HandshakeIcon, MapPinIcon, PhoneIcon, SearchIcon, ShieldIcon, WhatsAppIcon } from '../components/Icons'
import VehicleCard from '../components/VehicleCard'
import { useSettings } from '../context/SettingsContext'
import { displayPhone, telLink, VEHICLE_TYPES, whatsAppLink } from '../utils/format'
import { usePageMeta } from '../utils/usePageMeta'

const PRICE_RANGES = [
  { label: 'Any budget', min: '', max: '' },
  { label: 'Under ₹1,00,000', min: '', max: '100000' },
  { label: '₹1,00,000 – ₹1,50,000', min: '100000', max: '150000' },
  { label: '₹1,50,000 – ₹2,00,000', min: '150000', max: '200000' },
  { label: 'Above ₹2,00,000', min: '200000', max: '' },
]

export default function HomePage() {
  const { settings } = useSettings()
  const navigate = useNavigate()
  const [featured, setFeatured] = useState(null)
  const [error, setError] = useState(null)
  const [q, setQ] = useState('')
  const [type, setType] = useState('')
  const [range, setRange] = useState(0)

  usePageMeta({
    title: 'Second-hand Autos & Three-Wheelers',
    description: `${settings.businessName}, Dungarpur – buy pre-owned autos and three-wheelers. ${settings.address}. Call ${settings.phone}.`,
  })

  const load = () => {
    setError(null)
    publicApi.featured(6).then(setFeatured).catch((e) => setError(e.message))
  }
  useEffect(load, [])

  function search(e) {
    e.preventDefault()
    const p = new URLSearchParams()
    if (q.trim()) p.set('q', q.trim())
    if (type) p.set('vehicleType', type)
    const r = PRICE_RANGES[range]
    if (r.min) p.set('minPrice', r.min)
    if (r.max) p.set('maxPrice', r.max)
    navigate(`/vehicles${p.toString() ? `?${p}` : ''}`)
  }

  return (
    <>
      <section className="hero">
        <div className="container hero-inner">
          <div className="hero-copy">
            <p className="eyebrow">Aradhya Motor · Bildi, Dungarpur</p>
            <h1>{settings.heroTitle}</h1>
            {settings.heroSubtitle && <p className="hero-sub">{settings.heroSubtitle}</p>}
            <div className="hero-ctas">
              <Link to="/vehicles" className="btn btn-accent btn-lg">Browse vehicles</Link>
              <a href={telLink(settings.phone)} className="btn btn-light btn-lg"><PhoneIcon /> Call now</a>
            </div>
          </div>

          <form className="quick-search" onSubmit={search} role="search" aria-label="Quick vehicle search">
            <h2>Find your vehicle</h2>
            <div className="field">
              <label htmlFor="qs-q">Name or model</label>
              <div className="input-icon">
                <SearchIcon width={18} height={18} />
                <input id="qs-q" value={q} onChange={(e) => setQ(e.target.value)} placeholder="e.g. Bajaj RE, Ape" maxLength={100} />
              </div>
            </div>
            <div className="field">
              <label htmlFor="qs-type">Vehicle type</label>
              <select id="qs-type" value={type} onChange={(e) => setType(e.target.value)}>
                <option value="">All types</option>
                {VEHICLE_TYPES.map((t) => <option key={t.value} value={t.value}>{t.label}</option>)}
              </select>
            </div>
            <div className="field">
              <label htmlFor="qs-price">Budget</label>
              <select id="qs-price" value={range} onChange={(e) => setRange(Number(e.target.value))}>
                {PRICE_RANGES.map((r, i) => <option key={r.label} value={i}>{r.label}</option>)}
              </select>
            </div>
            <button className="btn btn-primary btn-block" type="submit">Search vehicles</button>
          </form>
        </div>
      </section>

      <section className="section">
        <div className="container">
          <div className="section-head">
            <div>
              <h2>Latest vehicles</h2>
              <p className="muted">Fresh stock available at our Dungarpur showroom.</p>
            </div>
            <Link to="/vehicles" className="btn btn-outline">View all</Link>
          </div>
          {error ? (
            <ErrorState message={error} onRetry={load} />
          ) : featured === null ? (
            <Loading label="Loading vehicles…" />
          ) : featured.length === 0 ? (
            <EmptyState title="New stock is on its way">
              <p>Call us on <a href={telLink(settings.phone)}>{displayPhone(settings.phone)}</a> to ask about upcoming vehicles.</p>
            </EmptyState>
          ) : (
            <div className="vehicle-grid">
              {featured.map((v) => <VehicleCard key={v.id} v={v} />)}
            </div>
          )}
        </div>
      </section>

      <section className="section section-alt">
        <div className="container">
          <h2 className="center">Why buy from Aradhya Motor?</h2>
          <div className="trust-grid">
            <div className="trust-item">
              <EyeIcon width={32} height={32} />
              <h3>Inspect before you buy</h3>
              <p>See and test every vehicle in person at our Bildi showroom. No surprises.</p>
            </div>
            <div className="trust-item">
              <ShieldIcon width={32} height={32} />
              <h3>Clear papers & history</h3>
              <p>Ask us about RC, insurance, permits and service history – we answer honestly.</p>
            </div>
            <div className="trust-item">
              <HandshakeIcon width={32} height={32} />
              <h3>Talk to the owner</h3>
              <p>Deal directly with {settings.ownerName}. Call or WhatsApp for price, details and inspection.</p>
            </div>
          </div>
        </div>
      </section>

      <section className="section">
        <div className="container contact-band">
          <div>
            <h2>Visit our showroom</h2>
            <p className="contact-line"><MapPinIcon /> {settings.address}</p>
            {settings.openingHours && <p className="contact-line"><ClockIcon /> {settings.openingHours}</p>}
            {settings.mapUrl && <a className="btn btn-outline" href={settings.mapUrl} target="_blank" rel="noopener noreferrer">Get directions</a>}
          </div>
          <div className="contact-band-actions">
            <a className="btn btn-primary btn-lg btn-block" href={telLink(settings.phone)}><PhoneIcon /> Call {displayPhone(settings.phone)}</a>
            <a className="btn btn-whatsapp btn-lg btn-block" href={whatsAppLink(settings.whatsAppNumber, `Hello ${settings.businessName}, I am looking for a second-hand vehicle.`)} target="_blank" rel="noopener noreferrer"><WhatsAppIcon /> WhatsApp us</a>
          </div>
        </div>
      </section>
    </>
  )
}
