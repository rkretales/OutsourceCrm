import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { App } from '@/App'
import { problem, server, signedInAs } from '@/test/server'

const roles = [
  { id: 'r-owner', name: 'Owner', kind: 'Internal', dataScope: 'All', isLocked: true, permissions: [], userCount: 1 },
  { id: 'r-finance', name: 'Finance', kind: 'Internal', dataScope: 'All', isLocked: false, permissions: [], userCount: 0 },
  { id: 'r-sales', name: 'Sales', kind: 'Internal', dataScope: 'All', isLocked: false, permissions: [], userCount: 1 },
  { id: 'r-client-admin', name: 'Client Admin', kind: 'Portal', dataScope: 'Assigned', isLocked: false, permissions: [], userCount: 0 },
]

function usersApi() {
  const users = [
    {
      id: 'u1',
      email: 'dana@harborpine.test',
      displayName: 'Dana Reyes',
      kind: 'Internal',
      clientId: null,
      status: 'Active',
      roles: [{ id: 'r-owner', name: 'Owner' }],
    },
    {
      id: 'u2',
      email: 'tom@harborpine.test',
      displayName: 'Tom Whitaker',
      kind: 'Internal',
      clientId: null,
      status: 'Active',
      roles: [{ id: 'r-sales', name: 'Sales' }],
    },
  ]
  const requests: { method: string; body: unknown }[] = []
  server.use(
    http.get('/api/me', () => HttpResponse.json(signedInAs({ permissions: ['admin.users', 'admin.roles'] }))),
    http.get('/api/roles', () => HttpResponse.json(roles)),
    http.get('/api/users', () => HttpResponse.json(users)),
    http.post('/api/users', async ({ request }) => {
      const body = (await request.json()) as { email: string; displayName: string; roleIds: string[] }
      requests.push({ method: 'POST', body })
      users.push({
        id: 'u3',
        email: body.email,
        displayName: body.displayName,
        kind: 'Internal',
        clientId: null,
        status: 'Invited',
        roles: [{ id: 'r-finance', name: 'Finance' }],
      })
      return HttpResponse.json(
        {
          id: 'u3',
          email: body.email,
          invitationLink: 'http://localhost:5173/accept-invitation/abc123',
          expiresAt: '2026-11-10T00:00:00Z',
        },
        { status: 201 },
      )
    }),
    http.patch('/api/users/:id', async ({ request, params }) => {
      const body = (await request.json()) as { isActive?: boolean; roleIds?: string[] }
      requests.push({ method: 'PATCH', body })
      const user = users.find((u) => u.id === params.id)!
      if (body.isActive === false && user.roles.some((r) => r.name === 'Owner')) {
        return problem(400, 'Business rule violated', 'A company needs at least one active Owner.')
      }
      if (body.isActive === false) user.status = 'Deactivated'
      if (body.roleIds) user.roles = roles.filter((r) => body.roleIds!.includes(r.id)).map(({ id, name }) => ({ id, name }))
      return new HttpResponse(null, { status: 204 })
    }),
    http.post('/api/users/:id/invitation', () =>
      HttpResponse.json({
        id: 'u3',
        email: 'ivy@harborpine.test',
        invitationLink: 'http://localhost:5173/accept-invitation/new456',
        expiresAt: '2026-11-17T00:00:00Z',
      }),
    ),
  )
  return { requests, users }
}

test('lists the company users with their roles and status', async () => {
  usersApi()

  render(<App initialPath="/settings/users" />)

  const row = await screen.findByRole('row', { name: /Tom Whitaker/ })
  expect(within(row).getByText('Sales')).toBeInTheDocument()
  expect(within(row).getByText('Active')).toBeInTheDocument()
})

test('inviting a user offers the one-time link to pass on', async () => {
  const { requests } = usersApi()
  const user = userEvent.setup()
  render(<App initialPath="/settings/users" />)

  await user.click(await screen.findByRole('button', { name: 'Invite user' }))
  const dialog = await screen.findByRole('dialog', { name: 'Invite user' })
  await user.type(within(dialog).getByLabelText('Name'), 'Ivy Chen')
  await user.type(within(dialog).getByLabelText('Email'), 'ivy@harborpine.test')
  await user.click(within(dialog).getByRole('checkbox', { name: 'Finance' }))
  expect(within(dialog).queryByRole('checkbox', { name: 'Client Admin' })).not.toBeInTheDocument()
  await user.click(within(dialog).getByRole('button', { name: 'Send invitation' }))

  expect(await within(dialog).findByDisplayValue('http://localhost:5173/accept-invitation/abc123')).toBeInTheDocument()
  expect(requests[0]!.body).toEqual({ email: 'ivy@harborpine.test', displayName: 'Ivy Chen', roleIds: ['r-finance'] })
  await user.click(within(dialog).getByRole('button', { name: 'Done' }))
  expect(await screen.findByRole('row', { name: /Ivy Chen/ })).toHaveTextContent('Invited')
})

test('an admin can deactivate a user', async () => {
  const { requests } = usersApi()
  const user = userEvent.setup()
  render(<App initialPath="/settings/users" />)

  const row = await screen.findByRole('row', { name: /Tom Whitaker/ })
  await user.click(within(row).getByRole('button', { name: 'Deactivate Tom Whitaker' }))
  await user.click(within(await screen.findByRole('alertdialog')).getByRole('button', { name: 'Deactivate' }))

  expect(await within(row).findByText('Deactivated')).toBeInTheDocument()
  expect(requests).toContainEqual({ method: 'PATCH', body: { isActive: false } })
})

test("an admin can change a user's roles", async () => {
  const { requests } = usersApi()
  const user = userEvent.setup()
  render(<App initialPath="/settings/users" />)

  const row = await screen.findByRole('row', { name: /Tom Whitaker/ })
  await user.click(within(row).getByRole('button', { name: 'Change roles for Tom Whitaker' }))
  const dialog = await screen.findByRole('dialog', { name: 'Roles for Tom Whitaker' })
  expect(within(dialog).getByRole('checkbox', { name: 'Sales' })).toBeChecked()
  await user.click(within(dialog).getByRole('checkbox', { name: 'Finance' }))
  await user.click(within(dialog).getByRole('button', { name: 'Save roles' }))

  expect(await within(row).findByText('Finance')).toBeInTheDocument()
  expect(requests).toContainEqual({ method: 'PATCH', body: { roleIds: ['r-sales', 'r-finance'] } })
})

test('a refused change explains the rule that refused it', async () => {
  usersApi()
  const user = userEvent.setup()
  render(<App initialPath="/settings/users" />)

  // The stub refuses to deactivate an Owner, as the API does for the last one.
  const tom = await screen.findByRole('row', { name: /Tom Whitaker/ })
  await user.click(within(tom).getByRole('button', { name: 'Change roles for Tom Whitaker' }))
  const dialog = await screen.findByRole('dialog')
  await user.click(within(dialog).getByRole('checkbox', { name: 'Owner' }))
  await user.click(within(dialog).getByRole('button', { name: 'Save roles' }))
  await within(tom).findByText('Owner')
  await user.click(within(tom).getByRole('button', { name: 'Deactivate Tom Whitaker' }))
  await user.click(within(await screen.findByRole('alertdialog')).getByRole('button', { name: 'Deactivate' }))

  expect(await screen.findByRole('alert')).toHaveTextContent('A company needs at least one active Owner.')
})

test('a pending invitation can be sent again with a new link', async () => {
  const { users } = usersApi()
  users.push({
    id: 'u3',
    email: 'ivy@harborpine.test',
    displayName: 'Ivy Chen',
    kind: 'Internal',
    clientId: null,
    status: 'Invited',
    roles: [],
  })
  const user = userEvent.setup()
  render(<App initialPath="/settings/users" />)

  const row = await screen.findByRole('row', { name: /Ivy Chen/ })
  await user.click(within(row).getByRole('button', { name: 'New invitation link for Ivy Chen' }))

  const dialog = await screen.findByRole('dialog', { name: 'Invitation link' })
  expect(within(dialog).getByDisplayValue('http://localhost:5173/accept-invitation/new456')).toBeInTheDocument()
})
