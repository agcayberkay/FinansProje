import { useState, type FormEvent } from 'react'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { ApiError } from '../api/client'
import { useAuth } from '../auth/AuthContext'
import { Field } from '../components/ui'

export function LoginPage() {
  const { session, login } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const from = (location.state as { from?: string } | null)?.from ?? '/customers'

  const [username, setUsername] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string>()
  const [submitting, setSubmitting] = useState(false)

  if (session) return <Navigate to={from} replace />

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    if (!username.trim() || !password) {
      setError('Kullanıcı adı ve şifre zorunludur.')
      return
    }
    setSubmitting(true)
    setError(undefined)
    try {
      await login(username.trim(), password)
      navigate(from, { replace: true })
    } catch (err) {
      setError(err instanceof ApiError && err.status === 429 ? err.message : (err as Error).message)
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <div className="login-page">
      <div className="login-card card">
        <div className="brand login-brand">
          <div className="brand-logo">₺</div>
          <div>
            FinansProje
            <small>Yönetim Paneli</small>
          </div>
        </div>
        <h1>Giriş yap</h1>
        <p className="muted" style={{ marginTop: 4 }}>Devam etmek için hesabınızla giriş yapın.</p>

        <form className="stack" style={{ gap: 14, marginTop: 20 }} onSubmit={submit} noValidate>
          {error && <div className="alert alert-error" role="alert">{error}</div>}
          <Field label="Kullanıcı adı" name="username" value={username} onChange={(e) => setUsername(e.target.value)} autoComplete="username" autoFocus />
          <Field label="Şifre" name="password" type="password" value={password} onChange={(e) => setPassword(e.target.value)} autoComplete="current-password" />
          <button type="submit" className="btn btn-primary" disabled={submitting} style={{ justifyContent: 'center' }}>
            {submitting ? 'Giriş yapılıyor…' : 'Giriş yap'}
          </button>
        </form>
        <p className="muted login-hint">Admin tüm işlemleri yapabilir; Viewer sadece görüntüler.</p>
      </div>
    </div>
  )
}
