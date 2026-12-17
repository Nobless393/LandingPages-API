import { useState, type FormEvent } from 'react'
import { errorMessage } from '../../api/client'
import type { CampaignDto, CampaignRequest, ProductVm } from '../../api/types'
import { Modal } from '../../components/Modal'

type Props = {
  campaign?: CampaignDto
  products: ProductVm[]
  onSave: (req: CampaignRequest) => Promise<unknown>
  onClose: () => void
}

export function CampaignForm({ campaign, products, onSave, onClose }: Props) {
  const [name, setName] = useState(campaign?.name ?? '')
  const [productId, setProductId] = useState(campaign?.product?.id ? String(campaign.product.id) : '')
  const [isActive, setIsActive] = useState(campaign?.isActive ?? true)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  async function handleSubmit(e: FormEvent) {
    e.preventDefault()
    if (!name.trim()) return setError('Escribe un nombre')
    if (!productId) return setError('Elige un producto')
    setBusy(true)
    setError('')
    try {
      await onSave({ name: name.trim(), isActive, productId: Number(productId) })
      onClose()
    } catch (err) {
      setError(errorMessage(err))
    } finally {
      setBusy(false)
    }
  }

  return (
    <Modal title={campaign ? 'Editar campaña' : 'Nueva campaña'} onClose={onClose}>
      <form onSubmit={handleSubmit} noValidate>
        <div className="field">
          <label htmlFor="c-name">Nombre</label>
          <input id="c-name" value={name} onChange={(e) => setName(e.target.value)} />
        </div>
        <div className="field">
          <label htmlFor="c-product">Producto</label>
          <select id="c-product" value={productId} onChange={(e) => setProductId(e.target.value)}>
            <option value="">Selecciona…</option>
            {products.map((p) => (
              <option key={p.id ?? p.name} value={String(p.id)}>
                {p.name}
              </option>
            ))}
          </select>
          {!products.length && <p className="muted small">Crea antes un producto en la sección Productos.</p>}
        </div>
        <div className="field field-check">
          <input id="c-active" type="checkbox" checked={isActive} onChange={(e) => setIsActive(e.target.checked)} />
          <label htmlFor="c-active">Activa</label>
        </div>
        {error && <p className="alert alert-error" role="alert">{error}</p>}
        <div className="modal-actions">
          <button type="button" className="btn btn-ghost" onClick={onClose}>Cancelar</button>
          <button type="submit" className="btn btn-primary" disabled={busy}>Guardar</button>
        </div>
      </form>
    </Modal>
  )
}
