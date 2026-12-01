import { Link } from 'react-router-dom'
import { formatKm, formatPrice, vehicleTypeLabel } from '../utils/format'
import { CarIcon } from './Icons'
import StatusBadge from './StatusBadge'

export function VehiclePhotoPlaceholder() {
  return (
    <div className="photo-placeholder" aria-hidden="true">
      <CarIcon width={72} />
      <span>Photo coming soon</span>
    </div>
  )
}

export default function VehicleCard({ v }) {
  const specs = [v.modelYear, v.fuelType, formatKm(v.kilometresDriven)].filter(Boolean)
  return (
    <article className="vehicle-card">
      <Link to={`/vehicles/${v.slug}`} className="vehicle-card-link" aria-label={`${v.title}, ${formatPrice(v.price)}`}>
        <div className="vehicle-card-media">
          {v.coverImageUrl ? (
            <img src={v.coverImageUrl} alt={v.title} loading="lazy" decoding="async" />
          ) : (
            <VehiclePhotoPlaceholder />
          )}
          <div className="vehicle-card-badges">
            <StatusBadge status={v.status} />
            {v.isFeatured && v.status === 'Available' && <span className="badge badge-featured">Featured</span>}
          </div>
        </div>
        <div className="vehicle-card-body">
          <p className="vehicle-card-type">{vehicleTypeLabel(v.vehicleType)}</p>
          <h3 className="vehicle-card-title">{v.title}</h3>
          <p className="vehicle-card-price">
            {formatPrice(v.price)}
            {v.isNegotiable && <span className="negotiable">Negotiable</span>}
          </p>
          {specs.length > 0 && (
            <ul className="vehicle-card-specs">
              {specs.map((s) => (
                <li key={s}>{s}</li>
              ))}
            </ul>
          )}
        </div>
      </Link>
    </article>
  )
}
