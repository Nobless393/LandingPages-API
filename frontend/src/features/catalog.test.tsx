import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { vi } from 'vitest'
import { ProductsPage } from './products/ProductsPage'
import { CampaignsPage } from './campaigns/CampaignsPage'
import { AuthProvider } from '../auth/AuthProvider'
import { makeSession, renderWithProviders } from '../test/utils'
import * as api from '../api/endpoints'
import { ApiError } from '../api/client'

vi.mock('../api/endpoints')

const withAuth = (ui: React.ReactElement) => <AuthProvider>{ui}</AuthProvider>
const designer = makeSession(['Designer'])

describe('ProductsPage', () => {
  test('lists and adds a product, then refreshes', async () => {
    vi.mocked(api.getProducts)
      .mockResolvedValueOnce([{ id: 1, name: 'Inglés' }])
      .mockResolvedValue([
        { id: 1, name: 'Inglés' },
        { id: 2, name: 'Francés' },
      ])
    vi.mocked(api.addProduct).mockResolvedValue({ id: 2, name: 'Francés' })
    renderWithProviders(withAuth(<ProductsPage />), { session: designer })
    expect(await screen.findByText('Inglés')).toBeInTheDocument()
    await userEvent.type(screen.getByLabelText('Nombre del producto'), 'Francés')
    await userEvent.click(screen.getByRole('button', { name: 'Añadir' }))
    expect(api.addProduct).toHaveBeenCalledWith('Francés')
    expect(await screen.findByText('Francés')).toBeInTheDocument()
  })

  test('shows API error when adding', async () => {
    vi.mocked(api.getProducts).mockResolvedValue([])
    vi.mocked(api.addProduct).mockRejectedValue(new ApiError(409, 'Conflict', 'El producto ya existe'))
    renderWithProviders(withAuth(<ProductsPage />), { session: designer })
    await userEvent.type(await screen.findByLabelText('Nombre del producto'), 'Inglés')
    await userEvent.click(screen.getByRole('button', { name: 'Añadir' }))
    expect(await screen.findByText('El producto ya existe')).toBeInTheDocument()
  })
})

describe('CampaignsPage', () => {
  beforeEach(() => {
    vi.mocked(api.getProducts).mockResolvedValue([
      { id: 1, name: 'Inglés' },
      { id: 2, name: 'Francés' },
    ])
    vi.mocked(api.getCampaigns).mockResolvedValue([
      { id: 10, name: 'Invierno', isActive: true, product: { id: 1, name: 'Inglés' } },
    ])
  })

  test('table shows name, product and state', async () => {
    renderWithProviders(withAuth(<CampaignsPage />), { session: designer })
    const row = (await screen.findByText('Invierno')).closest('tr')!
    expect(within(row).getByText('Inglés')).toBeInTheDocument()
    expect(within(row).getByText('Activa')).toBeInTheDocument()
  })

  test('creates a campaign', async () => {
    vi.mocked(api.addCampaign).mockResolvedValue(11)
    renderWithProviders(withAuth(<CampaignsPage />), { session: designer })
    await userEvent.click(await screen.findByRole('button', { name: 'Nueva campaña' }))
    const dialog = screen.getByRole('dialog')
    await userEvent.type(within(dialog).getByLabelText('Nombre'), 'Verano')
    await userEvent.selectOptions(within(dialog).getByLabelText('Producto'), '2')
    await userEvent.click(within(dialog).getByRole('button', { name: 'Guardar' }))
    expect(api.addCampaign).toHaveBeenCalledWith({ name: 'Verano', isActive: true, productId: 2 })
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
  })

  test('edits a campaign', async () => {
    vi.mocked(api.updateCampaign).mockResolvedValue({ campaignId: 10, name: 'Invierno 2', productId: 1, isActive: false })
    renderWithProviders(withAuth(<CampaignsPage />), { session: designer })
    await userEvent.click(await screen.findByRole('button', { name: 'Editar Invierno' }))
    const dialog = screen.getByRole('dialog')
    const name = within(dialog).getByLabelText('Nombre')
    await userEvent.clear(name)
    await userEvent.type(name, 'Invierno 2')
    await userEvent.click(within(dialog).getByLabelText('Activa'))
    await userEvent.click(within(dialog).getByRole('button', { name: 'Guardar' }))
    expect(api.updateCampaign).toHaveBeenCalledWith(10, { name: 'Invierno 2', isActive: false, productId: 1 })
  })

  test('409 is shown inside the form', async () => {
    vi.mocked(api.addCampaign).mockRejectedValue(new ApiError(409, 'Conflict', 'Ya existe una campaña con ese nombre'))
    renderWithProviders(withAuth(<CampaignsPage />), { session: designer })
    await userEvent.click(await screen.findByRole('button', { name: 'Nueva campaña' }))
    const dialog = screen.getByRole('dialog')
    await userEvent.type(within(dialog).getByLabelText('Nombre'), 'Invierno')
    await userEvent.selectOptions(within(dialog).getByLabelText('Producto'), '1')
    await userEvent.click(within(dialog).getByRole('button', { name: 'Guardar' }))
    expect(await within(dialog).findByText('Ya existe una campaña con ese nombre')).toBeInTheDocument()
  })

  test('product is required', async () => {
    renderWithProviders(withAuth(<CampaignsPage />), { session: designer })
    await userEvent.click(await screen.findByRole('button', { name: 'Nueva campaña' }))
    const dialog = screen.getByRole('dialog')
    await userEvent.type(within(dialog).getByLabelText('Nombre'), 'Sin producto')
    await userEvent.click(within(dialog).getByRole('button', { name: 'Guardar' }))
    expect(within(dialog).getByText('Elige un producto')).toBeInTheDocument()
    expect(api.addCampaign).not.toHaveBeenCalled()
  })

  test('delete asks for confirmation', async () => {
    vi.mocked(api.deleteCampaign).mockResolvedValue(undefined)
    renderWithProviders(withAuth(<CampaignsPage />), { session: designer })
    await userEvent.click(await screen.findByRole('button', { name: 'Eliminar Invierno' }))
    expect(api.deleteCampaign).not.toHaveBeenCalled()
    await userEvent.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Eliminar' }))
    expect(api.deleteCampaign).toHaveBeenCalledWith(10)
  })

  test('delete conflict is shown in the dialog', async () => {
    vi.mocked(api.deleteCampaign).mockRejectedValue(new ApiError(409, 'Conflict', 'La campaña tiene landings asociadas'))
    renderWithProviders(withAuth(<CampaignsPage />), { session: designer })
    await userEvent.click(await screen.findByRole('button', { name: 'Eliminar Invierno' }))
    await userEvent.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Eliminar' }))
    expect(await screen.findByText('La campaña tiene landings asociadas')).toBeInTheDocument()
  })
})
