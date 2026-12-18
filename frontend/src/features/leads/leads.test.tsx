import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { vi } from 'vitest'
import { LeadsPage } from './LeadsPage'
import { LeadDetailPage } from './LeadDetailPage'
import { AuthProvider } from '../../auth/AuthProvider'
import { makeSession, renderWithProviders } from '../../test/utils'
import * as api from '../../api/endpoints'
import { ApiError } from '../../api/client'
import type { LeadDto, LeadTempDto, UserResponse } from '../../api/types'

vi.mock('../../api/endpoints')

const withAuth = (ui: React.ReactElement) => <AuthProvider>{ui}</AuthProvider>

const lead = (over: Partial<LeadDto>): LeadDto => ({
  leadId: 'lead-1',
  landing: {
    id: 'land-1',
    templateName: 'ingles',
    title: 'Curso de inglés',
    description: '',
    state: true,
  },
  campaign: { id: 10, name: 'Invierno', isActive: true },
  assignedTo: null,
  mangementLeadId: 1,
  managementName: 'Nuevo',
  responseDataJson: '{"nombre":"Ana","email":"ana@example.com"}',
  ...over,
})

const user = (over: Partial<UserResponse>): UserResponse => ({
  userId: 'agent-1',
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

describe('LeadsPage', () => {
  beforeEach(() => {
    vi.mocked(api.getLeads).mockResolvedValue([
      lead({}),
      lead({
        leadId: 'lead-2',
        mangementLeadId: 3,
        managementName: 'Interesado',
        assignedTo: 'agent-1',
        campaign: { id: 11, name: 'Verano', isActive: true },
        responseDataJson: '{"nombre":"Pedro"}',
      }),
    ])
    vi.mocked(api.getUsers).mockResolvedValue([user({})])
    vi.mocked(api.getLeadsAssignedTo).mockResolvedValue([])
  })

  test('manager sees all leads and can filter', async () => {
    renderWithProviders(withAuth(<LeadsPage />), {
      session: makeSession(['Manager']),
    })
    expect(await screen.findByText('Ana')).toBeInTheDocument()
    expect(screen.getByText('Pedro')).toBeInTheDocument()
    expect(screen.getByText('Luis Gómez')).toBeInTheDocument()

    await userEvent.selectOptions(screen.getByLabelText('Estado'), '3')
    expect(screen.queryByText('Ana')).not.toBeInTheDocument()
    expect(screen.getByText('Pedro')).toBeInTheDocument()

    await userEvent.selectOptions(screen.getByLabelText('Estado'), '')
    await userEvent.selectOptions(screen.getByLabelText('Asignación'), 'unassigned')
    expect(screen.getByText('Ana')).toBeInTheDocument()
    expect(screen.queryByText('Pedro')).not.toBeInTheDocument()

    await userEvent.selectOptions(screen.getByLabelText('Asignación'), '')
    await userEvent.selectOptions(screen.getByLabelText('Campaña'), '11')
    expect(screen.queryByText('Ana')).not.toBeInTheDocument()
  })

  test('pipeline counts each status and filters the table when a status is pressed', async () => {
    renderWithProviders(withAuth(<LeadsPage />), {
      session: makeSession(['Manager']),
    })
    await screen.findByText('Ana')
    const pipeline = screen.getByRole('region', { name: 'Embudo de leads' })
    const interesado = within(pipeline).getByRole('button', {
      name: /Interesado\s*1/,
    })
    expect(within(pipeline).getByRole('button', { name: /Nuevo\s*1/ })).toHaveAttribute('aria-pressed', 'false')

    await userEvent.click(interesado)
    expect(interesado).toHaveAttribute('aria-pressed', 'true')
    expect(screen.getByLabelText('Estado')).toHaveValue('3')
    expect(screen.queryByText('Ana')).not.toBeInTheDocument()
    expect(screen.getByText('Pedro')).toBeInTheDocument()

    await userEvent.click(interesado)
    expect(screen.getByLabelText('Estado')).toHaveValue('')
    expect(screen.getByText('Ana')).toBeInTheDocument()
  })

  test('agent only loads own leads and has no assignment filter', async () => {
    vi.mocked(api.getLeadsAssignedTo).mockResolvedValue([
      {
        ...lead({ responseDataJson: '{"nombre":"Marta"}' }),
        landing: { id: 'land-1', templateName: 'ingles' },
        lastModified: null,
      },
    ])
    renderWithProviders(withAuth(<LeadsPage />), {
      session: makeSession(['Agent'], 'agent-1'),
    })
    expect(await screen.findByText('Marta')).toBeInTheDocument()
    expect(api.getLeadsAssignedTo).toHaveBeenCalledWith('agent-1')
    expect(api.getLeads).not.toHaveBeenCalled()
    expect(api.getUsers).not.toHaveBeenCalled()
    expect(screen.queryByLabelText('Asignación')).not.toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Mis leads' })).toBeInTheDocument()
  })

  test('rows link to detail', async () => {
    renderWithProviders(withAuth(<LeadsPage />), {
      session: makeSession(['Manager']),
    })
    const row = (await screen.findByText('Ana')).closest('tr')!
    expect(within(row).getByRole('link', { name: 'Ver' })).toHaveAttribute('href', '/admin/leads/lead-1')
  })
})

describe('LeadDetailPage', () => {
  const detail = (over: Partial<LeadTempDto> = {}): LeadTempDto => ({
    leadId: 'lead-1',
    landing: { id: 'land-1', templateName: 'ingles' },
    campaign: { id: 10, name: 'Invierno', isActive: true },
    assignedTo: null,
    mangementLeadId: 4,
    managementName: 'Propuesta enviada',
    responseDataJson: '{"nombre":"Ana","acepta":true}',
    lastModified: null,
    ...over,
  })

  const renderDetail = (roles: string[], userId = 'user-1') =>
    renderWithProviders(withAuth(<LeadDetailPage />), {
      session: makeSession(roles, userId),
      route: '/admin/leads/lead-1',
      path: '/admin/leads/:leadId',
    })

  beforeEach(() => {
    vi.mocked(api.getLeadById).mockResolvedValue(detail())
    vi.mocked(api.getLeadHistory).mockResolvedValue([
      {
        id: 2,
        leadId: 'lead-1',
        managementLeadId: 4,
        description: 'Enviada propuesta',
        lastModified: '2026-12-10T10:00:00Z',
      },
      {
        id: 1,
        leadId: 'lead-1',
        managementLeadId: 1,
        description: 'Nuevo registro',
        lastModified: '2026-12-01T10:00:00Z',
      },
    ])
    vi.mocked(api.getUsers).mockResolvedValue([
      user({}),
      user({
        userId: 'agent-2',
        name: 'Otra',
        lastName: 'Campaña',
        campaigns: [],
      }),
      user({
        userId: 'agent-3',
        name: 'Inactivo',
        lastName: 'X',
        isActive: false,
      }),
    ])
    vi.mocked(api.addLeadHistory).mockResolvedValue(3)
    vi.mocked(api.assignLead).mockResolvedValue('ok')
  })

  test('shows form data and history newest first', async () => {
    renderDetail(['Manager'])
    expect(await screen.findByRole('heading', { name: 'Ana' })).toBeInTheDocument()
    expect(screen.getByText('Ana', { selector: 'dd' })).toBeInTheDocument()
    expect(screen.getByText('Sí', { selector: 'dd' })).toBeInTheDocument()
    const items = within(await screen.findByRole('list', { name: 'Historial' })).getAllByRole('listitem')
    expect(items[0]).toHaveTextContent('Enviada propuesta')
    expect(items[1]).toHaveTextContent('Nuevo registro')
  })

  test('raw response data is shown as text', async () => {
    vi.mocked(api.getLeadById).mockResolvedValue(detail({ responseDataJson: 'texto libre' }))
    renderDetail(['Manager'])
    expect(await screen.findByText('texto libre', { selector: 'pre' })).toBeInTheDocument()
  })

  test('only allowed next statuses are offered and description is required', async () => {
    renderDetail(['Agent'])
    const select = await screen.findByLabelText('Nuevo estado')
    const options = within(select)
      .getAllByRole('option')
      .map((o) => o.textContent)
    expect(options).toEqual([
      'Selecciona…',
      'Negociación',
      'Cerrado - ganado',
      'Cerrado - perdido',
      'Contactar nuevamente',
    ])
    await userEvent.selectOptions(select, '5')
    await userEvent.click(screen.getByRole('button', { name: 'Registrar gestión' }))
    expect(screen.getByText('Describe la gestión realizada')).toBeInTheDocument()
    await userEvent.type(screen.getByLabelText('Descripción'), 'Llamada hecha')
    await userEvent.click(screen.getByRole('button', { name: 'Registrar gestión' }))
    expect(api.addLeadHistory).toHaveBeenCalledWith({
      leadId: 'lead-1',
      managementLeadId: 5,
      description: 'Llamada hecha',
    })
  })

  test('closed lead has no management form', async () => {
    vi.mocked(api.getLeadById).mockResolvedValue(detail({ mangementLeadId: 6, managementName: 'Cerrado - ganado' }))
    renderDetail(['Manager'])
    expect(await screen.findByText('Este lead está cerrado')).toBeInTheDocument()
    expect(screen.queryByLabelText('Nuevo estado')).not.toBeInTheDocument()
  })

  test('manager assigns to active users of the campaign only', async () => {
    renderDetail(['Manager'])
    const select = await screen.findByLabelText('Asesor asignado')
    await screen.findByRole('option', { name: 'Luis Gómez' })
    const names = within(select)
      .getAllByRole('option')
      .map((o) => o.textContent)
    expect(names).toEqual(['Sin asignar', 'Luis Gómez'])
    await userEvent.selectOptions(select, 'agent-1')
    await userEvent.click(screen.getByRole('button', { name: 'Asignar' }))
    expect(api.assignLead).toHaveBeenCalledWith({
      leadId: 'lead-1',
      userId: 'agent-1',
    })
  })

  test('agent cannot assign', async () => {
    renderDetail(['Agent'])
    await screen.findByRole('heading', { name: 'Ana' })
    expect(screen.queryByLabelText('Asesor asignado')).not.toBeInTheDocument()
    expect(api.getUsers).not.toHaveBeenCalled()
  })

  test('403 and 404', async () => {
    vi.mocked(api.getLeadById).mockRejectedValue(new ApiError(403, 'Forbidden'))
    const { unmount } = renderDetail(['Agent'])
    expect(await screen.findByText('No tienes acceso a este lead')).toBeInTheDocument()
    unmount()
    vi.mocked(api.getLeadById).mockRejectedValue(new ApiError(404, 'Not Found'))
    renderDetail(['Agent'])
    expect(await screen.findByText('Lead no encontrado')).toBeInTheDocument()
  })
})
