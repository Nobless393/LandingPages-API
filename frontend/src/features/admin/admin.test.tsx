import { act, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { vi } from 'vitest'
import { Route, Routes, useLocation } from 'react-router-dom'
import { LoginPage } from './LoginPage'
import { AdminLayout } from './AdminLayout'
import { RequireAuth } from '../../auth/RequireAuth'
import { AuthProvider } from '../../auth/AuthProvider'
import { makeSession, renderWithProviders } from '../../test/utils'
import * as api from '../../api/endpoints'
import { ApiError } from '../../api/client'
import { tokenStore } from '../../api/tokenStore'
import type { AuthResponse } from '../../api/types'

vi.mock('../../api/endpoints')

function Where() {
  const loc = useLocation()
  return <p data-testid="where">{loc.pathname + loc.search}</p>
}

function Admin() {
  return (
    <AuthProvider>
      <Routes>
        <Route path="/admin/login" element={<LoginPage />} />
        <Route element={<RequireAuth />}>
          <Route path="/admin" element={<AdminLayout />}>
            <Route path="campaigns" element={<p>Pantalla campañas</p>} />
            <Route path="leads" element={<RequireAuth roles={['Admin', 'Manager', 'Agent']} />}>
              <Route index element={<p>Pantalla leads</p>} />
            </Route>
          </Route>
        </Route>
      </Routes>
      <Where />
    </AuthProvider>
  )
}

const auth = (roles: string[]): AuthResponse => ({
  userId: 'u1',
  name: 'Ana',
  lastName: 'Ruiz',
  userName: 'ana',
  email: 'a@x.com',
  accessToken: 'acc',
  refreshToken: 'ref',
  expiresIn: 3600,
  roles: roles.map((name) => ({ name })),
  permissions: [],
})

async function doLogin() {
  await userEvent.type(screen.getByLabelText('Usuario'), 'ana')
  await userEvent.type(screen.getByLabelText('Contraseña'), 'secreta')
  await userEvent.click(screen.getByRole('button', { name: 'Entrar' }))
}

test('login stores session and goes to the first menu entry', async () => {
  vi.mocked(api.login).mockResolvedValue(auth(['Designer']))
  renderWithProviders(<Admin />, { route: '/admin/login' })
  await doLogin()
  expect(api.login).toHaveBeenCalledWith('ana', 'secreta')
  expect(await screen.findByText('Pantalla campañas')).toBeInTheDocument()
  expect(tokenStore.get()?.user.roles).toEqual(['Designer'])
})

test('login honours ?next=', async () => {
  vi.mocked(api.login).mockResolvedValue(auth(['Manager']))
  renderWithProviders(<Admin />, {
    route: '/admin/login?next=%2Fadmin%2Fleads',
  })
  await doLogin()
  expect(await screen.findByText('Pantalla leads')).toBeInTheDocument()
})

test('wrong credentials', async () => {
  vi.mocked(api.login).mockRejectedValue(new ApiError(401, 'Unauthorized', 'Credenciales no válidas'))
  renderWithProviders(<Admin />, { route: '/admin/login' })
  await doLogin()
  expect(await screen.findByText('Usuario o contraseña incorrectos')).toBeInTheDocument()
})

test('locked account shows API detail', async () => {
  vi.mocked(api.login).mockRejectedValue(new ApiError(423, 'Locked', 'Cuenta bloqueada durante 15 minutos'))
  renderWithProviders(<Admin />, { route: '/admin/login' })
  await doLogin()
  expect(await screen.findByText('Cuenta bloqueada durante 15 minutos')).toBeInTheDocument()
})

test('guard redirects to login with next', async () => {
  renderWithProviders(<Admin />, { route: '/admin/campaigns' })
  await waitFor(() => expect(screen.getByTestId('where')).toHaveTextContent('/admin/login?next=%2Fadmin%2Fcampaigns'))
})

test('role not allowed sees permission message', async () => {
  renderWithProviders(<Admin />, {
    route: '/admin/leads',
    session: makeSession(['Designer']),
  })
  expect(await screen.findByText('No tienes permiso para ver esta sección')).toBeInTheDocument()
})

test('menu follows roles and logout clears session', async () => {
  renderWithProviders(<Admin />, {
    route: '/admin/leads',
    session: makeSession(['Agent']),
  })
  const nav = await screen.findByRole('navigation')
  expect(nav).toHaveTextContent('Mis leads')
  expect(nav).not.toHaveTextContent('Campañas')
  await userEvent.click(screen.getByRole('button', { name: /Ana/ }))
  await userEvent.click(screen.getByRole('menuitem', { name: 'Cerrar sesión' }))
  expect(tokenStore.get()).toBeNull()
  await waitFor(() => expect(screen.getByTestId('where')).toHaveTextContent('/admin/login'))
})

test('change password', async () => {
  vi.mocked(api.changePassword).mockResolvedValue(undefined)
  renderWithProviders(<Admin />, {
    route: '/admin/campaigns',
    session: makeSession(['Admin']),
  })
  await userEvent.click(await screen.findByRole('button', { name: /Ana/ }))
  await userEvent.click(screen.getByRole('menuitem', { name: 'Cambiar contraseña' }))
  await userEvent.type(screen.getByLabelText('Contraseña actual'), 'vieja')
  await userEvent.type(screen.getByLabelText('Nueva contraseña'), 'Nueva-123!')
  await userEvent.type(screen.getByLabelText('Repite la nueva contraseña'), 'Nueva-123!')
  await userEvent.click(screen.getByRole('button', { name: 'Guardar' }))
  expect(api.changePassword).toHaveBeenCalledWith('vieja', 'Nueva-123!')
  expect(await screen.findByText('Contraseña actualizada')).toBeInTheDocument()
})

test('change password mismatch', async () => {
  renderWithProviders(<Admin />, {
    route: '/admin/campaigns',
    session: makeSession(['Admin']),
  })
  await userEvent.click(await screen.findByRole('button', { name: /Ana/ }))
  await userEvent.click(screen.getByRole('menuitem', { name: 'Cambiar contraseña' }))
  await userEvent.type(screen.getByLabelText('Contraseña actual'), 'vieja')
  await userEvent.type(screen.getByLabelText('Nueva contraseña'), 'Nueva-123!')
  await userEvent.type(screen.getByLabelText('Repite la nueva contraseña'), 'Otra')
  await userEvent.click(screen.getByRole('button', { name: 'Guardar' }))
  expect(screen.getByText('Las contraseñas no coinciden')).toBeInTheDocument()
  expect(api.changePassword).not.toHaveBeenCalled()
})

test('session cleared elsewhere (failed refresh) sends user to login', async () => {
  renderWithProviders(<Admin />, {
    route: '/admin/campaigns',
    session: makeSession(['Admin']),
  })
  await screen.findByText('Pantalla campañas')
  act(() => tokenStore.clear())
  // La redirección ocurre tras el re-render: hay que esperarla, no comprobarla al instante.
  await waitFor(() => expect(screen.getByTestId('where')).toHaveTextContent('/admin/login'))
})

test('demo users fill the login form in development', async () => {
  renderWithProviders(<Admin />, { route: '/admin/login' })
  await userEvent.click(screen.getByRole('button', { name: /manager\.demo/ }))
  expect(screen.getByLabelText('Usuario')).toHaveValue('manager.demo')
  expect(screen.getByLabelText('Contraseña')).toHaveValue('Demo-1234!')
})
