import { leadSummary, leadContacts } from './leadUtils'

test('leadSummary tolerates null', () => {
  expect(leadSummary(null as unknown as string)).toEqual({
    name: 'Sin datos',
    contact: '',
  })
})

describe('leadContacts', () => {
  it('returns only values that look like an email or phone', () => {
    expect(
      leadContacts(
        JSON.stringify({
          email: 'ana@correo.com',
          telefono: '+34 600 111 222',
        }),
      ),
    ).toEqual({
      email: 'ana@correo.com',
      phone: '+34 600 111 222',
    })
    expect(leadContacts(JSON.stringify({ email: 'no-es-correo', telefono: 'llamar tarde' }))).toEqual({
      email: '',
      phone: '',
    })
    expect(leadContacts('texto libre')).toEqual({ email: '', phone: '' })
  })
})
