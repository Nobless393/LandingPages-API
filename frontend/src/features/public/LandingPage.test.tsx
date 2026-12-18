import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { vi } from 'vitest'
import { LandingPage } from './LandingPage'
import { renderWithProviders } from '../../test/utils'
import * as api from '../../api/endpoints'
import { ApiError } from '../../api/client'
import type { LandingProd } from '../../api/types'
import { config } from '../../config'

vi.mock('../../api/endpoints')

const landing: LandingProd = {
  id: 'land-1',
  templateName: 'curso-ingles',
  title: 'Curso de inglés',
  description: 'Aprende inglés en 3 meses',
  image: '/Files/abc.png',
  state: true,
  isVisible: true,
  formDefinitionJson: JSON.stringify({
    fields: [
      { name: 'nombre', label: 'Nombre', type: 'text', required: true },
      { name: 'email', label: 'Correo', type: 'email', required: true },
    ],
  }),
  campaign: { id: 7, name: 'Invierno', isActive: true },
}

function renderByProduct() {
  return renderWithProviders(<LandingPage />, { route: '/l/Ingles', path: '/l/:productName' })
}

async function fillForm() {
  await userEvent.type(await screen.findByLabelText(/Nombre/), 'Ana')
  await userEvent.type(screen.getByLabelText(/Correo/), 'ana@example.com')
}

beforeEach(() => {
  vi.mocked(api.getPublicLandingByProduct).mockResolvedValue(landing)
  vi.mocked(api.getPublicLandingById).mockResolvedValue(landing)
  vi.mocked(api.addLead).mockResolvedValue({} as never)
  vi.mocked(api.registerCookie).mockResolvedValue(undefined)
})

test('shows title, description and image', async () => {
  renderByProduct()
  expect(await screen.findByRole('heading', { name: 'Curso de inglés' })).toBeInTheDocument()
  expect(screen.getByText('Aprende inglés en 3 meses')).toBeInTheDocument()
  expect(screen.getByRole('img')).toHaveAttribute('src', `${config.apiUrl}/Files/abc.png`)
  expect(api.getPublicLandingByProduct).toHaveBeenCalledWith('Ingles')
})

test('loads by id on /l/id/:landingId', async () => {
  renderWithProviders(<LandingPage />, { route: '/l/id/land-1', path: '/l/id/:landingId' })
  expect(await screen.findByRole('heading', { name: 'Curso de inglés' })).toBeInTheDocument()
  expect(api.getPublicLandingById).toHaveBeenCalledWith('land-1')
})

test.each([
  ['hidden', { isVisible: false }],
  ['inactive', { state: false }],
  ['campaign inactive', { campaign: { id: 7, name: 'Invierno', isActive: false } }],
])('%s landing is not available', async (_, patch) => {
  vi.mocked(api.getPublicLandingByProduct).mockResolvedValue({ ...landing, ...patch })
  renderByProduct()
  expect(await screen.findByText('Esta página no está disponible')).toBeInTheDocument()
})

test('404 is not available', async () => {
  vi.mocked(api.getPublicLandingByProduct).mockRejectedValue(new ApiError(404, 'Not Found'))
  renderByProduct()
  expect(await screen.findByText('Esta página no está disponible')).toBeInTheDocument()
})

test('API down shows connection message', async () => {
  vi.mocked(api.getPublicLandingByProduct).mockRejectedValue(new ApiError(0, 'No se puede conectar con la API'))
  renderByProduct()
  expect(await screen.findByText('No se puede conectar con la API')).toBeInTheDocument()
})

test('terms must be accepted', async () => {
  renderByProduct()
  await fillForm()
  await userEvent.click(screen.getByRole('button', { name: 'Enviar' }))
  expect(screen.getByText('Debes aceptar los términos')).toBeInTheDocument()
  expect(api.addLead).not.toHaveBeenCalled()
})

test('valid submit sends the lead and thanks', async () => {
  renderByProduct()
  await fillForm()
  await userEvent.click(screen.getByLabelText(/Acepto los términos/))
  await userEvent.click(screen.getByRole('button', { name: 'Enviar' }))
  expect(api.addLead).toHaveBeenCalledWith({
    landingId: 'land-1',
    campaignId: 7,
    assignedTo: null,
    managementLeadId: 1,
    responseDataJson: JSON.stringify({ nombre: 'Ana', email: 'ana@example.com' }),
    productId: null,
    hasAcceptedTerms: true,
  })
  expect(await screen.findByText('¡Gracias! Te contactaremos pronto.')).toBeInTheDocument()
})

test('429 asks to wait', async () => {
  vi.mocked(api.addLead).mockRejectedValue(new ApiError(429, 'Too Many Requests'))
  renderByProduct()
  await fillForm()
  await userEvent.click(screen.getByLabelText(/Acepto los términos/))
  await userEvent.click(screen.getByRole('button', { name: 'Enviar' }))
  expect(await screen.findByText('Has enviado demasiadas solicitudes. Inténtalo en un minuto.')).toBeInTheDocument()
})

test('cookie banner registers consent once', async () => {
  const { unmount } = renderByProduct()
  await userEvent.click(await screen.findByRole('button', { name: 'Aceptar cookies' }))
  expect(api.registerCookie).toHaveBeenCalledWith(expect.objectContaining({ accepted: true }))
  expect(localStorage.getItem('lp_cookie_consent')).toBe('accepted')
  expect(screen.queryByRole('button', { name: 'Aceptar cookies' })).not.toBeInTheDocument()
  unmount()
  renderByProduct()
  await screen.findByRole('heading', { name: 'Curso de inglés' })
  expect(screen.queryByRole('button', { name: 'Aceptar cookies' })).not.toBeInTheDocument()
})

test('rejecting cookies is also recorded', async () => {
  renderByProduct()
  await userEvent.click(await screen.findByRole('button', { name: 'Rechazar' }))
  expect(api.registerCookie).toHaveBeenCalledWith(expect.objectContaining({ accepted: false }))
  expect(localStorage.getItem('lp_cookie_consent')).toBe('rejected')
})

test.each([401, 403])('API key rejected (%i) explains the configuration problem', async (status) => {
  vi.mocked(api.getPublicLandingByProduct).mockRejectedValue(new ApiError(status, 'Unauthorized'))
  renderByProduct()
  expect(await screen.findByText('La landing no puede leer la API')).toBeInTheDocument()
  expect(screen.getByText(/VITE_API_KEY/)).toBeInTheDocument()
})
