import { useState, type FormEvent } from 'react'
import { registerUser, updateUser } from '../../api/endpoints'
import { errorMessage } from '../../api/client'
import type { CampaignDto, RoleResponse, UserResponse } from '../../api/types'
import { Modal } from '../../components/Modal'

const EMAIL_RE = /^[^\s@]+@[^\s@]+\.[^\s@]+$/

type Props = {
  user?: UserResponse
  /** Roles que quien edita puede asignar (Admin: todos; Manager: solo Agent). */
  roles: RoleResponse[]
  campaigns: CampaignDto[]
  title: string
  onSaved: () => Promise<unknown>
  onClose: () => void
}

export function UserForm({ user, roles, campaigns, title, onSaved, onClose }: Props) {
  const currentRoleId = user ? roles.find((r) => user.roles.some((ur) => ur.name === r.normalizedName))?.roleId : undefined
  const [name, setName] = useState(user?.name ?? '')
  const [lastName, setLastName] = useState(user?.lastName ?? '')
  const [userName, setUserName] = useState(user?.userName ?? '')
  const [email, setEmail] = useState(user?.email ?? '')
  const [roleId, setRoleId] = useState(currentRoleId ?? (roles.length === 1 ? roles[0].roleId : ''))
  const [isActive, setIsActive] = useState(user?.isActive ?? true)
  const [campaignIds, setCampaignIds] = useState<number[]>(
    (user?.campaigns ?? []).map((c) => c.id).filter((id): id is number => id != null),
  )
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const [tempPassword, setTempPassword] = useState<string | null>(null)

  const toggleCampaign = (id: number) =>
    setCampaignIds((ids) => (ids.includes(id) ? ids.filter((x) => x !== id) : [...ids, id]))

  async function handleSubmit(e: FormEvent) {
    e.preventDefault()
    setError('')
    const clean = { name: name.trim(), lastName: lastName.trim(), userName: userName.trim(), email: email.trim() }
    if (!clean.name || !clean.lastName || !clean.userName || !clean.email || !roleId)
      return setError('Rellena nombre, apellidos, usuario, correo y rol')
    if (!EMAIL_RE.test(clean.email)) return setError('Correo no válido')
    setBusy(true)
    try {
      if (user) {
        await updateUser({ userId: user.userId, roleId, ...clean, isActive, campaignIds })
        await onSaved()
        onClose()
      } else {
        // Alta y campañas en una sola llamada: o se crea todo o no se crea nada.
        const created = await registerUser({
          names: clean.name,
          lastNames: clean.lastName,
          userName: clean.userName,
          email: clean.email,
          roleId,
          campaignIds,
        })
        setTempPassword(created.temporaryPassword)
        await onSaved()
      }
    } catch (err) {
      setError(errorMessage(err))
    } finally {
      setBusy(false)
    }
  }

  if (tempPassword) {
    return (
      <Modal title="Usuario creado" onClose={onClose}>
        <p>
          Entrega esta contraseña temporal a <strong>{userName.trim()}</strong>. Deberá cambiarla al entrar, desde el menú de
          usuario.
        </p>
        <p className="temp-password">
          <code>{tempPassword}</code>
        </p>
        <p className="alert alert-info small">Cópiala ahora: por seguridad no se volverá a mostrar.</p>
        <div className="modal-actions">
          <button className="btn btn-primary" onClick={onClose}>
            Hecho
          </button>
        </div>
      </Modal>
    )
  }

  return (
    <Modal title={title} onClose={onClose} wide>
      <form onSubmit={handleSubmit} noValidate>
        <div className="field-row">
          <div className="field">
            <label htmlFor="u-name">Nombre</label>
            <input id="u-name" value={name} onChange={(e) => setName(e.target.value)} />
          </div>
          <div className="field">
            <label htmlFor="u-last">Apellidos</label>
            <input id="u-last" value={lastName} onChange={(e) => setLastName(e.target.value)} />
          </div>
        </div>
        <div className="field-row">
          <div className="field">
            <label htmlFor="u-user">Usuario</label>
            <input id="u-user" autoComplete="off" value={userName} onChange={(e) => setUserName(e.target.value)} />
          </div>
          <div className="field">
            <label htmlFor="u-email">Correo electrónico</label>
            <input id="u-email" type="email" value={email} onChange={(e) => setEmail(e.target.value)} />
          </div>
        </div>
        <div className="field-row">
          <div className="field">
            <label htmlFor="u-role">Rol</label>
            <select id="u-role" value={roleId} onChange={(e) => setRoleId(e.target.value)} disabled={roles.length === 1}>
              {roles.length > 1 && <option value="">Selecciona…</option>}
              {roles.map((r) => (
                <option key={r.roleId} value={r.roleId}>
                  {r.normalizedName}
                </option>
              ))}
            </select>
          </div>
          {user && (
            <div className="field field-check field-inline">
              <input id="u-active" type="checkbox" checked={isActive} onChange={(e) => setIsActive(e.target.checked)} />
              <label htmlFor="u-active">Activo</label>
            </div>
          )}
        </div>
        <fieldset className="fb-fieldset">
          <legend>Campañas</legend>
          {campaigns.length ? (
            <div className="checkbox-grid">
              {campaigns.map((c) =>
                c.id == null ? null : (
                  <label key={c.id} className="check-pill">
                    <input type="checkbox" checked={campaignIds.includes(c.id)} onChange={() => toggleCampaign(c.id!)} />
                    {c.name}
                  </label>
                ),
              )}
            </div>
          ) : (
            <p className="muted small">Todavía no hay campañas.</p>
          )}
          <p className="muted small">Solo recibe avisos y puede tener leads de las campañas marcadas.</p>
        </fieldset>
        {error && (
          <p className="alert alert-error" role="alert">
            {error}
          </p>
        )}
        <div className="modal-actions">
          <button type="button" className="btn btn-ghost" onClick={onClose}>
            Cancelar
          </button>
          <button type="submit" className="btn btn-primary" disabled={busy}>
            {user ? 'Guardar' : 'Crear'}
          </button>
        </div>
      </form>
    </Modal>
  )
}
