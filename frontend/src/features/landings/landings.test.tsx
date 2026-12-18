import { fireEvent, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { vi } from 'vitest'
import { LandingsPage } from './LandingsPage'
import { LandingEditor } from './LandingEditor'
import { AuthProvider } from '../../auth/AuthProvider'
import { makeSession, renderWithProviders } from '../../test/utils'
import * as api from '../../api/endpoints'
import type { LandingProd } from '../../api/types'

vi.mock('../../api/endpoints')

const withAuth = (ui: React.ReactElement) => <AuthProvider>{ui}</AuthProvider>
const designer = makeSession(['Designer'])

const landing: LandingProd = {
  id: 'land-1',
  templateName: 'ingles-invierno',
  title: 'Curso de inglés',
  description: 'Aprende inglés',
  image: '/Files/a.png',
  state: true,
  isVisible: true,
  formDefinitionJson: '{"fields":[{"name":"nombre","label":"Nombre","type":"text","required":true}]}',
  campaign: { id: 10, name: 'Invierno', isActive: true },
}

beforeEach(() => {
  vi.mocked(api.getLandings).mockResolvedValue([landing, { ...landing, id: 'land-2', title: 'Oculta', isVisible: false }])
  vi.mocked(api.getLandingAdmin).mockResolvedValue(landing)
  vi.mocked(api.getCampaigns).mockResolvedValue([{ id: 10, name: 'Invierno', isActive: true, product: { id: 1, name: 'Inglés' } }])
  vi.mocked(api.setLandingVisibility).mockResolvedValue({})
  vi.mocked(api.addLanding).mockResolvedValue({} as never)
  vi.mocked(api.updateLanding).mockResolvedValue({} as never)
  vi.mocked(api.deleteLanding).mockResolvedValue(undefined)
})

describe('LandingsPage', () => {
  test('lists landings with campaign and visibility', async () => {
    renderWithProviders(withAuth(<LandingsPage />), { session: designer })
    const row = (await screen.findByText('Curso de inglés')).closest('tr')!
    expect(within(row).getByText('Invierno')).toBeInTheDocument()
    expect(within(row).getByRole('switch', { name: 'Publicada' })).toBeChecked()
    const hidden = screen.getByText('Oculta').closest('tr')!
    expect(within(hidden).getByRole('switch', { name: 'Publicada' })).not.toBeChecked()
  })

  test('toggle calls visibility endpoint', async () => {
    renderWithProviders(withAuth(<LandingsPage />), { session: designer })
    const row = (await screen.findByText('Curso de inglés')).closest('tr')!
    await userEvent.click(within(row).getByRole('switch', { name: 'Publicada' }))
    expect(api.setLandingVisibility).toHaveBeenCalledWith('land-1', false)
  })

  test('public link and delete with confirmation', async () => {
    renderWithProviders(withAuth(<LandingsPage />), { session: designer })
    const row = (await screen.findByText('Curso de inglés')).closest('tr')!
    expect(within(row).getByRole('link', { name: 'Ver' })).toHaveAttribute('href', '/l/id/land-1')
    await userEvent.click(within(row).getByRole('button', { name: 'Eliminar Curso de inglés' }))
    await userEvent.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Eliminar' }))
    expect(api.deleteLanding).toHaveBeenCalledWith('land-1')
  })
})

describe('LandingEditor', () => {
  const renderNew = () =>
    renderWithProviders(withAuth(<LandingEditor />), {
      session: designer,
      route: '/admin/landings/new',
      path: '/admin/landings/new',
      extraRoutes: [{ path: '/admin/landings', element: <p>Listado</p> }],
    })

  test('new landing starts with default form and live preview', async () => {
    renderNew()
    const preview = await screen.findByRole('region', { name: 'Vista previa' })
    expect(within(preview).getByLabelText(/Teléfono/)).toBeInTheDocument()
    await userEvent.click(screen.getByRole('tab', { name: 'Avanzado (JSON)' }))
    const json = screen.getByLabelText('Definición del formulario (JSON)')
    fireEvent.change(json, { target: { value: '{"fields":[{"name":"empresa","label":"Empresa"}]}' } })
    expect(within(preview).getByLabelText('Empresa')).toBeInTheDocument()
  })

  test('invalid JSON shows error and disables save', async () => {
    renderNew()
    await userEvent.click(await screen.findByRole('tab', { name: 'Avanzado (JSON)' }))
    const json = screen.getByLabelText('Definición del formulario (JSON)')
    fireEvent.change(json, { target: { value: '{' } })
    expect(screen.getByText('El JSON del formulario no es válido.')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Guardar' })).toBeDisabled()
    await userEvent.click(screen.getByRole('tab', { name: 'Campos' }))
    expect(screen.getByText('Corrige el JSON en la pestaña Avanzado para seguir con el editor visual')).toBeInTheDocument()
  })

  test('creates a landing with image', async () => {
    renderNew()
    await userEvent.type(await screen.findByLabelText('Título'), 'Curso nuevo')
    await userEvent.type(screen.getByLabelText('Descripción'), 'Descripción nueva')
    await userEvent.type(screen.getByLabelText('Nombre interno (plantilla)'), 'curso-nuevo')
    await userEvent.selectOptions(screen.getByLabelText('Campaña'), '10')
    const file = new File([new Uint8Array(100)], 'foto.png', { type: 'image/png' })
    await userEvent.upload(screen.getByLabelText('Imagen'), file)
    await userEvent.click(screen.getByRole('button', { name: 'Guardar' }))
    expect(api.addLanding).toHaveBeenCalledWith(
      expect.objectContaining({
        title: 'Curso nuevo',
        description: 'Descripción nueva',
        templateName: 'curso-nuevo',
        campaignId: 10,
        state: true,
        image: file,
      }),
    )
    expect(await screen.findByText('Listado')).toBeInTheDocument()
  })

  test('rejects wrong image type or size', async () => {
    renderNew()
    const big = new File([new Uint8Array(3 * 1024 * 1024 + 1)], 'big.png', { type: 'image/png' })
    await userEvent.upload(await screen.findByLabelText('Imagen'), big)
    expect(screen.getByText('La imagen debe ser PNG, JPG o WebP y pesar menos de 3 MB')).toBeInTheDocument()
    const gif = new File([new Uint8Array(10)], 'a.gif', { type: 'image/gif' })
    fireEvent.change(screen.getByLabelText('Imagen'), { target: { files: [gif] } })
    expect(screen.getByText('La imagen debe ser PNG, JPG o WebP y pesar menos de 3 MB')).toBeInTheDocument()
  })

  test('edit loads the landing and saves without image', async () => {
    renderWithProviders(withAuth(<LandingEditor />), {
      session: designer,
      route: '/admin/landings/land-1',
      path: '/admin/landings/:landingId',
      extraRoutes: [{ path: '/admin/landings', element: <p>Listado</p> }],
    })
    expect(await screen.findByDisplayValue('Curso de inglés')).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Guardar' }))
    expect(api.updateLanding).toHaveBeenCalledWith('land-1', expect.objectContaining({ title: 'Curso de inglés', image: null }))
  })
})

test('a background reload does not overwrite what the user is typing', async () => {
  const { focusManager } = await import('@tanstack/react-query')
  renderWithProviders(withAuth(<LandingEditor />), {
    session: designer,
    route: '/admin/landings/land-1',
    path: '/admin/landings/:landingId',
  })
  const title = await screen.findByDisplayValue('Curso de inglés')
  await userEvent.clear(title)
  await userEvent.type(title, 'Título editado')
  vi.mocked(api.getLandingAdmin).mockResolvedValue({ ...landing, title: 'Título del servidor' })
  focusManager.setFocused(false)
  focusManager.setFocused(true)
  await new Promise((r) => setTimeout(r, 50))
  expect(screen.getByLabelText('Título')).toHaveValue('Título editado')
})

describe('LandingEditor visual builder', () => {
  const renderNew = () =>
    renderWithProviders(withAuth(<LandingEditor />), {
      session: designer,
      route: '/admin/landings/new',
      path: '/admin/landings/new',
      extraRoutes: [{ path: '/admin/landings', element: <p>Listado</p> }],
    })

  test('fields tab is the default and a preset updates preview and JSON', async () => {
    renderNew()
    expect(await screen.findByRole('tab', { name: 'Campos' })).toHaveAttribute('aria-selected', 'true')
    await userEvent.click(screen.getByRole('button', { name: '+ País y ciudad' }))
    const preview = screen.getByRole('region', { name: 'Vista previa' })
    expect(within(preview).getByLabelText('Ciudad')).toBeInTheDocument()
    await userEvent.click(screen.getByRole('tab', { name: 'Avanzado (JSON)' }))
    expect((screen.getByLabelText('Definición del formulario (JSON)') as HTMLTextAreaElement).value).toContain('"type": "city"')
  })

  test('builder errors disable save', async () => {
    renderNew()
    await userEvent.clear(await screen.findByLabelText('Etiqueta del campo 1'))
    expect(screen.getByText('Escribe una etiqueta')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Guardar' })).toBeDisabled()
  })

  test('existing landing with broken JSON opens on the advanced tab', async () => {
    vi.mocked(api.getLandingAdmin).mockResolvedValue({ ...landing, formDefinitionJson: '{roto' })
    renderWithProviders(withAuth(<LandingEditor />), {
      session: designer,
      route: '/admin/landings/land-1',
      path: '/admin/landings/:landingId',
    })
    expect(await screen.findByRole('tab', { name: 'Avanzado (JSON)' })).toHaveAttribute('aria-selected', 'true')
    expect(screen.getByLabelText('Definición del formulario (JSON)')).toHaveValue('{roto')
  })

  test('saving keeps the JSON as written and warns about parts the visual editor ignores', async () => {
    const raw = '{"fields":[{"name":"empresa","label":"Empresa","placeholder":"ACME"}]}'
    vi.mocked(api.getLandingAdmin).mockResolvedValue({ ...landing, formDefinitionJson: raw })
    renderWithProviders(withAuth(<LandingEditor />), {
      session: designer,
      route: '/admin/landings/land-1',
      path: '/admin/landings/:landingId',
      extraRoutes: [{ path: '/admin/landings', element: <p>Listado</p> }],
    })
    expect(await screen.findByLabelText('Etiqueta del campo 1')).toHaveValue('Empresa')
    expect(screen.getByText(/propiedad "placeholder"/)).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Guardar' }))
    expect(JSON.parse(vi.mocked(api.updateLanding).mock.lastCall![1].formDefinitionJson)).toEqual(JSON.parse(raw))
  })

  test('existing field keeps its name when the label changes', async () => {
    renderWithProviders(withAuth(<LandingEditor />), {
      session: designer,
      route: '/admin/landings/land-1',
      path: '/admin/landings/:landingId',
      extraRoutes: [{ path: '/admin/landings', element: <p>Listado</p> }],
    })
    const label = await screen.findByLabelText('Etiqueta del campo 1')
    await userEvent.clear(label)
    await userEvent.type(label, 'Tu nombre')
    await userEvent.click(screen.getByRole('button', { name: 'Guardar' }))
    const saved = JSON.parse(vi.mocked(api.updateLanding).mock.lastCall![1].formDefinitionJson)
    expect(saved.fields[0]).toMatchObject({ name: 'nombre', label: 'Tu nombre' })
  })

  test('JSON tab explains builder errors', async () => {
    renderNew()
    await userEvent.click(await screen.findByRole('tab', { name: 'Avanzado (JSON)' }))
    fireEvent.change(screen.getByLabelText('Definición del formulario (JSON)'), { target: { value: '{"fields":[]}' } })
    expect(screen.getByText('Añade al menos un campo')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Guardar' })).toBeDisabled()
  })
})
