import { useState, type FormEvent } from 'react'
import { Navigate, useNavigate, useSearchParams } from 'react-router-dom'
import { ApiError, errorMessage } from '../../api/client'
import { useAuth } from '../../auth/useAuth'
import { menuForRoles } from '../../domain/roles'
import { DEMO_PASSWORD, DEMO_USERS, SHOW_DEMO_HINTS } from '../../domain/demo'
import { Brand } from '../../components/Brand'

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
      <aside className="login-side">
        <Brand className="login-brand" />
        <div>
          <h2>Capta, reparte y cierra leads desde un solo panel.</h2>
          <p>
            Crea landings con su formulario, recibe los contactos al momento y sigue cada lead por su embudo de ventas,
            con permisos distintos para managers, diseñadores y asesores.
          </p>
        </div>
        <p className="small">API en .NET 8 con Clean Architecture y frontend en React con TypeScript.</p>
      </aside>

      <main className="login-main">
        <form className="login-card" onSubmit={handleSubmit} noValidate>
          <h1>Entrar al panel</h1>
          <p className="muted">Usa tu usuario y contraseña de LandingPages.</p>
          <div className="field">
            <label htmlFor="login-user">Usuario</label>
            <input
              id="login-user"
              autoComplete="username"
              value={userName}
              onChange={(e) => setUserName(e.target.value)}
            />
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

          {SHOW_DEMO_HINTS && (
            <section className="login-demo" aria-label="Usuarios de ejemplo">
              <h2>¿Arrancaste la API con datos de ejemplo?</h2>
              <p>
                Pulsa un usuario para rellenar el formulario. Contraseña: <code>{DEMO_PASSWORD}</code>
              </p>
              <div className="login-demo-list">
                {DEMO_USERS.map((u) => (
                  <button
                    key={u.userName}
                    type="button"
                    onClick={() => {
                      setUserName(u.userName)
                      setPassword(DEMO_PASSWORD)
                      setError('')
                    }}
                  >
                    {u.userName}
                    <span className="role">{u.role}</span>
                  </button>
                ))}
              </div>
            </section>
          )}
        </form>
      </main>
    </div>
  )
}
