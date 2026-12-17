import { useEffect, useMemo, useState, type FormEvent } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { addLanding, getCampaigns, getLandingAdmin, updateLanding } from '../../api/endpoints'
import { errorMessage } from '../../api/client'
import type { LandingFields, LandingProd } from '../../api/types'
import { DEFAULT_FORM_DEFINITION, parseFieldsStrict, parseFormDefinition } from '../../domain/formSchema'
import { findUnsupported, hasBuilderErrors, serializeFields, validateBuilder } from '../../domain/formBuilder'
import { FormBuilder } from '../../components/FormBuilder'
import { DynamicForm } from '../../components/DynamicForm'
import { ErrorMessage, Loading } from '../../components/Status'
import { imageUrl } from '../public/LandingPage'

const MAX_IMAGE_BYTES = 3 * 1024 * 1024
const IMAGE_TYPES = ['image/png', 'image/jpeg', 'image/webp']
const IMAGE_ERROR = 'La imagen debe ser PNG, JPG o WebP y pesar menos de 3 MB'

type Draft = Omit<LandingFields, 'image' | 'campaignId'> & { campaignId: string }

const EMPTY: Draft = {
  templateName: '',
  title: '',
  description: '',
  formDefinitionJson: DEFAULT_FORM_DEFINITION,
  state: true,
  campaignId: '',
}

function fromLanding(l: LandingProd): Draft {
  let json = l.formDefinitionJson
  try {
    json = JSON.stringify(JSON.parse(json), null, 2)
  } catch {
    /* se deja tal cual para que el usuario lo corrija */
  }
  return {
    templateName: l.templateName,
    title: l.title,
    description: l.description,
    formDefinitionJson: json,
    state: l.state,
    campaignId: l.campaign?.id != null ? String(l.campaign.id) : '',
  }
}

export function LandingEditor() {
  const { landingId } = useParams()
  const isNew = !landingId || landingId === 'new'
  const navigate = useNavigate()
  const qc = useQueryClient()
  const campaigns = useQuery({ queryKey: ['campaigns'], queryFn: getCampaigns })
  const existing = useQuery({
    queryKey: ['landing', landingId],
    queryFn: () => getLandingAdmin(landingId!),
    enabled: !isNew,
  })

  const [draft, setDraft] = useState<Draft>(EMPTY)
  const [image, setImage] = useState<File | null>(null)
  const [imageError, setImageError] = useState('')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const [tab, setTab] = useState<'fields' | 'json'>('fields')
  // Nombres de los campos que ya existían al abrir la landing: no se renombran.
  const [lockedNames, setLockedNames] = useState<string[]>([])

  // El borrador se rellena una sola vez por landing: una recarga en segundo plano no pisa lo que se está escribiendo.
  const [seededFor, setSeededFor] = useState<string | null>(null)
  useEffect(() => {
    if (existing.data && seededFor !== landingId) {
      setDraft(fromLanding(existing.data))
      setSeededFor(landingId ?? null)
      // Un JSON que el editor visual no puede leer se abre directamente en la pestaña avanzada.
      const loaded = parseFieldsStrict(existing.data.formDefinitionJson)
      if (loaded === null) setTab('json')
      else setLockedNames(loaded.map((f) => f.name))
    }
  }, [existing.data, landingId, seededFor])

  const parsed = useMemo(() => parseFormDefinition(draft.formDefinitionJson), [draft.formDefinitionJson])
  const builderFields = useMemo(() => parseFieldsStrict(draft.formDefinitionJson), [draft.formDefinitionJson])
  const builderErrors = useMemo(() => (builderFields ? validateBuilder(builderFields) : null), [builderFields])
  const formInvalid = builderFields === null || (builderErrors !== null && hasBuilderErrors(builderErrors))
  const unsupported = useMemo(() => findUnsupported(draft.formDefinitionJson), [draft.formDefinitionJson])
  const builderErrorList = builderErrors
    ? [
        ...(builderErrors.general ? [builderErrors.general] : []),
        ...Object.entries(builderErrors.byIndex).map(([i, msg]) => `Campo ${Number(i) + 1}: ${msg}`),
      ]
    : []
  const localPreview = useMemo(
    () => (image && typeof URL.createObjectURL === 'function' ? URL.createObjectURL(image) : null),
    [image],
  )
  useEffect(() => () => {
    if (localPreview) URL.revokeObjectURL(localPreview)
  }, [localPreview])

  const set = <K extends keyof Draft>(k: K, v: Draft[K]) => setDraft((d) => ({ ...d, [k]: v }))

  function onImage(file: File | undefined) {
    setImageError('')
    if (!file) return setImage(null)
    if (!IMAGE_TYPES.includes(file.type) || file.size > MAX_IMAGE_BYTES) {
      setImage(null)
      setImageError(IMAGE_ERROR)
      return
    }
    setImage(file)
  }

  async function handleSubmit(e: FormEvent) {
    e.preventDefault()
    setError('')
    if (!draft.title.trim() || !draft.description.trim() || !draft.templateName.trim())
      return setError('Rellena título, descripción y nombre interno')
    if (!draft.campaignId) return setError('Elige una campaña')
    if (builderFields === null) return setError(parsed.error ?? 'El JSON del formulario no es válido.')
    if (formInvalid) return setError('Revisa los campos del formulario')
    const fields: LandingFields = {
      ...draft,
      title: draft.title.trim(),
      description: draft.description.trim(),
      templateName: draft.templateName.trim(),
      campaignId: Number(draft.campaignId),
      image,
    }
    setBusy(true)
    try {
      if (isNew) await addLanding(fields)
      else await updateLanding(landingId!, fields)
      if (!isNew) qc.removeQueries({ queryKey: ['landing', landingId] })
      await qc.invalidateQueries({ queryKey: ['landings'] })
      navigate('/admin/landings')
    } catch (err) {
      setError(errorMessage(err))
    } finally {
      setBusy(false)
    }
  }

  if (!isNew && existing.isLoading) return <Loading />
  if (!isNew && existing.isError) return <ErrorMessage error={existing.error} onRetry={() => existing.refetch()} />

  const currentImage = localPreview ?? (existing.data ? imageUrl(existing.data.image) : null)

  return (
    <section>
      <div className="page-head">
        <h1>{isNew ? 'Nueva landing' : 'Editar landing'}</h1>
        <Link className="btn btn-ghost" to="/admin/landings">
          Volver
        </Link>
      </div>

      <div className="editor-grid">
        <form className="card" onSubmit={handleSubmit} noValidate>
          <div className="field">
            <label htmlFor="l-title">Título</label>
            <input id="l-title" value={draft.title} onChange={(e) => set('title', e.target.value)} />
          </div>
          <div className="field">
            <label htmlFor="l-desc">Descripción</label>
            <textarea id="l-desc" rows={3} value={draft.description} onChange={(e) => set('description', e.target.value)} />
          </div>
          <div className="field-row">
            <div className="field">
              <label htmlFor="l-template">Nombre interno (plantilla)</label>
              <input id="l-template" value={draft.templateName} onChange={(e) => set('templateName', e.target.value)} />
            </div>
            <div className="field">
              <label htmlFor="l-campaign">Campaña</label>
              <select id="l-campaign" value={draft.campaignId} onChange={(e) => set('campaignId', e.target.value)}>
                <option value="">Selecciona…</option>
                {(campaigns.data ?? []).map((c) => (
                  <option key={c.id ?? c.name} value={String(c.id)}>
                    {c.name}
                    {c.product ? ` · ${c.product.name}` : ''}
                  </option>
                ))}
              </select>
            </div>
          </div>
          <div className="field">
            <label htmlFor="l-image">Imagen</label>
            <input
              id="l-image"
              type="file"
              accept="image/png,image/jpeg,image/webp"
              onChange={(e) => onImage(e.target.files?.[0])}
            />
            <p className="muted small">PNG, JPG o WebP, hasta 3 MB y menos de 1200 px. {!isNew && 'Si no eliges ninguna, se mantiene la actual.'}</p>
            {imageError && <p className="field-error">{imageError}</p>}
            {currentImage && <img className="editor-image" src={currentImage} alt="Imagen de la landing" />}
          </div>
          <div className="field field-check">
            <input id="l-state" type="checkbox" checked={draft.state} onChange={(e) => set('state', e.target.checked)} />
            <label htmlFor="l-state">Activa</label>
          </div>
          <fieldset className="fb-fieldset">
            <legend>Formulario</legend>
            <div className="tabs" role="tablist" aria-label="Modo de edición del formulario">
              <button type="button" role="tab" id="tab-fields" aria-controls="panel-fields" aria-selected={tab === 'fields'} onClick={() => setTab('fields')}>
                Campos
              </button>
              <button type="button" role="tab" id="tab-json" aria-controls="panel-json" aria-selected={tab === 'json'} onClick={() => setTab('json')}>
                Avanzado (JSON)
              </button>
            </div>
            {unsupported.length > 0 && (
              <p className="alert alert-info small">
                El editor visual no conserva: {unsupported.join(', ')}. Se guardan tal cual mientras no los cambies desde la pestaña Campos.
              </p>
            )}
            {tab === 'fields' ? (
              <div role="tabpanel" id="panel-fields" aria-labelledby="tab-fields">
                {builderFields === null ? (
                  <p className="alert alert-error">Corrige el JSON en la pestaña Avanzado para seguir con el editor visual</p>
                ) : (
                  <FormBuilder
                    fields={builderFields}
                    lockedNames={lockedNames}
                    onChange={(f) => set('formDefinitionJson', serializeFields(f))}
                  />
                )}
              </div>
            ) : (
              <div role="tabpanel" id="panel-json" aria-labelledby="tab-json" className="field">
                <label htmlFor="l-json">Definición del formulario (JSON)</label>
                <textarea
                  id="l-json"
                  className="code"
                  rows={14}
                  spellCheck={false}
                  value={draft.formDefinitionJson}
                  onChange={(e) => set('formDefinitionJson', e.target.value)}
                />
                {builderFields === null ? (
                  <p className="field-error">{parsed.error ?? 'El JSON del formulario no es válido.'}</p>
                ) : builderErrorList.length ? (
                  <ul className="field-error json-errors">
                    {builderErrorList.map((e) => (
                      <li key={e}>{e}</li>
                    ))}
                  </ul>
                ) : (
                  <p className="muted small">
                    Tipos: text, email, tel, number, textarea, select (con "options"), checkbox, country, city, idType.
                  </p>
                )}
              </div>
            )}
          </fieldset>
          {error && <p className="alert alert-error" role="alert">{error}</p>}
          <div className="form-actions">
            <button className="btn btn-primary" type="submit" disabled={busy || formInvalid}>
              Guardar
            </button>
          </div>
        </form>

        <section className="card preview" aria-label="Vista previa">
          <p className="eyebrow">Vista previa</p>
          <h2>{draft.title || 'Título de la landing'}</h2>
          <p className="muted">{draft.description || 'Descripción de la landing'}</p>
          <DynamicForm key={draft.formDefinitionJson} fields={parsed.fields} onSubmit={() => undefined} preview />
        </section>
      </div>
    </section>
  )
}
