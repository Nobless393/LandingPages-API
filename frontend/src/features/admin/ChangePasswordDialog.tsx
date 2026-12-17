import { useState, type FormEvent } from 'react'
import { changePassword } from '../../api/endpoints'
import { errorMessage } from '../../api/client'
import { Modal } from '../../components/Modal'

export function ChangePasswordDialog({ onClose }: { onClose: () => void }) {
  const [current, setCurrent] = useState('')
  const [next, setNext] = useState('')
  const [repeat, setRepeat] = useState('')
  const [error, setError] = useState('')
  const [done, setDone] = useState(false)
  const [busy, setBusy] = useState(false)

  async function handleSubmit(e: FormEvent) {
    e.preventDefault()
    if (!current || !next) return setError('Rellena todos los campos')
    if (next !== repeat) return setError('Las contraseñas no coinciden')
    setBusy(true)
    setError('')
    try {
      await changePassword(current, next)
      setDone(true)
    } catch (err) {
      setError(errorMessage(err))
    } finally {
      setBusy(false)
    }
  }

  return (
    <Modal title="Cambiar contraseña" onClose={onClose}>
      {done ? (
        <>
          <p className="alert alert-ok" role="status">Contraseña actualizada</p>
          <div className="modal-actions">
            <button className="btn btn-primary" onClick={onClose}>Cerrar</button>
          </div>
        </>
      ) : (
        <form onSubmit={handleSubmit} noValidate>
          <div className="field">
            <label htmlFor="cp-current">Contraseña actual</label>
            <input id="cp-current" type="password" autoComplete="current-password" value={current} onChange={(e) => setCurrent(e.target.value)} />
          </div>
          <div className="field">
            <label htmlFor="cp-new">Nueva contraseña</label>
            <input id="cp-new" type="password" autoComplete="new-password" value={next} onChange={(e) => setNext(e.target.value)} />
          </div>
          <div className="field">
            <label htmlFor="cp-repeat">Repite la nueva contraseña</label>
            <input id="cp-repeat" type="password" autoComplete="new-password" value={repeat} onChange={(e) => setRepeat(e.target.value)} />
          </div>
          {error && <p className="alert alert-error" role="alert">{error}</p>}
          <div className="modal-actions">
            <button type="button" className="btn btn-ghost" onClick={onClose}>Cancelar</button>
            <button type="submit" className="btn btn-primary" disabled={busy}>Guardar</button>
          </div>
        </form>
      )}
    </Modal>
  )
}
