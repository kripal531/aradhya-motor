import { useState } from 'react'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { Alert } from '../components/Feedback'
import { Logo } from '../components/Layout'
import { useAuth } from '../context/AuthContext'
import { usePageMeta } from '../utils/usePageMeta'

export default function AdminLoginPage() {
  const { user, login } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const [userName, setUserName] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  usePageMeta({ title: 'Admin sign in', noindex: true })

  if (user) return <Navigate to={location.state?.from || '/admin'} replace />

  async function submit(e) {
    e.preventDefault()
    if (busy) return
    if (!userName.trim() || !password) {
      setError('Enter your username and password.')
      return
    }
    setBusy(true)
    setError('')
    try {
      await login(userName.trim(), password)
      navigate(location.state?.from || '/admin', { replace: true })
    } catch (err) {
      setError(err.message)
      setPassword('')
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="login-page">
      <form className="card login-card form" onSubmit={submit} noValidate>
        <Logo />
        <h1 className="h3">Admin sign in</h1>
        <Alert type="error">{error}</Alert>
        <div className="field">
          <label htmlFor="login-user">Username or email</label>
          <input id="login-user" value={userName} onChange={(e) => setUserName(e.target.value)} autoComplete="username" autoFocus maxLength={200} />
        </div>
        <div className="field">
          <label htmlFor="login-pass">Password</label>
          <input id="login-pass" type="password" value={password} onChange={(e) => setPassword(e.target.value)} autoComplete="current-password" maxLength={200} />
        </div>
        <button className="btn btn-primary btn-block" disabled={busy}>{busy ? 'Signing in…' : 'Sign in'}</button>
      </form>
    </div>
  )
}
