import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { App } from '@/App'
import { problem, server, signedInAs } from '@/test/server'

function signedOutUntilSignIn() {
  let signedIn = false
  server.use(
    http.get('/api/me', () => (signedIn ? HttpResponse.json(signedInAs()) : problem(401, 'Unauthorized'))),
    http.post('/api/auth/sign-in', async ({ request }) => {
      const body = (await request.json()) as { email: string; password: string }
      if (request.headers.get('X-XSRF-TOKEN') !== 'test-xsrf') return problem(400, 'Missing antiforgery token')
      if (body.password !== 'right-password') {
        return problem(401, 'Sign-in failed', 'The email or password is incorrect, or the account cannot sign in.')
      }
      signedIn = true
      return new HttpResponse(null, { status: 204 })
    }),
  )
}

test('a signed-out visitor is sent to the sign-in page', async () => {
  signedOutUntilSignIn()

  render(<App initialPath="/" />)

  expect(await screen.findByRole('heading', { name: 'Sign in' })).toBeInTheDocument()
})

test('signing in opens the app as that user', async () => {
  signedOutUntilSignIn()
  const user = userEvent.setup()
  render(<App initialPath="/sign-in" />)

  await user.type(await screen.findByLabelText('Email'), 'dana@harborpine.test')
  await user.type(screen.getByLabelText('Password'), 'right-password')
  await user.click(screen.getByRole('button', { name: 'Sign in' }))

  expect(await screen.findByRole('heading', { name: 'Home' })).toBeInTheDocument()
  expect(screen.getByText('Dana Reyes')).toBeInTheDocument()
  expect(screen.getByText('Harbor & Pine Outsourcing')).toBeInTheDocument()
})

test('a refused sign-in explains why and keeps the email', async () => {
  signedOutUntilSignIn()
  const user = userEvent.setup()
  render(<App initialPath="/sign-in" />)

  await user.type(await screen.findByLabelText('Email'), 'dana@harborpine.test')
  await user.type(screen.getByLabelText('Password'), 'wrong')
  await user.click(screen.getByRole('button', { name: 'Sign in' }))

  expect(await screen.findByRole('alert')).toHaveTextContent('The email or password is incorrect')
  expect(screen.getByLabelText('Email')).toHaveValue('dana@harborpine.test')
})

const demoUsers = [
  { email: 'owner@harborpine.demo', displayName: 'Margaret Hale', role: 'Owner', company: 'Harbor & Pine Outsourcing' },
  { email: 'finance@harborpine.demo', displayName: 'Henrik Larsen', role: 'Finance', company: 'Harbor & Pine Outsourcing' },
  { email: 'owner@meridiantalent.demo', displayName: 'Samuel Brandt', role: 'Owner', company: 'Meridian Talent Partners' },
]

test('demo mode offers one-click sign-in for each demo account, grouped by company', async () => {
  let currentUser: string | null = null
  server.use(
    http.get('/api/me', () =>
      currentUser ? HttpResponse.json(signedInAs({ displayName: currentUser })) : problem(401, 'Unauthorized'),
    ),
    http.get('/api/auth/demo-users', () => HttpResponse.json(demoUsers)),
    http.post('/api/auth/demo-sign-in', async ({ request }) => {
      const { email } = (await request.json()) as { email: string }
      currentUser = demoUsers.find((u) => u.email === email)!.displayName
      return new HttpResponse(null, { status: 204 })
    }),
  )
  const user = userEvent.setup()
  render(<App initialPath="/sign-in" />)

  const meridian = await screen.findByRole('group', { name: 'Meridian Talent Partners' })
  expect(within(meridian).getByRole('button', { name: /Samuel Brandt/ })).toBeInTheDocument()
  await user.click(screen.getByRole('button', { name: /Henrik Larsen.*Finance/ }))

  expect(await screen.findByRole('heading', { name: 'Home' })).toBeInTheDocument()
  expect(screen.getByText('Henrik Larsen')).toBeInTheDocument()
})

test('without demo mode the sign-in page shows only the form', async () => {
  signedOutUntilSignIn()

  render(<App initialPath="/sign-in" />)

  expect(await screen.findByRole('heading', { name: 'Sign in' })).toBeInTheDocument()
  expect(screen.queryByRole('heading', { name: 'Demo accounts' })).not.toBeInTheDocument()
})

test('company SSO is offered when it is set up, and a failed SSO sign-in says why', async () => {
  server.use(
    http.get('/api/me', () => problem(401, 'Unauthorized')),
    http.get('/api/auth/providers', () => HttpResponse.json({ authentik: true })),
  )

  render(<App initialPath="/sign-in?sso=failed" />)

  expect(await screen.findByRole('link', { name: 'Sign in with company SSO' })).toHaveAttribute('href', '/api/auth/sso/authentik')
  expect(screen.getByText(/Company SSO did not sign you in/)).toBeInTheDocument()
})
