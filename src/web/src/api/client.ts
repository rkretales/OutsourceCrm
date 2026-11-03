import createClient, { type Middleware } from 'openapi-fetch'
import type { paths } from './schema'

/** RFC 9457 problem details, as every API error is returned. */
export interface Problem {
  status: number
  title?: string
  detail?: string
  errors?: Record<string, string[]>
}

export class ApiError extends Error {
  readonly problem: Problem

  constructor(problem: Problem) {
    super(problem.detail ?? problem.title ?? `Request failed with status ${problem.status}`)
    this.problem = problem
  }

  get status() {
    return this.problem.status
  }
}

let antiforgeryToken: Promise<string> | undefined

async function fetchAntiforgeryToken() {
  const response = await fetch(new URL('/api/auth/antiforgery', window.location.origin), { credentials: 'same-origin' })
  if (!response.ok) throw new ApiError({ status: response.status, title: 'Could not start a secure session' })
  const body = (await response.json()) as { token: string }
  return body.token
}

/** The token is bound to the signed-in user, so it is dropped whenever the session changes. */
export function resetAntiforgeryToken() {
  antiforgeryToken = undefined
}

const safeMethods = new Set(['GET', 'HEAD', 'OPTIONS'])

const antiforgery: Middleware = {
  async onRequest({ request }) {
    if (safeMethods.has(request.method)) return request
    // A failed fetch is not cached, so the next request tries again.
    antiforgeryToken ??= fetchAntiforgeryToken().catch((error: unknown) => {
      antiforgeryToken = undefined
      throw error
    })
    request.headers.set('X-XSRF-TOKEN', await antiforgeryToken)
    return request
  },
}

const problems: Middleware = {
  async onResponse({ response }) {
    if (response.ok) return response
    // A 401 means the session ended (expired, signed out elsewhere, deactivated); its token is now stale.
    if (response.status === 401) resetAntiforgeryToken()
    const isProblem = response.headers.get('Content-Type')?.includes('json')
    const problem: Problem = isProblem ? await response.clone().json() : { status: response.status }
    throw new ApiError({ ...problem, status: response.status })
  },
}

export const api = createClient<paths>({
  baseUrl: window.location.origin,
  credentials: 'same-origin',
  // Resolve fetch per call rather than capturing it at import, so test network mocks apply.
  fetch: (request) => globalThis.fetch(request),
})
api.use(antiforgery, problems)
