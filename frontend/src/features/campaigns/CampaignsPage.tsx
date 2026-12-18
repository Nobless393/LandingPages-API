import { useState } from 'react'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { addCampaign, deleteCampaign, getCampaigns, getProducts, updateCampaign } from '../../api/endpoints'
import { errorMessage } from '../../api/client'
import type { CampaignDto, CampaignRequest } from '../../api/types'
import { ConfirmDialog } from '../../components/Modal'
import { Badge, ErrorMessage, Loading } from '../../components/Status'
import { CampaignForm } from './CampaignForm'

export function CampaignsPage() {
  const qc = useQueryClient()
  const campaigns = useQuery({
    queryKey: ['campaigns'],
    queryFn: getCampaigns,
  })
  const products = useQuery({ queryKey: ['products'], queryFn: getProducts })
  const [editing, setEditing] = useState<CampaignDto | 'new' | null>(null)
  const [deleting, setDeleting] = useState<CampaignDto | null>(null)
  const [deleteError, setDeleteError] = useState('')
  const [deleteBusy, setDeleteBusy] = useState(false)

  const refresh = () => qc.invalidateQueries({ queryKey: ['campaigns'] })

  async function save(req: CampaignRequest) {
    if (editing && editing !== 'new' && editing.id != null) await updateCampaign(editing.id, req)
    else await addCampaign(req)
    await refresh()
  }

  async function confirmDelete() {
    if (!deleting?.id) return
    setDeleteBusy(true)
    setDeleteError('')
    try {
      await deleteCampaign(deleting.id)
      setDeleting(null)
      await refresh()
    } catch (err) {
      setDeleteError(errorMessage(err))
    } finally {
      setDeleteBusy(false)
    }
  }

  return (
    <section>
      <div className="page-head">
        <div>
          <h1>Campañas</h1>
          <p className="sub">Periodos de captación de un producto. Si la desactivas, sus landings dejan de verse.</p>
        </div>
        <button className="btn btn-primary" onClick={() => setEditing('new')}>
          Nueva campaña
        </button>
      </div>

      {campaigns.isLoading ? (
        <Loading />
      ) : campaigns.isError ? (
        <ErrorMessage error={campaigns.error} onRetry={() => campaigns.refetch()} />
      ) : campaigns.data?.length ? (
        <table className="table">
          <thead>
            <tr>
              <th>Nombre</th>
              <th>Producto</th>
              <th>Estado</th>
              <th className="actions-col">Acciones</th>
            </tr>
          </thead>
          <tbody>
            {campaigns.data.map((c) => (
              <tr key={c.id ?? c.name}>
                <td>{c.name}</td>
                <td>{c.product?.name ?? '—'}</td>
                <td>{c.isActive ? <Badge tone="ok">Activa</Badge> : <Badge tone="off">Inactiva</Badge>}</td>
                <td className="actions-col">
                  <button className="btn btn-small" aria-label={`Editar ${c.name}`} onClick={() => setEditing(c)}>
                    Editar
                  </button>
                  <button
                    className="btn btn-small btn-danger-ghost"
                    aria-label={`Eliminar ${c.name}`}
                    onClick={() => {
                      setDeleteError('')
                      setDeleting(c)
                    }}
                  >
                    Eliminar
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      ) : (
        <div className="empty">
          <strong>Todavía no hay campañas.</strong>Crea una para poder publicar landings y repartir leads.
        </div>
      )}

      {editing && (
        <CampaignForm
          campaign={editing === 'new' ? undefined : editing}
          products={products.data ?? []}
          onSave={save}
          onClose={() => setEditing(null)}
        />
      )}
      {deleting && (
        <ConfirmDialog
          title="Eliminar campaña"
          message={`¿Seguro que quieres eliminar la campaña «${deleting.name}»? Esta acción no se puede deshacer.`}
          onConfirm={confirmDelete}
          onCancel={() => setDeleting(null)}
          busy={deleteBusy}
          error={deleteError}
        />
      )}
    </section>
  )
}
