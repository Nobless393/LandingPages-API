import { config } from '../config'
import { sessionFromAuth, tokenStore } from './tokenStore'
import type { AuthResponse } from './types'

export class ApiError extends Error {
  status: number
  title: string
  detail?: string
  fieldErrors: Record<string, string[]>

  constructor(status: number, title: string, detail?: string, fieldErrors: Record<string, string[]> = {}) {
    super(detail || title)
    this.name = 'ApiError'
    this.status = status
    this.title = title
    this.detail = detail
    this.fieldErrors = fieldErrors
  }
}

export type AuthMode = 'bearer' | 'apiKey' | 'none'
export type FetchOptions = { method?: string; body?: unknown; auth?: AuthMode }

const DEFAULT_TITLES: Record<number, string> = {
  400: 'Datos no válidos',
  401: 'No autorizado',
  403: 'Sin permiso',
  404: 'No encontrado',
  409: 'Conflicto',
  423: 'Cuenta bloqueada',
  429: 'Demasiadas solicitudes',
}

async function toApiError(res: Response): Promise<ApiError> {
  let body: { title?: string; detail?: string; errors?: Record<string, string[] | string> } = {}
  try {
    body = await res.json()
  } catch {
    /* sin cuerpo */
  }
  const fieldErrors: Record<string, string[]> = {}
  for (const [k, v] of Object.entries(body.errors ?? {})) {
    fieldErrors[k] = Array.isArray(v) ? v : [String(v)]
  }
  const title = body.title || DEFAULT_TITLES[res.status] || `Error ${res.status}`
  return new ApiError(res.status, title, body.detail, fieldErrors)
}

async function send(path: string, opts: FetchOptions): Promise<Response> {
  const headers = new Headers()
  let body: BodyInit | undefined
  if (opts.body instanceof FormData) {
    body = opts.body
  } else if (opts.body !== undefined) {
    headers.set('Content-Type', 'application/json')
    body = JSON.stringify(opts.body)
  }
  const auth = opts.auth ?? 'bearer'
  if (auth === 'apiKey') headers.set('X-Api-Key', config.apiKey)
  if (auth === 'bearer') {
    const s = tokenStore.get()
    if (s) headers.set('Authorization', `Bearer ${s.accessToken}`)
  }
  try {
    return await fetch(`${config.apiUrl}${path}`, { method: opts.method ?? 'GET', headers, body })
  } catch {
    throw new ApiError(0, 'No se puede conectar con la API')
  }
}

// Un único refresh en curso, compartido por todas las peticiones que reciban 401.
let refreshing: Promise<boolean> | null = null

function refreshSession(): Promise<boolean> {
  if (!refreshing) {
    refreshing = (async () => {
      const s = tokenStore.get()
      if (!s) return false
      try {
        const res = await send('/api/v1/auth/refresh', {
          method: 'POST',
          auth: 'none',
          body: { accessToken: s.accessToken, refreshToken: s.refreshToken },
        })
        if (!res.ok) {
          // Solo un refresh rechazado cierra la sesión; un 429 o un 500 son pasajeros.
          if (res.status === 400 || res.status === 401 || res.status === 403) tokenStore.clear()
          return false
        }
        tokenStore.set(sessionFromAuth((await res.json()) as AuthResponse))
        return true
      } catch {
        return false
      }
    })().finally(() => {
      refreshing = null
    })
  }
  return refreshing
}

async function parse<T>(res: Response): Promise<T> {
  if (res.status === 204) return undefined as T
  const text = await res.text()
  if (!text) return undefined as T
  try {
    return JSON.parse(text) as T
  } catch {
    return text as T
  }
}

export async function apiFetch<T>(path: string, opts: FetchOptions = {}): Promise<T> {
  const auth = opts.auth ?? 'bearer'
  let res = await send(path, opts)
  if (res.status === 401 && auth === 'bearer' && tokenStore.get()) {
    const ok = await refreshSession()
    if (ok) res = await send(path, opts)
  }
  if (!res.ok) throw await toApiError(res)
  return parse<T>(res)
}

/** Mensaje legible para mostrar al usuario a partir de cualquier error. */
export function errorMessage(err: unknown): string {
  if (err instanceof ApiError) {
    if (err.status === 0) return err.message
    const fields = Object.values(err.fieldErrors).flat()
    if (fields.length) return fields.join(' ')
    return err.detail || err.title
  }
  return err instanceof Error ? err.message : 'Ha ocurrido un error inesperado'
}
