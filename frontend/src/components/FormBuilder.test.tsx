import { useState } from 'react'
import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { vi } from 'vitest'
import { FormBuilder } from './FormBuilder'
import type { FormField } from '../domain/formSchema'

// Envoltorio con estado: el componente es controlado.
function Harness({ initial, spy }: { initial: FormField[]; spy?: (f: FormField[]) => void }) {
  const [fields, setFields] = useState(initial)
  return (
    <FormBuilder
      fields={fields}
      onChange={(f) => {
        spy?.(f)
        setFields(f)
      }}
    />
  )
}

const nombre: FormField = { name: 'nombre', label: 'Nombre completo', type: 'text', required: true }

test('preset adds a field and then is disabled', async () => {
  const spy = vi.fn()
  render(<Harness initial={[nombre]} spy={spy} />)
  await userEvent.click(screen.getByRole('button', { name: '+ Correo' }))
  expect(spy).toHaveBeenLastCalledWith([nombre, { name: 'email', label: 'Correo electrónico', type: 'email', required: true }])
  expect(screen.getByRole('button', { name: '+ Correo' })).toBeDisabled()
  expect(screen.getByRole('button', { name: '+ Nombre' })).toBeDisabled()
})

test('editing the label updates label and name', async () => {
  const spy = vi.fn()
  render(<Harness initial={[nombre]} spy={spy} />)
  const input = screen.getByLabelText('Etiqueta del campo 1')
  await userEvent.clear(input)
  await userEvent.type(input, 'Tu nombre')
  expect(spy.mock.lastCall![0][0]).toMatchObject({ label: 'Tu nombre', name: 'tu_nombre' })
  expect(screen.getByText('tu_nombre')).toBeInTheDocument()
})

test('select type shows options editor', async () => {
  const spy = vi.fn()
  render(<Harness initial={[nombre]} spy={spy} />)
  await userEvent.selectOptions(screen.getByLabelText('Tipo del campo 1'), 'select')
  expect(screen.getByText('Añade al menos una opción')).toBeInTheDocument()
  await userEvent.type(screen.getByLabelText('Nueva opción del campo 1'), 'Pro{Enter}')
  expect(spy.mock.lastCall![0][0]).toMatchObject({ type: 'select', options: ['Pro'] })
  expect(screen.queryByText('Añade al menos una opción')).not.toBeInTheDocument()
  await userEvent.click(screen.getByRole('button', { name: 'Quitar opción Pro' }))
  expect(spy.mock.lastCall![0][0].options).toEqual([])
})

test('required checkbox', async () => {
  const spy = vi.fn()
  render(<Harness initial={[nombre]} spy={spy} />)
  await userEvent.click(screen.getByLabelText('Obligatorio: Nombre completo'))
  expect(spy.mock.lastCall![0][0].required).toBe(false)
})

test('move and delete', async () => {
  const spy = vi.fn()
  const email: FormField = { name: 'email', label: 'Correo', type: 'email', required: true }
  render(<Harness initial={[nombre, email]} spy={spy} />)
  expect(screen.getByRole('button', { name: 'Subir Nombre completo' })).toBeDisabled()
  await userEvent.click(screen.getByRole('button', { name: 'Subir Correo' }))
  expect(spy.mock.lastCall![0].map((f: FormField) => f.name)).toEqual(['email', 'nombre'])
  await userEvent.click(screen.getByRole('button', { name: 'Eliminar Correo' }))
  expect(spy.mock.lastCall![0].map((f: FormField) => f.name)).toEqual(['nombre'])
})

test('blank field and empty list messages', async () => {
  render(<Harness initial={[nombre]} />)
  await userEvent.click(screen.getByRole('button', { name: 'Eliminar Nombre completo' }))
  expect(screen.getByText('Añade al menos un campo')).toBeInTheDocument()
  await userEvent.click(screen.getByRole('button', { name: '+ Campo en blanco' }))
  const list = screen.getByRole('list', { name: 'Campos del formulario' })
  expect(within(list).getAllByRole('listitem')).toHaveLength(1)
  expect(screen.getByLabelText('Etiqueta del campo 1')).toHaveValue('Nuevo campo')
})

test('row error for empty label', async () => {
  render(<Harness initial={[nombre]} />)
  await userEvent.clear(screen.getByLabelText('Etiqueta del campo 1'))
  expect(screen.getByText('Escribe una etiqueta')).toBeInTheDocument()
})

test('locked names do not change when relabelling', async () => {
  const spy = vi.fn()
  function Locked() {
    const [fields, setFields] = useState([nombre])
    return <FormBuilder fields={fields} lockedNames={['nombre']} onChange={(x) => { spy(x); setFields(x) }} />
  }
  render(<Locked />)
  await userEvent.type(screen.getByLabelText('Etiqueta del campo 1'), ' y apellidos')
  expect(spy.mock.lastCall![0][0]).toMatchObject({ label: 'Nombre completo y apellidos', name: 'nombre' })
})

test('duplicate options can be removed one at a time', async () => {
  const spy = vi.fn()
  render(<Harness initial={[{ ...nombre, type: 'select', options: ['A', 'A'] }]} spy={spy} />)
  await userEvent.click(screen.getAllByRole('button', { name: 'Quitar opción A' })[0])
  expect(spy.mock.lastCall![0][0].options).toEqual(['A'])
})
