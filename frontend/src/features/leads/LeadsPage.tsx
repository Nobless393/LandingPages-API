import { useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { getLeads, getLeadsAssignedTo, getUsers } from '../../api/endpoints'
import type { LeadListItem } from '../../api/types'
import { useAuth } from '../../auth/useAuth'
import { can } from '../../domain/roles'
import { LEAD_STATUS } from '../../domain/leadStatus'
import { ErrorMessage, Loading, StatusPill } from '../../components/Status'
import { Avatar } from '../../components/Brand'
import { leadSummary, userLabel } from './leadUtils'
import { Pipeline } from './Pipeline'

export function LeadsPage() {
  const { session } = useAuth()
  const roles = session?.user.roles ?? []
  const userId = session?.user.userId ?? ''
  const all = can(roles, 'viewAllLeads')

  const leads = useQuery<LeadListItem[]>({
    queryKey: ['leads', all ? 'all' : userId],
    queryFn: () => (all ? getLeads() : getLeadsAssignedTo(userId)),
  })
  const users = useQuery({
    queryKey: ['users'],
    queryFn: getUsers,
    enabled: all,
  })

  const [status, setStatus] = useState('')
  const [campaign, setCampaign] = useState('')
  const [assignment, setAssignment] = useState('')
  const [search, setSearch] = useState('')

  const userNames = useMemo(() => new Map((users.data ?? []).map((u) => [u.userId, userLabel(u)])), [users.data])
  const campaigns = useMemo(() => {
    const m = new Map<number, string>()
    leads.data?.forEach((l) => l.campaign && m.set(l.campaign.id, l.campaign.name))
    return [...m.entries()]
  }, [leads.data])

  // El embudo cuenta con los demás filtros aplicados, pero sin el de estado (para poder cambiarlo).
  const statusCounts = useMemo(() => {
    const q = search.trim().toLowerCase()
    const counts: Record<number, number> = {}
    for (const l of leads.data ?? []) {
      if (campaign && l.campaign?.id !== Number(campaign)) continue
      if (assignment === 'unassigned' && l.assignedTo) continue
      if (assignment === 'assigned' && !l.assignedTo) continue
      if (q) {
        const s = leadSummary(l.responseDataJson)
        if (!`${s.name} ${s.contact}`.toLowerCase().includes(q)) continue
      }
      counts[l.mangementLeadId] = (counts[l.mangementLeadId] ?? 0) + 1
    }
    return counts
  }, [leads.data, campaign, assignment, search])

  const rows = useMemo(() => {
    const q = search.trim().toLowerCase()
    return (leads.data ?? [])
      .map((l) => ({ lead: l, summary: leadSummary(l.responseDataJson) }))
      .filter(({ lead, summary }) => {
        if (status && lead.mangementLeadId !== Number(status)) return false
        if (campaign && lead.campaign?.id !== Number(campaign)) return false
        if (assignment === 'unassigned' && lead.assignedTo) return false
        if (assignment === 'assigned' && !lead.assignedTo) return false
        if (q && !`${summary.name} ${summary.contact}`.toLowerCase().includes(q)) return false
        return true
      })
  }, [leads.data, status, campaign, assignment, search])

  return (
    <section>
      <div className="page-head">
        <div>
          <h1>{all ? 'Leads' : 'Mis leads'}</h1>
          <p className="sub">
            {all
              ? 'Contactos que llegan desde las landings. Asígnalos a un asesor y sigue su avance.'
              : 'Los contactos que tienes asignados. Registra cada gestión para avanzar su estado.'}
          </p>
        </div>
        <span className="muted num">{leads.data ? `${rows.length} de ${leads.data.length}` : ''}</span>
      </div>

      {!!leads.data?.length && <Pipeline counts={statusCounts} selected={status} onSelect={setStatus} />}

      <div className="filters card">
        <div className="field">
          <label htmlFor="f-search">Buscar</label>
          <input
            id="f-search"
            placeholder="Nombre, correo o teléfono"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
          />
        </div>
        <div className="field">
          <label htmlFor="f-status">Estado</label>
          <select id="f-status" value={status} onChange={(e) => setStatus(e.target.value)}>
            <option value="">Todos</option>
            {Object.entries(LEAD_STATUS).map(([id, name]) => (
              <option key={id} value={id}>
                {name}
              </option>
            ))}
          </select>
        </div>
        <div className="field">
          <label htmlFor="f-campaign">Campaña</label>
          <select id="f-campaign" value={campaign} onChange={(e) => setCampaign(e.target.value)}>
            <option value="">Todas</option>
            {campaigns.map(([id, name]) => (
              <option key={id} value={id}>
                {name}
              </option>
            ))}
          </select>
        </div>
        {all && (
          <div className="field">
            <label htmlFor="f-assign">Asignación</label>
            <select id="f-assign" value={assignment} onChange={(e) => setAssignment(e.target.value)}>
              <option value="">Todos</option>
              <option value="unassigned">Sin asignar</option>
              <option value="assigned">Asignados</option>
            </select>
          </div>
        )}
      </div>

      {leads.isLoading ? (
        <Loading />
      ) : leads.isError ? (
        <ErrorMessage error={leads.error} onRetry={() => leads.refetch()} />
      ) : !leads.data?.length ? (
        <div className="empty">
          <strong>{all ? 'Todavía no ha llegado ningún lead.' : 'No tienes leads asignados.'}</strong>
          {all
            ? 'Publica una landing y rellena su formulario para ver aquí el primero.'
            : 'Cuando un manager te asigne un lead aparecerá aquí.'}
        </div>
      ) : !rows.length ? (
        <p className="empty">Ningún lead coincide con los filtros.</p>
      ) : (
        <table className="table">
          <thead>
            <tr>
              <th>Contacto</th>
              <th>Campaña</th>
              <th>Estado</th>
              {all && <th>Asesor</th>}
              <th className="actions-col"></th>
            </tr>
          </thead>
          <tbody>
            {rows.map(({ lead, summary }) => (
              <tr key={lead.leadId}>
                <td>
                  <div className="person">
                    <Avatar name={summary.name} />
                    <div>
                      <strong>{summary.name}</strong>
                      {summary.contact && <div className="muted small">{summary.contact}</div>}
                    </div>
                  </div>
                </td>
                <td>{lead.campaign?.name ?? '—'}</td>
                <td>
                  <StatusPill id={lead.mangementLeadId} name={lead.managementName} />
                </td>
                {all && (
                  <td>
                    {lead.assignedTo ? (
                      (userNames.get(lead.assignedTo) ?? 'Asesor')
                    ) : (
                      <span className="muted">Sin asignar</span>
                    )}
                  </td>
                )}
                <td className="actions-col">
                  <Link className="btn btn-small" to={`/admin/leads/${lead.leadId}`}>
                    Ver
                  </Link>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </section>
  )
}
