import { errorMessage } from '../api/client'
import { LEAD_STATUS } from '../domain/leadStatus'

export function Loading({ label = 'Cargando…' }: { label?: string }) {
  return (
    <p className="muted" role="status">
      {label}
    </p>
  )
}

export function ErrorMessage({ error, onRetry }: { error: unknown; onRetry?: () => void }) {
  return (
    <div className="alert alert-error" role="alert">
      {errorMessage(error)}
      {onRetry && (
        <button className="btn btn-link" onClick={onRetry}>
          Reintentar
        </button>
      )}
    </div>
  )
}

export function Badge({ tone, children }: { tone: 'ok' | 'off' | 'info' | 'warn'; children: React.ReactNode }) {
  return <span className={`badge badge-${tone}`}>{children}</span>
}

/** Estado de un lead con su color propio (clases .status-1 … .status-8). */
export function StatusPill({ id, name }: { id: number; name?: string }) {
  return (
    <span className={`status status-${id in LEAD_STATUS ? id : 1}`}>{name || LEAD_STATUS[id] || `Estado ${id}`}</span>
  )
}

export const STATUS_COLOR = (id: number) => `var(--s${id in LEAD_STATUS ? id : 1})`
