import { createContext, useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { login as apiLogin } from '../api/endpoints'
import { sessionFromAuth, tokenStore, type Session } from '../api/tokenStore'

export type AuthContextValue = {
  session: Session | null
  login: (userName: string, password: string) => Promise<Session>
  logout: () => void
}

export const AuthContext = createContext<AuthContextValue | null>(null)

export function AuthProvider({ children }: { children: ReactNode }) {
  const [session, setSession] = useState<Session | null>(() => tokenStore.get())
  const queryClient = useQueryClient()

  // Se entera también de cambios hechos por el cliente HTTP (refresh o refresh fallido).
  useEffect(() => tokenStore.subscribe(setSession), [])

  const login = useCallback(async (userName: string, password: string) => {
    const s = sessionFromAuth(await apiLogin(userName, password))
    tokenStore.set(s)
    return s
  }, [])

  const logout = useCallback(() => {
    tokenStore.clear()
    queryClient.clear()
  }, [queryClient])

  const value = useMemo(() => ({ session, login, logout }), [session, login, logout])
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
