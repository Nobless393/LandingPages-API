import { useState } from 'react'
import { useParams } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { addLead, getPublicLandingById, getPublicLandingByProduct } from '../../api/endpoints'
import { ApiError, errorMessage } from '../../api/client'
import type { LandingProd } from '../../api/types'
import { parseFormDefinition } from '../../domain/formSchema'
import { DynamicForm, type FormValues } from '../../components/DynamicForm'
import { config } from '../../config'
import { CookieBanner } from './CookieBanner'
import { CircleCheck, CircleOff, Lock } from 'lucide-react'
import { Brand } from '../../components/Brand'

export function isPublished(l: LandingProd): boolean {
  return l.isVisible && l.state && (l.campaign?.isActive ?? false)
}

export function imageUrl(image: string | null | undefined): string | null {
  if (!image) return null
  return /^https?:\/\//.test(image) ? image : `${config.apiUrl}${image.startsWith('/') ? '' : '/'}${image}`
}

function submitError(err: unknown): string {
  if (err instanceof ApiError && err.status === 429)
    return 'Has enviado demasiadas solicitudes. Inténtalo en un minuto.'
  if (err instanceof ApiError && err.status === 401) return 'Esta landing no está bien configurada (falta la API key).'
  return errorMessage(err)
}

export function LandingPage() {
  const { productName, landingId } = useParams()
  const query = useQuery({
    queryKey: ['public-landing', productName ?? null, landingId ?? null],
    queryFn: () => (landingId ? getPublicLandingById(landingId) : getPublicLandingByProduct(productName ?? '')),
  })
  const [accepted, setAccepted] = useState(false)
  const [termsError, setTermsError] = useState('')
  const [sendError, setSendError] = useState('')
  const [sent, setSent] = useState(false)

  if (query.isLoading) {
    return (
      <div className="public-shell">
        <p className="muted center">Cargando…</p>
      </div>
    )
  }

  if (query.isError || !query.data || !isPublished(query.data)) {
    const err = query.error
    const status = err instanceof ApiError ? err.status : null
    const [title, hint] =
      status === 0
        ? ['No se puede conectar con la API', 'Comprueba que la API está arrancada y que VITE_API_URL apunta a ella.']
        : status === 401 || status === 403
          ? [
              'La landing no puede leer la API',
              'La API ha rechazado la API key: revisa VITE_API_KEY en frontend/.env.local.',
            ]
          : [
              'Esta página no está disponible',
              'Puede que la campaña haya terminado o que la dirección no sea correcta.',
            ]
    return (
      <div className="public-shell">
        <div className="public-empty">
          <span className="icon-ring" aria-hidden="true">
            <CircleOff size={26} />
          </span>
          <h1>{title}</h1>
          <p className="muted">{hint}</p>
        </div>
      </div>
    )
  }

  const landing = query.data
  const { fields } = parseFormDefinition(landing.formDefinitionJson)
  const img = imageUrl(landing.image)

  async function handleSubmit(values: FormValues) {
    setSendError('')
    if (!accepted) {
      setTermsError('Debes aceptar los términos')
      return
    }
    try {
      await addLead({
        landingId: landing.id,
        campaignId: landing.campaign?.id ?? null,
        assignedTo: null,
        managementLeadId: 1,
        responseDataJson: JSON.stringify(values),
        productId: null,
        hasAcceptedTerms: true,
      })
      setSent(true)
    } catch (err) {
      setSendError(submitError(err))
    }
  }

  return (
    <div className="public-shell">
      <Brand className="public-top" name={landing.campaign?.name ?? 'LandingPages'} />
      <div className="public-main">
        <header className="public-hero-text">
          <h1>{landing.title}</h1>
          <p>{landing.description}</p>
          {img && <img className="public-hero-img" src={img} alt={landing.title} />}
        </header>

        <section className="public-card" aria-label="Formulario de contacto">
          {sent ? (
            <div className="thanks" role="status">
              <span className="icon-ring" aria-hidden="true">
                <CircleCheck size={28} />
              </span>
              <h2>¡Gracias! Te contactaremos pronto.</h2>
              <p className="muted">Hemos recibido tus datos correctamente.</p>
            </div>
          ) : (
            <>
              <h2>Déjanos tus datos</h2>
              <p className="card-sub">Te llamamos o escribimos para resolver tus dudas, sin compromiso.</p>
              <DynamicForm
                fields={fields}
                onSubmit={handleSubmit}
                extra={
                  <div className="field field-check">
                    <input
                      id="terms"
                      type="checkbox"
                      checked={accepted}
                      onChange={(e) => {
                        setAccepted(e.target.checked)
                        setTermsError('')
                      }}
                    />
                    <label htmlFor="terms">Acepto los términos y la política de privacidad</label>
                    {termsError && <p className="field-error">{termsError}</p>}
                  </div>
                }
              />
              {sendError && (
                <p className="alert alert-error" role="alert">
                  {sendError}
                </p>
              )}
              <p className="public-trust">
                <Lock size={13} aria-hidden="true" /> Solo usaremos tus datos para contactarte sobre esta solicitud.
              </p>
            </>
          )}
        </section>
      </div>
      <CookieBanner />
    </div>
  )
}
