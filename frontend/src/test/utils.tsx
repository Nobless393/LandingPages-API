import type { ReactElement } from 'react'
import { render } from '@testing-library/react'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { tokenStore, type Session } from '../api/tokenStore'

export type RenderOptions = {
  route?: string
  /** Patrón de ruta para que useParams funcione, p. ej. '/l/:productName'. */
  path?: string
  session?: Session | null
  /** Rutas extra para comprobar navegaciones. */
  extraRoutes?: { path: string; element: ReactElement }[]
}

export function makeSession(roles: string[], userId = 'user-1'): Session {
  return {
    accessToken: 'access',
    refreshToken: 'refresh',
    user: { userId, name: 'Ana', lastName: 'Ruiz', userName: 'ana', email: 'ana@example.com', roles },
  }
}

export function renderWithProviders(ui: ReactElement, opts: RenderOptions = {}) {
  if (opts.session) tokenStore.set(opts.session)
  const client = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } })
  return render(
    <QueryClientProvider client={client}>
      <MemoryRouter initialEntries={[opts.route ?? '/']}>
        <Routes>
          <Route path={opts.path ?? '*'} element={ui} />
          {opts.extraRoutes?.map((r) => <Route key={r.path} path={r.path} element={r.element} />)}
        </Routes>
      </MemoryRouter>
    </QueryClientProvider>,
  )
}
