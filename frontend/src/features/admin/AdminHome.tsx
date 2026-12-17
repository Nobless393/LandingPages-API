import { Navigate } from 'react-router-dom'
import { useAuth } from '../../auth/useAuth'
import { menuForRoles } from '../../domain/roles'

/** /admin lleva a la primera sección que el usuario puede ver. */
export function AdminHome() {
  const { session } = useAuth()
  const first = session ? menuForRoles(session.user.roles)[0] : undefined
  if (!first) return <p className="alert alert-error">Tu usuario no tiene ningún rol con acceso al panel.</p>
  return <Navigate to={first.to} replace />
}
