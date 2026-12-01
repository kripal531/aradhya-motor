export default function StatusBadge({ status, archived }) {
  if (archived) return <span className="badge badge-archived">Archived</span>
  const label = { Available: 'Available', Reserved: 'Reserved', Sold: 'Sold', Draft: 'Draft' }[status] ?? status
  return <span className={`badge badge-${String(status).toLowerCase()}`}>{label}</span>
}
