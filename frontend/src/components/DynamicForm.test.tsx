import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { vi } from 'vitest'
import { DynamicForm } from './DynamicForm'
import type { FormField } from '../domain/formSchema'
import { renderWithProviders } from '../test/utils'
import * as api from '../api/endpoints'

vi.mock('../api/endpoints')

const fields: FormField[] = [
  { name: 'nombre', label: 'Nombre', type: 'text', required: true },
  { name: 'email', label: 'Correo', type: 'email', required: true },
  { name: 'acepta', label: 'Quiero novedades', type: 'checkbox', required: false },
]

beforeEach(() => {
  vi.mocked(api.getCountries).mockResolvedValue([
    { id: 'CO', value: 'Colombia' },
    { id: 'ES', value: 'España' },
  ])
  vi.mocked(api.getCities).mockResolvedValue([{ id: 'VLC', value: 'Valencia' }])
  vi.mocked(api.getIdTypes).mockResolvedValue([])
})

test('renders one input per field with its label', () => {
  renderWithProviders(<DynamicForm fields={fields} onSubmit={vi.fn()} />)
  expect(screen.getByLabelText(/Nombre/)).toBeInTheDocument()
  expect(screen.getByLabelText(/Correo/)).toHaveAttribute('type', 'email')
  expect(screen.getByLabelText('Quiero novedades')).toHaveAttribute('type', 'checkbox')
})

test('required empty field blocks submit', async () => {
  const onSubmit = vi.fn()
  renderWithProviders(<DynamicForm fields={fields} onSubmit={onSubmit} />)
  await userEvent.click(screen.getByRole('button', { name: 'Enviar' }))
  expect(screen.getAllByText('Este campo es obligatorio')).toHaveLength(2)
  expect(onSubmit).not.toHaveBeenCalled()
})

test('invalid email', async () => {
  const onSubmit = vi.fn()
  renderWithProviders(<DynamicForm fields={fields} onSubmit={onSubmit} />)
  await userEvent.type(screen.getByLabelText(/Nombre/), 'Ana')
  await userEvent.type(screen.getByLabelText(/Correo/), 'no-es-correo')
  await userEvent.click(screen.getByRole('button', { name: 'Enviar' }))
  expect(screen.getByText('Correo no válido')).toBeInTheDocument()
  expect(onSubmit).not.toHaveBeenCalled()
})

test('valid submit sends trimmed values', async () => {
  const onSubmit = vi.fn().mockResolvedValue(undefined)
  renderWithProviders(<DynamicForm fields={fields} onSubmit={onSubmit} />)
  await userEvent.type(screen.getByLabelText(/Nombre/), '  Ana  ')
  await userEvent.type(screen.getByLabelText(/Correo/), 'ana@example.com')
  await userEvent.click(screen.getByLabelText('Quiero novedades'))
  await userEvent.click(screen.getByRole('button', { name: 'Enviar' }))
  expect(onSubmit).toHaveBeenCalledWith({ nombre: 'Ana', email: 'ana@example.com', acepta: true })
})

test('city is enabled after choosing a country and loads its cities', async () => {
  const geo: FormField[] = [
    { name: 'pais', label: 'País', type: 'country', required: false },
    { name: 'ciudad', label: 'Ciudad', type: 'city', required: false },
  ]
  renderWithProviders(<DynamicForm fields={geo} onSubmit={vi.fn()} />)
  const city = screen.getByLabelText('Ciudad')
  expect(city).toBeDisabled()
  await screen.findByRole('option', { name: 'España' })
  await userEvent.selectOptions(screen.getByLabelText('País'), 'ES')
  await waitFor(() => expect(city).toBeEnabled())
  expect(api.getCities).toHaveBeenCalledWith('ES')
  expect(await screen.findByRole('option', { name: 'Valencia' })).toBeInTheDocument()
})

test('preview mode does not call catalogs and disables submit', () => {
  renderWithProviders(
    <DynamicForm fields={[{ name: 'pais', label: 'País', type: 'country', required: false }]} onSubmit={vi.fn()} preview />,
  )
  expect(api.getCountries).not.toHaveBeenCalled()
  expect(screen.getByRole('button', { name: 'Enviar' })).toBeDisabled()
})

test('catalog fields are sent with their display text', async () => {
  const onSubmit = vi.fn().mockResolvedValue(undefined)
  const geo: FormField[] = [
    { name: 'pais', label: 'País', type: 'country', required: true },
    { name: 'ciudad', label: 'Ciudad', type: 'city', required: false },
  ]
  renderWithProviders(<DynamicForm fields={geo} onSubmit={onSubmit} />)
  await screen.findByRole('option', { name: 'España' })
  await userEvent.selectOptions(screen.getByLabelText(/País/), 'ES')
  await screen.findByRole('option', { name: 'Valencia' })
  await userEvent.selectOptions(screen.getByLabelText('Ciudad'), 'VLC')
  await userEvent.click(screen.getByRole('button', { name: 'Enviar' }))
  expect(onSubmit).toHaveBeenCalledWith({ pais: 'España', ciudad: 'Valencia' })
})
