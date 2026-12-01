import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { publicApi } from '../api/client'
import EnquiryForm from '../components/EnquiryForm'
import { ErrorState, Loading } from '../components/Feedback'
import ImageGallery from '../components/ImageGallery'
import { MapPinIcon, PhoneIcon, WhatsAppIcon } from '../components/Icons'
import StatusBadge from '../components/StatusBadge'
import { useSettings } from '../context/SettingsContext'
import { conditionLabel, displayPhone, formatKm, formatPrice, ownerLabel, telLink, vehicleTypeLabel, whatsAppLink } from '../utils/format'
import { usePageMeta } from '../utils/usePageMeta'
import NotFoundPage from './NotFoundPage'

export default function VehicleDetailPage() {
  const { slug } = useParams()
  const { settings } = useSettings()
  const [v, setV] = useState(null)
  const [error, setError] = useState(null)
  const [reload, setReload] = useState(0)

  useEffect(() => {
    setV(null)
    setError(null)
    publicApi.vehicle(slug).then(setV).catch(setError)
  }, [slug, reload])

  const cover = v?.images?.find((i) => i.isCover) ?? v?.images?.[0]
  usePageMeta({
    title: v ? `${v.title} – ${formatPrice(v.price)}` : 'Vehicle details',
    description: v
      ? `${v.title}${v.modelYear ? ` (${v.modelYear})` : ''} for ${formatPrice(v.price)} at ${settings.businessName}, Dungarpur. Ref ${v.listingCode}. Call ${settings.phone}.`
      : undefined,
    image: cover?.url,
  })

  if (error?.status === 404) return <NotFoundPage message="This vehicle is no longer listed. It may have been sold." />
  if (error) return <div className="container page"><ErrorState message={error.message} onRetry={() => setReload((r) => r + 1)} /></div>
  if (!v) return <div className="container page"><Loading label="Loading vehicle…" /></div>

  const waText = `Hello ${settings.businessName}, I am interested in "${v.title}" (Ref ${v.listingCode}) listed at ${formatPrice(v.price)}. ${window.location.href}`
  const specs = [
    ['Vehicle type', vehicleTypeLabel(v.vehicleType)],
    ['Make', v.make],
    ['Model', v.model],
    ['Variant', v.variant],
    ['Model year', v.modelYear],
    ['Registration year', v.registrationYear],
    ['Kilometres driven', formatKm(v.kilometresDriven)],
    ['Fuel', v.fuelType],
    ['Transmission', v.transmission],
    ['Ownership', ownerLabel(v.ownerCount)],
    ['Condition', v.condition && conditionLabel(v.condition)],
    ['Colour', v.colour],
    ['Registration / RTO', v.registrationLocation],
    ['Listing ref', v.listingCode],
  ].filter(([, val]) => val !== null && val !== undefined && val !== '')

  return (
    <div className="container page">
      <nav className="breadcrumb" aria-label="Breadcrumb">
        <Link to="/">Home</Link> › <Link to="/vehicles">Vehicles</Link> › <span aria-current="page">{v.title}</span>
      </nav>

      <div className="detail-layout">
        <div className="detail-main">
          <ImageGallery images={v.images} title={v.title} />

          <section className="card detail-section">
            <h2>Specifications</h2>
            <dl className="spec-list">
              {specs.map(([k, val]) => (
                <div key={k}>
                  <dt>{k}</dt>
                  <dd>{val}</dd>
                </div>
              ))}
            </dl>
          </section>

          {v.description && (
            <section className="card detail-section">
              <h2>Description</h2>
              <p className="prewrap">{v.description}</p>
            </section>
          )}
        </div>

        <aside className="detail-side">
          <div className="card price-card">
            <div className="price-card-top">
              <StatusBadge status={v.status} />
              <span className="muted small">Ref {v.listingCode}</span>
            </div>
            <h1 className="detail-title">{v.title}</h1>
            <p className="detail-price">{formatPrice(v.price)}</p>
            {v.isNegotiable && <p className="negotiable">Price negotiable</p>}
            {v.status === 'Reserved' && <p className="alert alert-warning">This vehicle is currently reserved. Call us to join the waiting list or see similar vehicles.</p>}
            {v.status === 'Sold' && <p className="alert alert-info">This vehicle has been sold. Call us for similar vehicles.</p>}
            <div className="cta-stack">
              <a className="btn btn-primary btn-lg btn-block" href={telLink(settings.phone)}><PhoneIcon /> Call now · {displayPhone(settings.phone)}</a>
              <a className="btn btn-whatsapp btn-lg btn-block" href={whatsAppLink(settings.whatsAppNumber, waText)} target="_blank" rel="noopener noreferrer"><WhatsAppIcon /> WhatsApp about this vehicle</a>
            </div>
            <div className="seller">
              <strong>{settings.businessName}</strong>
              <span>{settings.ownerName}</span>
              <span className="contact-line small"><MapPinIcon width={16} height={16} /> {settings.address}</span>
            </div>
          </div>

          {v.status !== 'Sold' && (
            <div className="card">
              <h2 className="h3">Send an enquiry</h2>
              <EnquiryForm vehicle={v} />
            </div>
          )}
        </aside>
      </div>

      <div className="mobile-cta-bar">
        <a className="btn btn-primary" href={telLink(settings.phone)}><PhoneIcon /> Call</a>
        <a className="btn btn-whatsapp" href={whatsAppLink(settings.whatsAppNumber, waText)} target="_blank" rel="noopener noreferrer"><WhatsAppIcon /> WhatsApp</a>
      </div>
    </div>
  )
}
