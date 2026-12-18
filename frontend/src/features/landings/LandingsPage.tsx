import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { deleteLanding, getLandings, setLandingVisibility } from '../../api/endpoints'
import { errorMessage } from '../../api/client'
import type { LandingProd } from '../../api/types'
import { ConfirmDialog } from '../../components/Modal'
import { Badge, ErrorMessage, Loading } from '../../components/Status'
import { imageUrl } from '../public/LandingPage'

export function LandingsPage() {
  const qc = useQueryClient()
  const landings = useQuery({ queryKey: ['landings'], queryFn: getLandings })
  const [deleting, setDeleting] = useState<LandingProd | null>(null)
  const [deleteError, setDeleteError] = useState('')
  const [toggleError, setToggleError] = useState('')

  const toggle = useMutation({
    mutationFn: (l: LandingProd) => setLandingVisibility(l.id, !l.isVisible),
    onMutate: () => setToggleError(''),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['landings'] }),
    onError: (err) => setToggleError(errorMessage(err)),
  })

  const remove = useMutation({
    mutationFn: (id: string) => deleteLanding(id),
    onSuccess: () => {
      setDeleting(null)
      qc.invalidateQueries({ queryKey: ['landings'] })
    },
    onError: (err) => setDeleteError(errorMessage(err)),
  })

  return (
    <section>
      <div className="page-head">
        <div>
          <h1>Landings</h1>
          <p className="sub">Las páginas públicas con su formulario. Cada envío llega como lead.</p>
        </div>
        <Link className="btn btn-primary" to="/admin/landings/new">
          Nueva landing
        </Link>
      </div>
      {toggleError && (
        <p className="alert alert-error" role="alert">
          {toggleError}
        </p>
      )}

      {landings.isLoading ? (
        <Loading />
      ) : landings.isError ? (
        <ErrorMessage error={landings.error} onRetry={() => landings.refetch()} />
      ) : landings.data?.length ? (
        <table className="table">
          <thead>
            <tr>
              <th></th>
              <th>Título</th>
              <th>Campaña</th>
              <th>Estado</th>
              <th>Publicada</th>
              <th className="actions-col">Acciones</th>
            </tr>
          </thead>
          <tbody>
            {landings.data.map((l) => {
              const img = imageUrl(l.image)
              return (
                <tr key={l.id}>
                  <td className="thumb-col">
                    {img ? <img className="thumb" src={img} alt="" /> : <span className="thumb thumb-empty" />}
                  </td>
                  <td>
                    <strong>{l.title}</strong>
                    <div className="muted small">{l.templateName}</div>
                  </td>
                  <td>{l.campaign?.name ?? '—'}</td>
                  <td>{l.state ? <Badge tone="ok">Activa</Badge> : <Badge tone="off">Inactiva</Badge>}</td>
                  <td>
                    <label className="switch">
                      <input
                        type="checkbox"
                        role="switch"
                        aria-label="Publicada"
                        checked={l.isVisible}
                        disabled={toggle.isPending}
                        onChange={() => toggle.mutate(l)}
                      />
                      <span className="switch-track" aria-hidden="true" />
                    </label>
                  </td>
                  <td className="actions-col">
                    <Link className="btn btn-small" to={`/admin/landings/${l.id}`}>
                      Editar
                    </Link>
                    <a className="btn btn-small" href={`/l/id/${l.id}`} target="_blank" rel="noreferrer">
                      Ver
                    </a>
                    <button
                      className="btn btn-small btn-danger-ghost"
                      aria-label={`Eliminar ${l.title}`}
                      onClick={() => {
                        setDeleteError('')
                        setDeleting(l)
                      }}
                    >
                      Eliminar
                    </button>
                  </td>
                </tr>
              )
            })}
          </tbody>
        </table>
      ) : (
        <div className="empty">
          <strong>Todavía no hay landings.</strong>Crea primero un producto y una campaña, y luego la landing.
        </div>
      )}

      {deleting && (
        <ConfirmDialog
          title="Eliminar landing"
          message={`¿Seguro que quieres eliminar «${deleting.title}»? Esta acción no se puede deshacer.`}
          onConfirm={() => remove.mutate(deleting.id)}
          onCancel={() => setDeleting(null)}
          busy={remove.isPending}
          error={deleteError}
        />
      )}
    </section>
  )
}
