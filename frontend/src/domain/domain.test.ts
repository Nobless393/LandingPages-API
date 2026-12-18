import { parseFormDefinition, parseResponseData } from './formSchema'
import { allowedNextStatuses, isClosed, LEAD_STATUS } from './leadStatus'
import { assignableRoles, can, canEditUser, menuForRoles } from './roles'

describe('parseFormDefinition', () => {
  test('full schema', () => {
    const r = parseFormDefinition(
      JSON.stringify({
        fields: [
          { name: 'nombre', label: 'Nombre', type: 'text', required: true },
          { name: 'email', label: 'Correo', type: 'email' },
        ],
      }),
    )
    expect(r.error).toBeUndefined()
    expect(r.fields).toEqual([
      { name: 'nombre', label: 'Nombre', type: 'text', required: true },
      { name: 'email', label: 'Correo', type: 'email', required: false },
    ])
  })

  test('shorthand', () => {
    const r = parseFormDefinition('{"fields":["nombre","email"]}')
    expect(r.fields).toEqual([
      { name: 'nombre', label: 'nombre', type: 'text', required: false },
      { name: 'email', label: 'email', type: 'text', required: false },
    ])
  })

  test.each(['{', '', '{"fields":[]}', '{"otra":1}'])('invalid or empty %j falls back', (json) => {
    const r = parseFormDefinition(json)
    expect(r.error).toBeDefined()
    expect(r.fields).toEqual([
      { name: 'nombre', label: 'Nombre', type: 'text', required: true },
      { name: 'email', label: 'Correo electrónico', type: 'email', required: true },
    ])
  })

  test('unknown type becomes text and select keeps options', () => {
    const r = parseFormDefinition(
      '{"fields":[{"name":"c","type":"color"},{"name":"plan","type":"select","options":["A","B"]}]}',
    )
    expect(r.fields[0]).toMatchObject({ name: 'c', label: 'c', type: 'text' })
    expect(r.fields[1]).toMatchObject({ type: 'select', options: ['A', 'B'] })
  })

  test('fields without name are dropped; duplicated names keep the first', () => {
    const r = parseFormDefinition('{"fields":[{"label":"x"},"a",{"name":"a","type":"email"}]}')
    expect(r.fields).toEqual([{ name: 'a', label: 'a', type: 'text', required: false }])
  })
})

describe('parseResponseData', () => {
  test('object', () => {
    expect(parseResponseData('{"a":1,"b":true,"c":null}')).toEqual({
      kind: 'object',
      entries: [['a', '1'], ['b', 'Sí'], ['c', '']],
    })
  })
  test.each(['hola', '[1]', '', '"texto"'])('raw %j', (json) => {
    expect(parseResponseData(json)).toEqual({ kind: 'raw', text: json })
  })
})

describe('leadStatus', () => {
  test('names', () => {
    expect(LEAD_STATUS[1]).toBe('Nuevo')
    expect(LEAD_STATUS[8]).toBe('Contactar nuevamente')
  })
  test('transitions mirror the API', () => {
    expect(allowedNextStatuses(1)).toEqual([2, 3, 4, 5, 6, 7, 8])
    expect(allowedNextStatuses(2)).toEqual([3, 4, 5, 6, 7, 8])
    expect(allowedNextStatuses(4)).toEqual([5, 6, 7, 8])
    expect(allowedNextStatuses(5)).toEqual([6, 7, 8])
    expect(allowedNextStatuses(8)).toEqual([2, 3, 4, 5, 6, 7])
    expect(allowedNextStatuses(6)).toEqual([])
    expect(allowedNextStatuses(7)).toEqual([])
    expect(allowedNextStatuses(99)).toEqual([])
  })
  test('isClosed', () => {
    expect(isClosed(6)).toBe(true)
    expect(isClosed(7)).toBe(true)
    expect(isClosed(3)).toBe(false)
  })
})

describe('roles', () => {
  const labels = (roles: string[]) => menuForRoles(roles).map((m) => m.label)
  test('menu', () => {
    expect(labels(['Agent'])).toEqual(['Mis leads'])
    expect(labels(['Designer'])).toEqual(['Campañas', 'Landings', 'Productos'])
    expect(labels(['Manager'])).toEqual(['Leads', 'Campañas', 'Landings', 'Productos', 'Usuarios'])
    expect(labels(['Admin'])).toEqual(['Leads', 'Campañas', 'Landings', 'Productos', 'Usuarios'])
    expect(labels([])).toEqual([])
  })
  test('can', () => {
    expect(can(['Agent'], 'viewOwnLeads')).toBe(true)
    expect(can(['Agent'], 'assignLeads')).toBe(false)
    expect(can(['Manager'], 'assignLeads')).toBe(true)
    expect(can(['Designer'], 'editContent')).toBe(true)
    expect(can(['Designer'], 'viewAllLeads')).toBe(false)
  })
})

test('null response data does not crash', () => {
  expect(parseResponseData(null as unknown as string)).toEqual({ kind: 'raw', text: '' })
})

describe('user management rules', () => {
  const all = [
    { roleId: 'r-admin', normalizedName: 'Admin' },
    { roleId: 'r-manager', normalizedName: 'Manager' },
    { roleId: 'r-designer', normalizedName: 'Designer' },
    { roleId: 'r-agent', normalizedName: 'Agent' },
  ]
  test('admin can assign every role, manager only Agent, others none', () => {
    expect(assignableRoles(['Admin'], all).map((r) => r.normalizedName)).toEqual(['Admin', 'Manager', 'Designer', 'Agent'])
    expect(assignableRoles(['Manager'], all).map((r) => r.normalizedName)).toEqual(['Agent'])
    expect(assignableRoles(['Designer'], all)).toEqual([])
  })
  test('manager edits only users that are only Agent', () => {
    expect(canEditUser(['Admin'], ['Manager'])).toBe(true)
    expect(canEditUser(['Manager'], ['Agent'])).toBe(true)
    expect(canEditUser(['Manager'], ['Designer'])).toBe(false)
    expect(canEditUser(['Manager'], [])).toBe(false)
    expect(canEditUser(['Agent'], ['Agent'])).toBe(false)
  })
  test('can manageUsers', () => {
    expect(can(['Manager'], 'manageUsers')).toBe(true)
    expect(can(['Designer'], 'manageUsers')).toBe(false)
  })
})
