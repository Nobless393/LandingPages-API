import { useEffect, useRef, useState } from 'react'
import { registerCookie } from '../../api/endpoints'

const KEY = 'lp_cookie_consent'

function readConsent(): string | null {
  try {
    return localStorage.getItem(KEY)
  } catch {
    return null
  }
}

function sessionId(): string {
  try {
    let id = sessionStorage.getItem('lp_session_id')
    if (!id) {
      id = crypto.randomUUID()
      sessionStorage.setItem('lp_session_id', id)
    }
    return id
  } catch {
    return 'sin-sesion'
  }
}

function deviceInfo() {
  const ua = navigator.userAgent
  const os = /Windows/i.test(ua) ? 'Windows' : /Android/i.test(ua) ? 'Android' : /iPhone|iPad|iOS/i.test(ua) ? 'iOS' : /Mac/i.test(ua) ? 'macOS' : /Linux/i.test(ua) ? 'Linux' : 'Otro'
  const device = /Mobi|Android|iPhone/i.test(ua) ? 'Móvil' : 'Escritorio'
  return { browser: ua.slice(0, 250), os, device }
}

export function CookieBanner() {
  const [decided, setDecided] = useState(() => readConsent() !== null)
  const start = useRef(Date.now())

  useEffect(() => {
    start.current = Date.now()
  }, [])

  if (decided) return null

  function decide(accepted: boolean) {
    try {
      localStorage.setItem(KEY, accepted ? 'accepted' : 'rejected')
    } catch {
      /* ignorar */
    }
    setDecided(true)
    // El registro es informativo: si falla, no molestamos al visitante.
    registerCookie({
      accepted,
      screenResolution: `${window.screen.width}x${window.screen.height}`,
      referer: document.referrer || undefined,
      sessionId: sessionId(),
      timeOnPage: Math.round((Date.now() - start.current) / 1000),
      ...deviceInfo(),
    }).catch(() => undefined)
  }

  return (
    <div className="cookie-banner" role="dialog" aria-label="Aviso de cookies">
      <p>
        Usamos cookies propias para mejorar tu experiencia y medir el uso de esta página. Puedes aceptarlas o
        rechazarlas.
      </p>
      <div className="cookie-actions">
        <button className="btn btn-ghost" onClick={() => decide(false)}>
          Rechazar
        </button>
        <button className="btn btn-primary" onClick={() => decide(true)}>
          Aceptar cookies
        </button>
      </div>
    </div>
  )
}
