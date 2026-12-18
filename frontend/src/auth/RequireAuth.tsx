import { Navigate, Outlet, useLocation } from 'react-router-dom'
import type { Role } from '../domain/roles'
import { useAuth } from './useAuth'

export function RequireAuth({ roles }: { roles?: Role[] }) {
  const { session } = useAuth()
  const location = useLocation()

  if (!session) {
    const next = encodeURIComponent(location.pathname + location.search)
    return <Navigate to={`/admin/login?next=${next}`} replace />
  }
  if (roles && !session.user.roles.some((r) => (roles as string[]).includes(r))) {
    return (
      <div className="page">
        <p className="alert alert-error">No tienes permiso para ver esta sección</p>
      </div>
    )
  }
  return <Outlet />
}
