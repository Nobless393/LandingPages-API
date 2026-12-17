import { leadSummary } from './leadUtils'

test('leadSummary tolerates null', () => {
  expect(leadSummary(null as unknown as string)).toEqual({ name: 'Sin datos', contact: '' })
})
