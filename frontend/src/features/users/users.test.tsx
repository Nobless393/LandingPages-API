import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { vi } from 'vitest'
import { UsersPage } from './UsersPage'
import { AuthProvider } from '../../auth/AuthProvider'
import { makeSession, renderWithProviders } from '../../test/utils'
import * as api from '../../api/endpoints'
import { ApiError } from '../../api/client'
import type { UserResponse } from '../../api/types'

vi.mock('../../api/endpoints')

const withAuth = (ui: React.ReactElement) => <AuthProvider>{ui}</AuthProvider>

const roles = [
  { roleId: 'r-admin', normalizedName: 'Admin' },
  { roleId: 'r-manager', normalizedName: 'Manager' },
  { roleId: 'r-designer', normalizedName: 'Designer' },
  { roleId: 'r-agent', normalizedName: 'Agent' },
]

const u = (over: Partial<UserResponse>): UserResponse => ({
  userId: 'u-agent',
  name: 'Luis',
  lastName: 'Gómez',
  userName: 'luis',
  email: 'luis@example.com',
  sessionExpiresAt: null,
  roles: [{ name: 'Agent' }],
  isActive: true,
  campaigns: [{ id: 10, name: 'Invierno', isActive: true, product: null }],
  ...over,
})

beforeEach(() => {
  vi.mocked(api.getRoles).mockResolvedValue(roles)
  vi.mocked(api.getUsers).mockResolvedValue([
    u({}),
    u({ userId: 'u-designer', name: 'Dana', lastName: 'Ruiz', userName: 'dana', email: 'dana@example.com', roles: [{ name: 'Designer' }], campaigns: [] }),
  ])
  vi.mocked(api.getCampaigns).mockResolvedValue([
    { id: 10, name: 'Invierno', isActive: true, product: null },
    { id: 11, name: 'Verano', isActive: true, product: null },
  ])
  vi.mocked(api.registerUser).mockResolvedValue({ userId: 'u-new', userName: 'nuevo', temporaryPassword: 'Tmp-abc7a!' })
  vi.mocked(api.updateUser).mockResolvedValue({} as never)
})

test('admin sees every user and can edit them', async () => {
  renderWithProviders(withAuth(<UsersPage />), { session: makeSession(['Admin']) })
  expect(await screen.findByText('Luis Gómez')).toBeInTheDocument()
  expect(screen.getByText('Dana Ruiz')).toBeInTheDocument()
  expect(screen.getByRole('button', { name: 'Editar Dana Ruiz' })).toBeInTheDocument()
})

test('manager only sees agents and the title says so', async () => {
  renderWithProviders(withAuth(<UsersPage />), { session: makeSession(['Manager']) })
  expect(await screen.findByText('Luis Gómez')).toBeInTheDocument()
  expect(screen.queryByText('Dana Ruiz')).not.toBeInTheDocument()
  expect(screen.getByRole('heading', { name: 'Asesores' })).toBeInTheDocument()
  expect(screen.getByRole('button', { name: 'Nuevo asesor' })).toBeInTheDocument()
})

test('admin creates a user with campaigns and sees the temporary password once', async () => {
  renderWithProviders(withAuth(<UsersPage />), { session: makeSession(['Admin']) })
  await userEvent.click(await screen.findByRole('button', { name: 'Nuevo usuario' }))
  const dialog = screen.getByRole('dialog')
  expect(within(dialog).getAllByRole('option').map((o) => o.textContent)).toEqual(
    expect.arrayContaining(['Admin', 'Manager', 'Designer', 'Agent']),
  )
  await userEvent.type(within(dialog).getByLabelText('Nombre'), 'Nuevo')
  await userEvent.type(within(dialog).getByLabelText('Apellidos'), 'Asesor')
  await userEvent.type(within(dialog).getByLabelText('Usuario'), 'nuevo')
  await userEvent.type(within(dialog).getByLabelText('Correo electrónico'), 'nuevo@example.com')
  await userEvent.selectOptions(within(dialog).getByLabelText('Rol'), 'r-designer')
  await userEvent.click(within(dialog).getByLabelText('Verano'))
  await userEvent.click(within(dialog).getByRole('button', { name: 'Crear' }))

  expect(api.registerUser).toHaveBeenCalledWith({
    names: 'Nuevo',
    lastNames: 'Asesor',
    userName: 'nuevo',
    email: 'nuevo@example.com',
    roleId: 'r-designer',
    campaignIds: [11],
  })
  // Alta y campañas van en una sola llamada: no hay segunda petición que pueda fallar.
  expect(api.updateUser).not.toHaveBeenCalled()
  expect(await screen.findByText('Tmp-abc7a!')).toBeInTheDocument()
  expect(screen.getByText(/no se volverá a mostrar/)).toBeInTheDocument()
})

test('manager can only pick the Agent role', async () => {
  renderWithProviders(withAuth(<UsersPage />), { session: makeSession(['Manager']) })
  await userEvent.click(await screen.findByRole('button', { name: 'Nuevo asesor' }))
  const select = within(screen.getByRole('dialog')).getByLabelText('Rol')
  expect(within(select).getAllByRole('option').map((o) => o.textContent)).toEqual(['Agent'])
  expect(select).toHaveValue('r-agent')
})

test('edit sends the full user and can deactivate', async () => {
  renderWithProviders(withAuth(<UsersPage />), { session: makeSession(['Manager']) })
  await userEvent.click(await screen.findByRole('button', { name: 'Editar Luis Gómez' }))
  const dialog = screen.getByRole('dialog')
  await userEvent.click(within(dialog).getByLabelText('Activo'))
  await userEvent.click(within(dialog).getByRole('button', { name: 'Guardar' }))
  expect(api.updateUser).toHaveBeenCalledWith({
    userId: 'u-agent',
    roleId: 'r-agent',
    email: 'luis@example.com',
    name: 'Luis',
    lastName: 'Gómez',
    userName: 'luis',
    isActive: false,
    campaignIds: [10],
  })
  expect(api.registerUser).not.toHaveBeenCalled()
})

test('API errors are shown in the form', async () => {
  vi.mocked(api.registerUser).mockRejectedValue(new ApiError(409, 'Conflict', 'Nombre de usuario ya se encuentra registrado.'))
  renderWithProviders(withAuth(<UsersPage />), { session: makeSession(['Admin']) })
  await userEvent.click(await screen.findByRole('button', { name: 'Nuevo usuario' }))
  const dialog = screen.getByRole('dialog')
  await userEvent.type(within(dialog).getByLabelText('Nombre'), 'A')
  await userEvent.type(within(dialog).getByLabelText('Apellidos'), 'B')
  await userEvent.type(within(dialog).getByLabelText('Usuario'), 'luis')
  await userEvent.type(within(dialog).getByLabelText('Correo electrónico'), 'x@example.com')
  await userEvent.selectOptions(within(dialog).getByLabelText('Rol'), 'r-agent')
  await userEvent.click(within(dialog).getByRole('button', { name: 'Crear' }))
  expect(await within(dialog).findByText('Nombre de usuario ya se encuentra registrado.')).toBeInTheDocument()
})

test('required fields and email format', async () => {
  renderWithProviders(withAuth(<UsersPage />), { session: makeSession(['Admin']) })
  await userEvent.click(await screen.findByRole('button', { name: 'Nuevo usuario' }))
  const dialog = screen.getByRole('dialog')
  await userEvent.click(within(dialog).getByRole('button', { name: 'Crear' }))
  expect(within(dialog).getByText('Rellena nombre, apellidos, usuario, correo y rol')).toBeInTheDocument()
  await userEvent.type(within(dialog).getByLabelText('Nombre'), 'A')
  await userEvent.type(within(dialog).getByLabelText('Apellidos'), 'B')
  await userEvent.type(within(dialog).getByLabelText('Usuario'), 'ab')
  await userEvent.type(within(dialog).getByLabelText('Correo electrónico'), 'no-es-correo')
  await userEvent.selectOptions(within(dialog).getByLabelText('Rol'), 'r-agent')
  await userEvent.click(within(dialog).getByRole('button', { name: 'Crear' }))
  expect(within(dialog).getByText('Correo no válido')).toBeInTheDocument()
  expect(api.registerUser).not.toHaveBeenCalled()
})

test('failing to load roles or campaigns is shown', async () => {
  vi.mocked(api.getRoles).mockRejectedValue(new ApiError(500, 'Error', 'Fallo al cargar roles'))
  vi.mocked(api.getCampaigns).mockRejectedValue(new ApiError(500, 'Error', 'Fallo al cargar campañas'))
  renderWithProviders(withAuth(<UsersPage />), { session: makeSession(['Admin']) })
  expect(await screen.findByText(/Fallo al cargar roles/)).toBeInTheDocument()
  expect(await screen.findByText(/Fallo al cargar campañas/)).toBeInTheDocument()
})
