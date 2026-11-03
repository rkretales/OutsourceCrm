import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { App } from '@/App'
import { problem, server } from '@/test/server'

function signedOut() {
  server.use(http.get('/api/me', () => problem(401, 'Unauthorized')))
}

test('an invitee sets a password and is pointed to sign in', async () => {
  signedOut()
  let password = ''
  server.use(
    http.post('/api/invitations/:token/accept', async ({ request, params }) => {
      if (params.token !== 'abc123') return problem(404, 'Not Found')
      password = ((await request.json()) as { password: string }).password
      return new HttpResponse(null, { status: 204 })
    }),
  )
  const user = userEvent.setup()
  render(<App initialPath="/accept-invitation/abc123" />)

  await user.type(await screen.findByLabelText('New password'), 'a-good-long-password')
  await user.type(screen.getByLabelText('Repeat password'), 'a-good-long-password')
  await user.click(screen.getByRole('button', { name: 'Set password' }))

  expect(await screen.findByText(/Your password is set/)).toBeInTheDocument()
  expect(screen.getByRole('link', { name: 'Sign in' })).toBeInTheDocument()
  expect(password).toBe('a-good-long-password')
})

test('passwords that do not match are caught before sending', async () => {
  signedOut()
  const user = userEvent.setup()
  render(<App initialPath="/accept-invitation/abc123" />)

  await user.type(await screen.findByLabelText('New password'), 'a-good-long-password')
  await user.type(screen.getByLabelText('Repeat password'), 'a-different-password')
  await user.click(screen.getByRole('button', { name: 'Set password' }))

  expect(await screen.findByText('The passwords do not match.')).toBeInTheDocument()
})

test('a used or expired link explains what to do', async () => {
  signedOut()
  server.use(http.post('/api/invitations/:token/accept', () => problem(404, 'Not Found')))
  const user = userEvent.setup()
  render(<App initialPath="/accept-invitation/old" />)

  await user.type(await screen.findByLabelText('New password'), 'a-good-long-password')
  await user.type(screen.getByLabelText('Repeat password'), 'a-good-long-password')
  await user.click(screen.getByRole('button', { name: 'Set password' }))

  expect(await screen.findByRole('alert')).toHaveTextContent('This invitation has expired or was already used')
})
