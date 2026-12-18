import { useMemo, useState } from 'react'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { getCampaigns, getRoles, getUsers } from '../../api/endpoints'
import type { UserResponse } from '../../api/types'
import { useAuth } from '../../auth/useAuth'
import { assignableRoles, canEditUser } from '../../domain/roles'
import { Badge, ErrorMessage, Loading } from '../../components/Status'
import { UserForm } from './UserForm'

const fullName = (u: UserResponse) => `${u.name} ${u.lastName}`.trim() || u.userName

export function UsersPage() {
  const { session } = useAuth()
  const myRoles = useMemo(() => session?.user.roles ?? [], [session])
  const isAdmin = myRoles.includes('Admin')
  const qc = useQueryClient()

  const users = useQuery({ queryKey: ['users'], queryFn: getUsers })
  const roles = useQuery({ queryKey: ['roles'], queryFn: getRoles })
  const campaigns = useQuery({
    queryKey: ['campaigns'],
    queryFn: getCampaigns,
  })
  const [editing, setEditing] = useState<UserResponse | 'new' | null>(null)
  const [roleFilter, setRoleFilter] = useState('')

  const allowedRoles = useMemo(() => assignableRoles(myRoles, roles.data ?? []), [myRoles, roles.data])

  // El Manager solo ve y gestiona asesores; el Admin ve a todos.
  const visible = useMemo(
    () =>
      (users.data ?? [])
        .filter((u) =>
          canEditUser(
            myRoles,
            u.roles.map((r) => r.name),
          ),
        )
        .filter((u) => !roleFilter || u.roles.some((r) => r.name === roleFilter))
        .sort((a, b) => fullName(a).localeCompare(fullName(b), 'es')),
    [users.data, myRoles, roleFilter],
  )

  const title = isAdmin ? 'Usuarios' : 'Asesores'
  const newLabel = isAdmin ? 'Nuevo usuario' : 'Nuevo asesor'

  return (
    <section>
      <div className="page-head">
        <h1>{title}</h1>
        <button className="btn btn-primary" onClick={() => setEditing('new')} disabled={!allowedRoles.length}>
          {newLabel}
        </button>
      </div>
      <p className="muted">
        {isAdmin
          ? 'Crea usuarios de cualquier rol, asígnales campañas y actívalos o desactívalos.'
          : 'Como manager puedes dar de alta a tus asesores (rol Agent) y asignarles campañas. Después les repartes los leads.'}
      </p>

      {isAdmin && (
        <div className="filters card filters-compact">
          <div className="field">
            <label htmlFor="u-filter">Rol</label>
            <select id="u-filter" value={roleFilter} onChange={(e) => setRoleFilter(e.target.value)}>
              <option value="">Todos</option>
              {(roles.data ?? []).map((r) => (
                <option key={r.roleId} value={r.normalizedName}>
                  {r.normalizedName}
                </option>
              ))}
            </select>
          </div>
        </div>
      )}

      {roles.isError && <ErrorMessage error={roles.error} onRetry={() => roles.refetch()} />}
      {campaigns.isError && <ErrorMessage error={campaigns.error} onRetry={() => campaigns.refetch()} />}

      {users.isLoading ? (
        <Loading />
      ) : users.isError ? (
        <ErrorMessage error={users.error} onRetry={() => users.refetch()} />
      ) : visible.length ? (
        <table className="table">
          <thead>
            <tr>
              <th>Nombre</th>
              <th>Rol</th>
              <th>Campañas</th>
              <th>Estado</th>
              <th className="actions-col"></th>
            </tr>
          </thead>
          <tbody>
            {visible.map((u) => (
              <tr key={u.userId}>
                <td>
                  <strong>{fullName(u)}</strong>
                  <div className="muted small">
                    {u.userName} · {u.email}
                  </div>
                </td>
                <td>{u.roles.map((r) => r.name).join(', ')}</td>
                <td>
                  {u.campaigns.length ? u.campaigns.map((c) => c.name).join(', ') : <span className="muted">—</span>}
                </td>
                <td>{u.isActive ? <Badge tone="ok">Activo</Badge> : <Badge tone="off">Inactivo</Badge>}</td>
                <td className="actions-col">
                  <button className="btn btn-small" aria-label={`Editar ${fullName(u)}`} onClick={() => setEditing(u)}>
                    Editar
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      ) : (
        <div className="empty">
          <strong>{isAdmin ? 'No hay usuarios con ese filtro.' : 'Todavía no tienes asesores.'}</strong>
          {isAdmin
            ? 'Cambia el filtro o crea un usuario nuevo.'
            : 'Crea un asesor y asígnale campañas para repartirle leads.'}
        </div>
      )}

      {editing && (
        <UserForm
          key={editing === 'new' ? 'new' : editing.userId}
          user={editing === 'new' ? undefined : editing}
          roles={allowedRoles}
          campaigns={campaigns.data ?? []}
          title={editing === 'new' ? newLabel : `Editar ${fullName(editing)}`}
          onSaved={() => qc.invalidateQueries({ queryKey: ['users'] })}
          onClose={() => setEditing(null)}
        />
      )}
    </section>
  )
}
