import { useState, type FormEvent } from 'react'
import { Link, useParams } from 'react-router-dom'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { addLeadHistory, assignLead, getLeadById, getLeadHistory, getUsers } from '../../api/endpoints'
import { ApiError, errorMessage } from '../../api/client'
import type { LeadTempDto, UserResponse } from '../../api/types'
import { useAuth } from '../../auth/useAuth'
import { can } from '../../domain/roles'
import { LEAD_STATUS, allowedNextStatuses, isClosed } from '../../domain/leadStatus'
import { parseResponseData } from '../../domain/formSchema'
import { Mail, Phone } from 'lucide-react'
import { ErrorMessage, Loading, STATUS_COLOR, StatusPill } from '../../components/Status'
import { Avatar } from '../../components/Brand'
import { formatDate, leadContacts, leadSummary, userLabel } from './leadUtils'

function HandleLeadForm({ lead, onDone }: { lead: LeadTempDto; onDone: () => Promise<unknown> }) {
  const [status, setStatus] = useState('')
  const [description, setDescription] = useState('')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const options = allowedNextStatuses(lead.mangementLeadId)

  async function handleSubmit(e: FormEvent) {
    e.preventDefault()
    setError('')
    if (!status) return setError('Elige el nuevo estado')
    if (!description.trim()) return setError('Describe la gestión realizada')
    setBusy(true)
    try {
      await addLeadHistory({
        leadId: lead.leadId,
        managementLeadId: Number(status),
        description: description.trim(),
      })
      setStatus('')
      setDescription('')
      await onDone()
    } catch (err) {
      setError(errorMessage(err))
    } finally {
      setBusy(false)
    }
  }

  return (
    <form className="card" onSubmit={handleSubmit} noValidate>
      <h2>Registrar gestión</h2>
      <div className="field">
        <label htmlFor="h-status">Nuevo estado</label>
        <select id="h-status" value={status} onChange={(e) => setStatus(e.target.value)}>
          <option value="">Selecciona…</option>
          {options.map((id) => (
            <option key={id} value={id}>
              {LEAD_STATUS[id]}
            </option>
          ))}
        </select>
      </div>
      <div className="field">
        <label htmlFor="h-desc">Descripción</label>
        <textarea id="h-desc" rows={3} value={description} onChange={(e) => setDescription(e.target.value)} />
      </div>
      {error && (
        <p className="alert alert-error" role="alert">
          {error}
        </p>
      )}
      <button className="btn btn-primary" type="submit" disabled={busy}>
        Registrar gestión
      </button>
    </form>
  )
}

function AssignForm({
  lead,
  users,
  onDone,
}: {
  lead: LeadTempDto
  users: UserResponse[]
  onDone: () => Promise<unknown>
}) {
  const [userId, setUserId] = useState(lead.assignedTo ?? '')
  const [msg, setMsg] = useState<{ ok: boolean; text: string } | null>(null)
  const [busy, setBusy] = useState(false)
  // La API solo deja asignar a usuarios activos que trabajan en la campaña del lead.
  const candidates = users.filter(
    (u) => u.isActive && (!lead.campaign || u.campaigns.some((c) => c.id === lead.campaign!.id)),
  )

  async function handleSubmit(e: FormEvent) {
    e.preventDefault()
    if (!userId) return setMsg({ ok: false, text: 'Elige un asesor' })
    setBusy(true)
    setMsg(null)
    try {
      await assignLead({ leadId: lead.leadId, userId })
      setMsg({ ok: true, text: 'Asesor asignado' })
      await onDone()
    } catch (err) {
      setMsg({ ok: false, text: errorMessage(err) })
    } finally {
      setBusy(false)
    }
  }

  return (
    <form className="card" onSubmit={handleSubmit} noValidate>
      <h2>Asignación</h2>
      <div className="field">
        <label htmlFor="a-user">Asesor asignado</label>
        <select id="a-user" value={userId} onChange={(e) => setUserId(e.target.value)}>
          <option value="">Sin asignar</option>
          {candidates.map((u) => (
            <option key={u.userId} value={u.userId}>
              {userLabel(u)}
            </option>
          ))}
        </select>
        {!candidates.length && <p className="muted small">No hay usuarios activos asignados a esta campaña.</p>}
      </div>
      {msg && (
        <p className={`alert ${msg.ok ? 'alert-ok' : 'alert-error'}`} role="status">
          {msg.text}
        </p>
      )}
      <button className="btn btn-primary" type="submit" disabled={busy}>
        Asignar
      </button>
    </form>
  )
}

export function LeadDetailPage() {
  const { leadId = '' } = useParams()
  const { session } = useAuth()
  const roles = session?.user.roles ?? []
  const canAssign = can(roles, 'assignLeads')
  const qc = useQueryClient()

  const lead = useQuery({
    queryKey: ['lead', leadId],
    queryFn: () => getLeadById(leadId),
  })
  const history = useQuery({
    queryKey: ['lead-history', leadId],
    queryFn: () => getLeadHistory(leadId),
    enabled: lead.isSuccess,
  })
  const users = useQuery({
    queryKey: ['users'],
    queryFn: getUsers,
    enabled: canAssign,
  })

  const refresh = () =>
    Promise.all([
      qc.invalidateQueries({ queryKey: ['lead', leadId] }),
      qc.invalidateQueries({ queryKey: ['lead-history', leadId] }),
      qc.invalidateQueries({ queryKey: ['leads'] }),
    ])

  if (lead.isLoading) return <Loading />
  if (lead.isError) {
    const status = lead.error instanceof ApiError ? lead.error.status : null
    return (
      <section>
        <Link className="btn btn-ghost" to="/admin/leads">
          Volver
        </Link>
        {status === 403 ? (
          <p className="alert alert-error" role="alert">
            No tienes acceso a este lead
          </p>
        ) : status === 404 ? (
          <p className="alert alert-error" role="alert">
            Lead no encontrado
          </p>
        ) : (
          <ErrorMessage error={lead.error} onRetry={() => lead.refetch()} />
        )}
      </section>
    )
  }

  const l = lead.data!
  const data = parseResponseData(l.responseDataJson)
  const summary = leadSummary(l.responseDataJson)
  const contacts = leadContacts(l.responseDataJson)
  const sortedHistory = [...(history.data ?? [])].sort(
    (a, b) => new Date(b.lastModified ?? 0).getTime() - new Date(a.lastModified ?? 0).getTime(),
  )

  return (
    <section>
      <div className="page-head">
        <div>
          <Link className="muted small" to="/admin/leads">
            ← Volver a leads
          </Link>
          <div className="person" style={{ marginTop: '0.6rem' }}>
            <Avatar name={summary.name} large />
            <div>
              <h1>{summary.name}</h1>
              <p className="muted" style={{ margin: 0 }}>
                {l.campaign?.name ?? 'Sin campaña'}
                {l.landing?.templateName ? ` · ${l.landing.templateName}` : ''}
              </p>
            </div>
          </div>
          {(contacts.email || contacts.phone) && (
            <div className="contact-actions">
              {contacts.email && (
                <a className="btn btn-small" href={`mailto:${contacts.email}`}>
                  <Mail size={15} aria-hidden="true" /> Escribir correo
                </a>
              )}
              {contacts.phone && (
                <a className="btn btn-small" href={`tel:${contacts.phone.replace(/[^\d+]/g, '')}`}>
                  <Phone size={15} aria-hidden="true" /> Llamar
                </a>
              )}
            </div>
          )}
        </div>
        <StatusPill id={l.mangementLeadId} name={l.managementName} />
      </div>

      <div className="detail-grid">
        <div className="stack">
          <div className="card">
            <h2>Datos del formulario</h2>
            {data.kind === 'object' ? (
              <dl className="kv">
                {data.entries.map(([k, v]) => (
                  <div key={k}>
                    <dt>{k}</dt>
                    <dd>{v || <span className="muted">—</span>}</dd>
                  </div>
                ))}
              </dl>
            ) : (
              <pre className="raw">{data.text}</pre>
            )}
          </div>

          <div className="card">
            <h2>Historial</h2>
            {history.isLoading ? (
              <Loading />
            ) : history.isError ? (
              <ErrorMessage error={history.error} onRetry={() => history.refetch()} />
            ) : !sortedHistory.length ? (
              <p className="muted">Todavía no hay gestiones registradas.</p>
            ) : (
              <ol className="timeline" aria-label="Historial">
                {sortedHistory.map((h) => (
                  <li
                    key={h.id}
                    style={{
                      ['--tl' as string]: STATUS_COLOR(h.managementLeadId),
                    }}
                  >
                    <div className="timeline-head">
                      <strong>{LEAD_STATUS[h.managementLeadId] ?? `Estado ${h.managementLeadId}`}</strong>
                      <span className="muted small">{formatDate(h.lastModified)}</span>
                    </div>
                    <p>{h.description}</p>
                  </li>
                ))}
              </ol>
            )}
          </div>
        </div>

        <div className="stack">
          {isClosed(l.mangementLeadId) ? (
            <p className="alert alert-info">Este lead está cerrado</p>
          ) : (
            <HandleLeadForm key={l.mangementLeadId} lead={l} onDone={refresh} />
          )}
          {canAssign &&
            (users.isError ? (
              <ErrorMessage error={users.error} />
            ) : (
              <AssignForm lead={l} users={users.data ?? []} onDone={refresh} />
            ))}
        </div>
      </div>
    </section>
  )
}
