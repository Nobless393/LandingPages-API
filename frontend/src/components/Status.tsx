import { errorMessage } from '../api/client'

export function Loading({ label = 'Cargando…' }: { label?: string }) {
  return <p className="muted" role="status">{label}</p>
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
