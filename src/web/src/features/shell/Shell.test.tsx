import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { App } from '@/App'
import { problem, server, signedInAs } from '@/test/server'
import type { Me } from '@/features/auth/session'

function session(me: Me) {
  let signedIn = true
  server.use(
    http.get('/api/me', () => (signedIn ? HttpResponse.json(me) : problem(401, 'Unauthorized'))),
    http.post('/api/auth/sign-out', () => {
      signedIn = false
      return new HttpResponse(null, { status: 204 })
    }),
  )
}

test('the navigation shows only the areas the user is permitted to use', async () => {
  session(signedInAs({ permissions: ['clients.view', 'admin.users', 'admin.roles'] }))

  render(<App initialPath="/" />)

  const nav = await screen.findByRole('navigation', { name: 'Main' })
  expect(within(nav).getByRole('link', { name: 'Users' })).toBeInTheDocument()
  expect(within(nav).getByRole('link', { name: 'Roles' })).toBeInTheDocument()
  expect(within(nav).queryByRole('link', { name: 'Invoices' })).not.toBeInTheDocument()
})

test('a user without admin permissions sees no administration links', async () => {
  session(signedInAs({ permissions: ['pipeline.view'] }))

  render(<App initialPath="/" />)

  const nav = await screen.findByRole('navigation', { name: 'Main' })
  expect(within(nav).queryByRole('link', { name: 'Users' })).not.toBeInTheDocument()
})

test('signing out returns to the sign-in page', async () => {
  session(signedInAs())
  const user = userEvent.setup()
  render(<App initialPath="/" />)

  await user.click(await screen.findByRole('button', { name: /Dana Reyes/ }))
  await user.click(await screen.findByRole('menuitem', { name: 'Sign out' }))

  expect(await screen.findByRole('heading', { name: 'Sign in' })).toBeInTheDocument()
})

test('a portal user lands in the client portal, not the internal app', async () => {
  session(
    signedInAs({
      kind: 'Portal',
      displayName: 'Rosa Field',
      clientId: '0190a000-0000-7000-8000-00000000c11e',
      permissions: ['portal.team.view'],
    }),
  )

  render(<App initialPath="/" />)

  expect(await screen.findByRole('navigation', { name: 'Portal' })).toBeInTheDocument()
  expect(screen.queryByRole('navigation', { name: 'Main' })).not.toBeInTheDocument()
})

test('the theme can be switched to dark and back', async () => {
  session(signedInAs())
  const user = userEvent.setup()
  render(<App initialPath="/" />)

  await user.click(await screen.findByRole('button', { name: 'Use dark theme' }))
  expect(document.documentElement).toHaveAttribute('data-theme', 'dark')

  await user.click(screen.getByRole('button', { name: 'Use light theme' }))
  expect(document.documentElement).toHaveAttribute('data-theme', 'light')
})

test('opening an administration page without its permission leads back home', async () => {
  session(signedInAs({ permissions: ['pipeline.view'] }))

  render(<App initialPath="/settings/users" />)

  expect(await screen.findByRole('heading', { name: 'Home' })).toBeInTheDocument()
})
