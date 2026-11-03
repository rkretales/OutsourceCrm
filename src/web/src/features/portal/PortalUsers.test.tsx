import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { App } from '@/App'
import { server, signedInAs } from '@/test/server'

const priya = { id: 'u-priya', displayName: 'Priya Natarajan', email: 'accounts@harborpine.demo' }
const portalRoles = [
  { id: 'r-ca', name: 'Client Admin', permissions: ['portal.users.manage', 'portal.team.view'] },
  { id: 'r-cf', name: 'Client Finance', permissions: ['portal.invoices.view', 'portal.team.view'] },
]
const invitation = {
  id: 'p9',
  email: 'mei@brightwater.example',
  invitationLink: 'http://localhost:5173/accept-invitation/xyz',
  expiresAt: '2026-11-10T00:00:00Z',
}

test("a client's page shows its portal users and invites new ones", async () => {
  const sent: unknown[] = []
  server.use(
    http.get('/api/me', () => HttpResponse.json(signedInAs({ permissions: ['clients.view', 'clients.manage'] }))),
    http.get('/api/clients/portal-roles', () => HttpResponse.json(portalRoles)),
    http.get('/api/clients/c2/contacts', () => HttpResponse.json([])),
    http.get('/api/clients/c2/portal-users', () =>
      HttpResponse.json([
        { id: 'p1', email: 'rosa@brightwater.example', displayName: 'Rosa Field', status: 'Active', roles: ['Client Admin'] },
      ]),
    ),
    http.get('/api/clients/c2', () =>
      HttpResponse.json({
        id: 'c2',
        name: 'Brightwater Logistics',
        status: 'Active',
        industry: null,
        country: 'AU',
        website: null,
        createdAt: '2026-01-05T00:00:00Z',
        health: { colour: 'Green', reasons: [], isOverridden: false },
        accountManager: priya,
        accountTeam: [priya],
      }),
    ),
    http.post('/api/clients/c2/portal-users', async ({ request }) => {
      sent.push(await request.json())
      return HttpResponse.json(invitation, { status: 201 })
    }),
  )
  const user = userEvent.setup()
  render(<App initialPath="/clients/c2" />)

  const list = await screen.findByRole('list', { name: 'Portal users' })
  expect(within(list).getByText('Rosa Field')).toBeInTheDocument()
  await user.click(screen.getByRole('button', { name: 'Invite to portal' }))
  const dialog = await screen.findByRole('dialog', { name: 'Invite to the client portal' })
  await user.type(within(dialog).getByLabelText('Name'), 'Mei Chen')
  await user.type(within(dialog).getByLabelText('Email'), 'mei@brightwater.example')
  await user.click(within(dialog).getByRole('checkbox', { name: 'Client Finance' }))
  await user.click(within(dialog).getByRole('button', { name: 'Send invitation' }))

  expect(await within(dialog).findByDisplayValue(invitation.invitationLink)).toBeInTheDocument()
  expect(sent[0]).toEqual({ email: 'mei@brightwater.example', displayName: 'Mei Chen', roleIds: ['r-cf'] })
})

test('a client admin manages their portal users from the portal, under their client name', async () => {
  server.use(
    http.get('/api/me', () =>
      HttpResponse.json(
        signedInAs({
          kind: 'Portal',
          displayName: 'Rosa Field',
          clientId: 'c2',
          client: { id: 'c2', name: 'Brightwater Logistics' },
          permissions: ['portal.users.manage', 'portal.team.view'],
          dataScope: 'Assigned',
        }),
      ),
    ),
    http.get('/api/portal/roles', () => HttpResponse.json(portalRoles)),
    http.get('/api/portal/users', () =>
      HttpResponse.json([
        { id: 'p1', email: 'rosa@brightwater.example', displayName: 'Rosa Field', status: 'Active', roles: ['Client Admin'] },
      ]),
    ),
    http.post('/api/portal/users', () => HttpResponse.json(invitation, { status: 201 })),
  )
  const user = userEvent.setup()
  render(<App initialPath="/portal" />)

  expect(await screen.findByText('Brightwater Logistics')).toBeInTheDocument()
  await user.click(within(screen.getByRole('navigation', { name: 'Portal' })).getByRole('link', { name: 'Portal users' }))
  expect(await screen.findByRole('row', { name: /Rosa Field/ })).toBeInTheDocument()
  await user.click(screen.getByRole('button', { name: 'Invite a colleague' }))
  const dialog = await screen.findByRole('dialog', { name: 'Invite a colleague' })
  await user.type(within(dialog).getByLabelText('Name'), 'Mei Chen')
  await user.type(within(dialog).getByLabelText('Email'), 'mei@brightwater.example')
  await user.click(within(dialog).getByRole('checkbox', { name: 'Client Finance' }))
  await user.click(within(dialog).getByRole('button', { name: 'Send invitation' }))

  expect(await within(dialog).findByDisplayValue(invitation.invitationLink)).toBeInTheDocument()
})
