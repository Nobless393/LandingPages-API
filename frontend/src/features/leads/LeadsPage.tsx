import { useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { getLeads, getLeadsAssignedTo, getUsers } from '../../api/endpoints'
import type { LeadListItem } from '../../api/types'
import { useAuth } from '../../auth/useAuth'
import { can } from '../../domain/roles'
import { LEAD_STATUS } from '../../domain/leadStatus'
import { Badge, ErrorMessage, Loading } from '../../components/Status'
import { leadSummary, userLabel } from './leadUtils'

export function StatusBadge({ id, name }: { id: number; name?: string }) {
  const tone = id === 6 ? 'ok' : id === 7 ? 'off' : id === 1 ? 'info' : 'warn'
  return <Badge tone={tone}>{name || LEAD_STATUS[id] || `Estado ${id}`}</Badge>
}

export function LeadsPage() {
  const { session } = useAuth()
  const roles = session?.user.roles ?? []
  const userId = session?.user.userId ?? ''
  const all = can(roles, 'viewAllLeads')

  const leads = useQuery<LeadListItem[]>({
    queryKey: ['leads', all ? 'all' : userId],
    queryFn: () => (all ? getLeads() : getLeadsAssignedTo(userId)),
  })
  const users = useQuery({ queryKey: ['users'], queryFn: getUsers, enabled: all })

  const [status, setStatus] = useState('')
  const [campaign, setCampaign] = useState('')
  const [assignment, setAssignment] = useState('')
  const [search, setSearch] = useState('')

  const userNames = useMemo(
    () => new Map((users.data ?? []).map((u) => [u.userId, userLabel(u)])),
    [users.data],
  )
  const campaigns = useMemo(() => {
    const m = new Map<number, string>()
    leads.data?.forEach((l) => l.campaign && m.set(l.campaign.id, l.campaign.name))
    return [...m.entries()]
  }, [leads.data])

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
        <h1>{all ? 'Leads' : 'Mis leads'}</h1>
        <span className="muted">{leads.data ? `${rows.length} de ${leads.data.length}` : ''}</span>
      </div>

      <div className="filters card">
        <div className="field">
          <label htmlFor="f-search">Buscar</label>
          <input id="f-search" placeholder="Nombre, correo o teléfono" value={search} onChange={(e) => setSearch(e.target.value)} />
        </div>
        <div className="field">
          <label htmlFor="f-status">Estado</label>
          <select id="f-status" value={status} onChange={(e) => setStatus(e.target.value)}>
            <option value="">Todos</option>
            {Object.entries(LEAD_STATUS).map(([id, name]) => (
              <option key={id} value={id}>{name}</option>
            ))}
          </select>
        </div>
        <div className="field">
          <label htmlFor="f-campaign">Campaña</label>
          <select id="f-campaign" value={campaign} onChange={(e) => setCampaign(e.target.value)}>
            <option value="">Todas</option>
            {campaigns.map(([id, name]) => (
              <option key={id} value={id}>{name}</option>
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
        <p className="empty">{all ? 'Todavía no ha llegado ningún lead.' : 'No tienes leads asignados.'}</p>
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
                  <strong>{summary.name}</strong>
                  {summary.contact && <div className="muted small">{summary.contact}</div>}
                </td>
                <td>{lead.campaign?.name ?? '—'}</td>
                <td><StatusBadge id={lead.mangementLeadId} name={lead.managementName} /></td>
                {all && (
                  <td>
                    {lead.assignedTo ? (
                      userNames.get(lead.assignedTo) ?? 'Asesor'
                    ) : (
                      <span className="muted">Sin asignar</span>
                    )}
                  </td>
                )}
                <td className="actions-col">
                  <Link className="btn btn-small" to={`/admin/leads/${lead.leadId}`}>Ver</Link>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </section>
  )
}
