import '@testing-library/jest-dom/vitest'
import { cleanup, configure } from '@testing-library/react'
import { afterAll, afterEach, beforeAll } from 'vitest'
import { resetAntiforgeryToken } from '@/api/client'
import { server } from './server'

// The first render of a route loads the whole app; with every test file running in parallel that can take over the
// default one second, so findBy* waits longer before failing.
configure({ asyncUtilTimeout: 5000 })

beforeAll(() => server.listen({ onUnhandledFrame: 'error' }))
afterEach(() => {
  cleanup()
  server.resetHandlers()
  resetAntiforgeryToken()
})
afterAll(() => server.close())
