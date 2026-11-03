import { http, HttpResponse } from 'msw'
import { setupServer } from 'msw/node'
import type { Me } from '@/features/auth/session'

export const problem = (status: number, title: string, detail?: string) =>
  HttpResponse.json({ status, title, detail }, { status, headers: { 'Content-Type': 'application/problem+json' } })

/** Handlers every test needs; tests add their own with `server.use(...)`. */
export const baseHandlers = [
  http.get('/api/auth/antiforgery', () => HttpResponse.json({ token: 'test-xsrf' })),
  // Demo mode is off unless a test turns it on.
  http.get('/api/auth/demo-users', () => problem(404, 'Not Found')),
  // Company SSO is off unless a test turns it on.
  http.get('/api/auth/providers', () => HttpResponse.json({ authentik: false })),
]

export const server = setupServer(...baseHandlers)

export const signedInAs = (me: Partial<Me> = {}): Me => ({
  id: '0190a000-0000-7000-8000-000000000001',
  email: 'dana@harborpine.test',
  displayName: 'Dana Reyes',
  kind: 'Internal',
  clientId: null,
  client: null,
  company: { id: '0190a000-0000-7000-8000-0000000000c1', name: 'Harbor & Pine Outsourcing', currency: 'USD', timeZoneId: 'Asia/Manila' },
  permissions: [],
  dataScope: 'All',
  ...me,
})
