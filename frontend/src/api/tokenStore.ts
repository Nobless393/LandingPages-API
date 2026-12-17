import type { AuthResponse } from './types'

export type SessionUser = {
  userId: string
  name: string
  lastName: string
  userName: string
  email: string
  roles: string[]
}

export type Session = { accessToken: string; refreshToken: string; user: SessionUser }

const KEY = 'lp_session'
type Listener = (s: Session | null) => void
const listeners = new Set<Listener>()

function read(): Session | null {
  try {
    const raw = localStorage.getItem(KEY)
    return raw ? (JSON.parse(raw) as Session) : null
  } catch {
    return null
  }
}

export function sessionFromAuth(r: AuthResponse): Session {
  return {
    accessToken: r.accessToken,
    refreshToken: r.refreshToken,
    user: {
      userId: r.userId,
      name: r.name,
      lastName: r.lastName,
      userName: r.userName,
      email: r.email,
      roles: (r.roles ?? []).map((x) => x.name),
    },
  }
}

export const tokenStore = {
  get: read,
  set(s: Session) {
    try {
      localStorage.setItem(KEY, JSON.stringify(s))
    } catch {
      /* almacenamiento no disponible: la sesión dura lo que la pestaña */
    }
    listeners.forEach((l) => l(s))
  },
  clear() {
    try {
      localStorage.removeItem(KEY)
    } catch {
      /* ignorar */
    }
    listeners.forEach((l) => l(null))
  },
  subscribe(fn: Listener): () => void {
    listeners.add(fn)
    return () => listeners.delete(fn)
  },
}
