const inr = new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR', maximumFractionDigits: 0 })
const num = new Intl.NumberFormat('en-IN')

export const formatPrice = (v) => (v === null || v === undefined ? '' : inr.format(v))
export const formatKm = (v) => (v === null || v === undefined ? null : `${num.format(v)} km`)
export const formatDate = (iso) =>
  iso ? new Date(iso).toLocaleDateString('en-IN', { day: 'numeric', month: 'short', year: 'numeric' }) : ''
export const formatDateTime = (iso) =>
  iso
    ? new Date(iso).toLocaleString('en-IN', { day: 'numeric', month: 'short', year: 'numeric', hour: 'numeric', minute: '2-digit' })
    : ''

export const VEHICLE_TYPES = [
  { value: 'Auto', label: 'Auto' },
  { value: 'ThreeWheeler', label: 'Three-wheeler' },
  { value: 'Other', label: 'Other' },
]
export const FUEL_TYPES = ['Petrol', 'Diesel', 'CNG', 'LPG', 'Electric', 'Other']
export const TRANSMISSIONS = ['Manual', 'Automatic']
export const CONDITIONS = [
  { value: 'Excellent', label: 'Excellent' },
  { value: 'Good', label: 'Good' },
  { value: 'Fair', label: 'Fair' },
  { value: 'NeedsWork', label: 'Needs work' },
]
export const STATUSES = ['Draft', 'Available', 'Reserved', 'Sold']

const labelOf = (list, v) => list.find((x) => x.value === v)?.label ?? v
export const vehicleTypeLabel = (v) => labelOf(VEHICLE_TYPES, v)
export const conditionLabel = (v) => labelOf(CONDITIONS, v)

export const ownerLabel = (n) => {
  if (n === null || n === undefined) return null
  if (n === 0) return 'New / unregistered'
  const s = ['th', 'st', 'nd', 'rd'][n % 100 > 10 && n % 100 < 14 ? 0 : n % 10] ?? 'th'
  return `${n}${s} owner`
}

/** wa.me needs the number with country code and digits only. */
export function whatsAppLink(number, text) {
  let digits = String(number || '').replace(/\D/g, '')
  if (digits.length === 10) digits = '91' + digits
  return `https://wa.me/${digits}${text ? `?text=${encodeURIComponent(text)}` : ''}`
}
export const telLink = (phone) => `tel:+91${String(phone || '').replace(/\D/g, '').slice(-10)}`
export const displayPhone = (phone) => {
  const d = String(phone || '').replace(/\D/g, '').slice(-10)
  return d.length === 10 ? `+91 ${d.slice(0, 5)} ${d.slice(5)}` : phone
}

export function vehicleSubtitle(v) {
  return [v.modelYear, v.fuelType, formatKm(v.kilometresDriven)].filter(Boolean).join(' · ')
}
