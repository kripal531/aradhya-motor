import { Link } from 'react-router-dom'
import { usePageMeta } from '../utils/usePageMeta'

export default function NotFoundPage({ message = 'The page you are looking for does not exist.' }) {
  usePageMeta({ title: 'Not found', noindex: true })
  return (
    <div className="container page narrow center">
      <h1>Not found</h1>
      <p className="muted">{message}</p>
      <div className="cta-row center">
        <Link className="btn btn-primary" to="/vehicles">Browse available vehicles</Link>
        <Link className="btn btn-outline" to="/">Home</Link>
      </div>
    </div>
  )
}
