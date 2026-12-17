import type { FormField } from './formSchema'
import { parseFormDefinition } from './formSchema'
import {
  addFields,
  findUnsupported,
  PRESETS,
  presetUsed,
  relabel,
  serializeFields,
  slugify,
  uniqueName,
  validateBuilder,
} from './formBuilder'

const f = (name: string, label = name, extra: Partial<FormField> = {}): FormField => ({
  name,
  label,
  type: 'text',
  required: false,
  ...extra,
})

describe('slugify', () => {
  test.each([
    ['Nombre completo', 'nombre_completo'],
    ['¿Año de nacimiento?', 'ano_de_nacimiento'],
    ['  Correo   electrónico ', 'correo_electronico'],
    ['!!!', 'campo'],
    ['', 'campo'],
    ['123 calle', 'campo_123_calle'],
  ])('%j -> %j', (label, name) => expect(slugify(label)).toBe(name))
})

test('uniqueName', () => {
  expect(uniqueName('email', [])).toBe('email')
  expect(uniqueName('email', ['email', 'email_2'])).toBe('email_3')
})

test('relabel updates label and keeps names unique', () => {
  const fields = [f('correo', 'Correo'), f('telefono', 'Teléfono')]
  const r = relabel(fields, 1, 'Correo')
  expect(r[1]).toMatchObject({ label: 'Correo', name: 'correo_2' })
  expect(r[0]).toBe(fields[0])
})

test('relabel keeps its own name when unchanged slug', () => {
  const fields = [f('correo', 'Correo')]
  expect(relabel(fields, 0, 'CORREO')[0].name).toBe('correo')
})

test('presets: ubicacion adds country and city, then counts as used', () => {
  const ubic = PRESETS.find((p) => p.id === 'ubicacion')!
  const r = addFields([], ubic.fields)
  expect(r.map((x) => x.type)).toEqual(['country', 'city'])
  expect(presetUsed(ubic, r)).toBe(true)
  expect(presetUsed(PRESETS.find((p) => p.id === 'email')!, r)).toBe(false)
})

test('addFields renames clashes', () => {
  const r = addFields([f('campo', 'Campo')], [f('campo', 'Campo')])
  expect(r.map((x) => x.name)).toEqual(['campo', 'campo_2'])
})

test('preset ids', () => {
  expect(PRESETS.map((p) => p.id)).toEqual(['nombre', 'email', 'telefono', 'ubicacion', 'documento', 'mensaje', 'novedades'])
})

describe('validateBuilder', () => {
  test('ok', () => expect(validateBuilder([f('a', 'A')])).toEqual({ byIndex: {} }))
  test('empty list', () => expect(validateBuilder([]).general).toBe('Añade al menos un campo'))
  test('empty label', () => expect(validateBuilder([f('a', ' ')]).byIndex[0]).toBe('Escribe una etiqueta'))
  test('select without options', () =>
    expect(validateBuilder([f('p', 'Plan', { type: 'select', options: [] })]).byIndex[0]).toBe(
      'Añade al menos una opción',
    ))
  test('city without country', () =>
    expect(validateBuilder([f('c', 'Ciudad', { type: 'city' })]).general).toBe(
      'El campo Ciudad necesita un campo País',
    ))
})

test('serializeFields round-trips through parseFormDefinition', () => {
  const fields: FormField[] = [
    f('nombre', 'Nombre', { required: true }),
    f('plan', 'Plan', { type: 'select', options: ['Básico', 'Pro'] }),
  ]
  const json = serializeFields(fields)
  expect(json).toContain('\n  ')
  expect(parseFormDefinition(json)).toEqual({ fields })
  expect(JSON.parse(json).fields[0]).not.toHaveProperty('options')
})

test('strict parse keeps an empty label so the editor can clear it', async () => {
  const { parseFieldsStrict } = await import('./formSchema')
  expect(parseFieldsStrict(serializeFields([f('campo', '')]))![0].label).toBe('')
})

test('relabel keeps locked names', () => {
  const fields = [f('email', 'Correo electrónico')]
  expect(relabel(fields, 0, 'Tu correo', ['email'])[0]).toMatchObject({ label: 'Tu correo', name: 'email' })
})

test('options survive a type round trip through JSON', async () => {
  const { parseFieldsStrict } = await import('./formSchema')
  const asText = [f('plan', 'Plan', { type: 'text', options: ['A', 'B'] })]
  const back = parseFieldsStrict(serializeFields(asText))!
  expect(back[0].options).toEqual(['A', 'B'])
})

test('findUnsupported lists what the visual editor would drop', () => {
  expect(findUnsupported('{"fields":[{"name":"a","type":"date","placeholder":"x"},"b",{"label":"sin nombre"}]}')).toEqual([
    'tipo "date"',
    'propiedad "placeholder"',
    'campos sin "name"',
  ])
  expect(findUnsupported('{"fields":[{"name":"a","type":"email"}]}')).toEqual([])
  expect(findUnsupported('{roto')).toEqual([])
})
