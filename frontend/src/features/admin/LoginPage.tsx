import { useState, type FormEvent } from 'react'
import { Navigate, useNavigate, useSearchParams } from 'react-router-dom'
import { ApiError, errorMessage } from '../../api/client'
import { useAuth } from '../../auth/useAuth'
import { menuForRoles } from '../../domain/roles'

function safeNext(next: string | null): string | null {
  // Solo rutas internas del panel: evita redirecciones abiertas.
  return next && next.startsWith('/admin') && !next.startsWith('//') ? next : null
}

function loginError(err: unknown): string {
  if (err instanceof ApiError && err.status === 401) return 'Usuario o contraseña incorrectos'
  return errorMessage(err)
}

export function LoginPage() {
  const { session, login } = useAuth()
  const navigate = useNavigate()
  const [params] = useSearchParams()
  const [userName, setUserName] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  const target = (roles: string[]) => safeNext(params.get('next')) ?? menuForRoles(roles)[0]?.to ?? '/admin'

  if (session && !busy) return <Navigate to={target(session.user.roles)} replace />

  async function handleSubmit(e: FormEvent) {
    e.preventDefault()
    if (!userName.trim() || !password) {
      setError('Escribe tu usuario y tu contraseña')
      return
    }
    setBusy(true)
    setError('')
    try {
      const s = await login(userName.trim(), password)
      navigate(target(s.user.roles), { replace: true })
    } catch (err) {
      setError(loginError(err))
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="login-shell">
      <form className="login-card" onSubmit={handleSubmit} noValidate>
        <h1>LandingPages</h1>
        <p className="muted">Panel de gestión</p>
        <div className="field">
          <label htmlFor="login-user">Usuario</label>
          <input id="login-user" autoComplete="username" value={userName} onChange={(e) => setUserName(e.target.value)} />
        </div>
        <div className="field">
          <label htmlFor="login-pass">Contraseña</label>
          <input
            id="login-pass"
            type="password"
            autoComplete="current-password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
          />
        </div>
        {error && (
          <p className="alert alert-error" role="alert">
            {error}
          </p>
        )}
        <button className="btn btn-primary btn-block" type="submit" disabled={busy}>
          {busy ? 'Entrando…' : 'Entrar'}
        </button>
      </form>
    </div>
  )
}
