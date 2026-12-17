import { vi } from 'vitest'
import { apiFetch, ApiError } from './client'
import { tokenStore, type Session } from './tokenStore'

const session: Session = {
  accessToken: 'old-access',
  refreshToken: 'old-refresh',
  user: { userId: 'u1', name: 'Ana', lastName: 'Ruiz', userName: 'ana', email: 'a@x.com', roles: ['Manager'] },
}

function json(status: number, body?: unknown): Response {
  return new Response(body === undefined ? null : JSON.stringify(body), {
    status,
    headers: { 'Content-Type': status >= 400 ? 'application/problem+json' : 'application/json' },
  })
}

let fetchMock: ReturnType<typeof vi.fn>

beforeEach(() => {
  fetchMock = vi.fn()
  vi.stubGlobal('fetch', fetchMock)
})
afterEach(() => vi.unstubAllGlobals())

function headersOf(call: unknown[]): Headers {
  return new Headers((call[1] as RequestInit).headers)
}

test('sends bearer token', async () => {
  tokenStore.set(session)
  fetchMock.mockResolvedValue(json(200, [1]))
  await apiFetch('/api/v1/product/getproducts')
  expect(headersOf(fetchMock.mock.calls[0]).get('Authorization')).toBe('Bearer old-access')
})

test('sends api key only when auth is apiKey', async () => {
  tokenStore.set(session)
  fetchMock.mockResolvedValue(json(200, {}))
  await apiFetch('/api/v1/master/countries', { auth: 'apiKey' })
  const h = headersOf(fetchMock.mock.calls[0])
  expect(h.has('X-Api-Key')).toBe(true)
  expect(h.has('Authorization')).toBe(false)
})

test('maps problem details', async () => {
  fetchMock.mockResolvedValueOnce(json(409, { title: 'Conflict', detail: 'Ya existe' }))
  await expect(apiFetch('/x', { auth: 'none' })).rejects.toMatchObject({ status: 409, detail: 'Ya existe' })

  fetchMock.mockResolvedValueOnce(json(400, { title: 'Bad Request', errors: { Name: ['Requerido'] } }))
  const err = await apiFetch('/x', { auth: 'none' }).then(() => { throw new Error('se esperaba un error') }, (e: ApiError) => e)
  expect(err).toBeInstanceOf(ApiError)
  expect(err.fieldErrors.Name[0]).toBe('Requerido')
})

test('network failure gives status 0', async () => {
  fetchMock.mockRejectedValue(new TypeError('Failed to fetch'))
  const err = await apiFetch('/x', { auth: 'none' }).then(() => { throw new Error('se esperaba un error') }, (e: ApiError) => e)
  expect(err).toBeInstanceOf(ApiError)
  expect(err.status).toBe(0)
  expect(err.message).toBe('No se puede conectar con la API')
})

test('returns undefined for 204', async () => {
  fetchMock.mockResolvedValue(new Response(null, { status: 204 }))
  await expect(apiFetch('/x', { auth: 'none', method: 'DELETE' })).resolves.toBeUndefined()
})

test('refreshes once for concurrent 401s', async () => {
  tokenStore.set(session)
  fetchMock.mockImplementation(async (url: string, init: RequestInit) => {
    if (url.endsWith('/api/v1/auth/refresh')) {
      await new Promise((r) => setTimeout(r, 10))
      return json(200, {
        userId: 'u1', name: 'Ana', lastName: 'Ruiz', userName: 'ana', email: 'a@x.com',
        accessToken: 'new-access', refreshToken: 'new-refresh', expiresIn: 3600,
        roles: [{ name: 'Manager' }], permissions: [],
      })
    }
    const auth = new Headers(init.headers).get('Authorization')
    return auth === 'Bearer new-access' ? json(200, { ok: true }) : json(401, { title: 'Unauthorized' })
  })

  const [a, b] = await Promise.all([apiFetch('/a'), apiFetch('/b')])
  expect(a).toEqual({ ok: true })
  expect(b).toEqual({ ok: true })
  const refreshCalls = fetchMock.mock.calls.filter((c) => String(c[0]).endsWith('/auth/refresh'))
  expect(refreshCalls).toHaveLength(1)
  expect(tokenStore.get()?.refreshToken).toBe('new-refresh')
})

test('clears session when refresh fails', async () => {
  tokenStore.set(session)
  fetchMock.mockResolvedValue(json(401, { title: 'Unauthorized' }))
  const err = await apiFetch('/a').then(() => { throw new Error('se esperaba un error') }, (e: ApiError) => e)
  expect(err.status).toBe(401)
  expect(tokenStore.get()).toBeNull()
})

test.each([429, 500])('refresh failing with %i keeps the session', async (status) => {
  tokenStore.set(session)
  fetchMock.mockImplementation(async (url: string) =>
    url.endsWith('/auth/refresh') ? json(status, { title: 'x' }) : json(401, { title: 'Unauthorized' }),
  )
  await apiFetch('/a').then(() => { throw new Error('se esperaba un error') }, (e: ApiError) => e)
  expect(tokenStore.get()).not.toBeNull()
})
