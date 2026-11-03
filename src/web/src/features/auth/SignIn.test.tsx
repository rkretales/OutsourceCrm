import { render, screen } from '@testing-library/react'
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

  expect(await screen.findByText('Dana Reyes')).toBeInTheDocument()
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
